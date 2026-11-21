using System.Globalization;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record SeedResultado(int LivrosCriados, int ClientesCriados, int PedidosCriados);

// Popula o banco de DESENVOLVIMENTO com o catálogo e os clientes de ChatbotSeedDados.
// Pode ser executado várias vezes: não duplica livros (título + autor) nem clientes (código).
public class ChatbotSeeder
{
    private readonly ApplicationDbContext _db;

    public ChatbotSeeder(ApplicationDbContext db) => _db = db;

    public async Task<SeedResultado> ExecutarAsync(CancellationToken ct = default)
    {
        _db.UsuarioResponsavel = "seed-chatbot"; // RNF0012

        // ---- Livros ----
        var existentes = await _db.Livros.ToListAsync(ct);
        var porChave = existentes
            .GroupBy(l => Chave(l.Titulo, l.Autor))
            .ToDictionary(g => g.Key, g => g.First());
        var codigosUsados = existentes.Select(l => l.Codigo).ToHashSet();

        var livrosCriados = 0;
        var numero = 0;
        foreach (var s in ChatbotSeedDados.Livros)
        {
            numero++;
            if (porChave.ContainsKey(Chave(s.Titulo, s.Autor))) continue;

            var codigo = $"SEED-{numero:000}";
            while (!codigosUsados.Add(codigo)) codigo += "X";

            var preco = Math.Round(19.9m + s.Paginas * 0.06m, 2);
            var livro = new Livro
            {
                Codigo = codigo,
                Autor = s.Autor,
                Categoria = s.Categoria,
                Ano = s.Ano,
                Titulo = s.Titulo,
                Editora = "Editora Exemplo",
                Edicao = "1ª edição",
                Isbn = IsbnFicticio(numero),
                NumeroPaginas = s.Paginas,
                Sinopse = s.Sinopse,
                Altura = 21m,
                Largura = 14m,
                Peso = 0.4m,
                Profundidade = 3m,
                GrupoPrecificacaoId = 1,
                CodigoBarras = IsbnFicticio(numero),
                Ativo = s.Ativo,
                QuantidadeEstoque = s.Estoque,
                ValorCustoMaximo = Math.Round(preco * 0.6m, 2),
                PrecoVenda = preco
            };
            _db.Livros.Add(livro);
            porChave[Chave(s.Titulo, s.Autor)] = livro;
            livrosCriados++;
        }
        await _db.SaveChangesAsync(ct);

        var porTitulo = ChatbotSeedDados.Livros.ToDictionary(
            s => s.Titulo,
            s => porChave[Chave(s.Titulo, s.Autor)]);

        // ---- Clientes, preferências e compras ----
        var clientesCriados = 0;
        var pedidosCriados = 0;
        var indice = 0;
        foreach (var s in ChatbotSeedDados.Clientes)
        {
            indice++;
            if (await _db.Clientes.AnyAsync(c => c.Codigo == s.Codigo, ct)) continue;

            var cliente = CriarCliente(s, indice);
            _db.Clientes.Add(cliente);
            await _db.SaveChangesAsync(ct); // precisa do Id para as preferências e os pedidos
            clientesCriados++;

            foreach (var categoria in s.Categorias)
                _db.PreferenciasCliente.Add(NovaPreferencia(cliente.Id, TipoPreferencia.Categoria, categoria));
            foreach (var autor in s.Autores)
                _db.PreferenciasCliente.Add(NovaPreferencia(cliente.Id, TipoPreferencia.Autor, autor));

            foreach (var compra in s.Compras)
            {
                var livro = porTitulo[compra.Titulo];
                var data = DateTime.SpecifyKind(
                    DateTime.ParseExact(compra.Data, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddHours(15),
                    DateTimeKind.Utc);

                var pedido = new Pedido
                {
                    ClienteId = cliente.Id,
                    DataCriacao = data,
                    Status = StatusPedido.Entregue,
                    Subtotal = livro.PrecoVenda,
                    Frete = 0m,
                    Total = livro.PrecoVenda
                };
                pedido.Itens.Add(new ItemPedido { LivroId = livro.Id, Quantidade = 1, PrecoUnitario = livro.PrecoVenda });
                pedido.Historico.Add(new HistoricoStatusPedido
                {
                    Status = StatusPedido.Entregue,
                    DataHora = data,
                    Observacao = "Dados de desenvolvimento (seed do chatbot)"
                });
                _db.Pedidos.Add(pedido);
                pedidosCriados++;
            }
            await _db.SaveChangesAsync(ct);
        }

        return new SeedResultado(livrosCriados, clientesCriados, pedidosCriados);
    }

    private static PreferenciaCliente NovaPreferencia(int clienteId, TipoPreferencia tipo, string valor) => new()
    {
        ClienteId = clienteId,
        Tipo = tipo,
        Valor = valor,
        Origem = OrigemPreferencia.Perfil,
        DataCriacao = DateTime.UtcNow
    };

    // Campos conforme Cliente.cs. Os dados são fictícios: o cliente do seed não faz login.
    // Gênero, nascimento e telefone nunca chegam ao prompt (só o código); servem apenas para o
    // cadastro ficar completo na tela. Gênero alterna pelo índice, com os dois valores aceitos pela tela.
    private static Cliente CriarCliente(SeedCliente s, int indice) => new()
    {
        Codigo = s.Codigo,
        Nome = s.Nome,
        Genero = indice % 2 == 1 ? "Feminino" : "Masculino",
        DataNascimento = new DateOnly(1980 + indice, indice % 12 + 1, 10),
        Cpf = CpfFicticio(indice),
        Email = $"{s.Codigo.ToLowerInvariant()}@seed.entrelinhas.test",
        SenhaHash = "SEED-SEM-LOGIN",
        TelefoneTipo = "Celular",
        TelefoneDdd = "11",
        TelefoneNumero = $"90000{indice:0000}",
        Ativo = true,
        Ranking = 0
    };

    private static string Chave(string titulo, string autor) =>
        TextoNormalizador.Normalizar(titulo) + "|" + TextoNormalizador.Normalizar(autor);

    // CPF com dígitos verificadores corretos, derivado do índice (nunca é de uma pessoa real conhecida)
    private static string CpfFicticio(int indice)
    {
        var d = new int[11];
        var baseNumero = (900000000 + indice * 7919).ToString("000000000", CultureInfo.InvariantCulture);
        for (var i = 0; i < 9; i++) d[i] = baseNumero[i] - '0';
        d[9] = DigitoCpf(d, 9, 10);
        d[10] = DigitoCpf(d, 10, 11);
        return string.Concat(d);
    }

    private static int DigitoCpf(int[] d, int quantidade, int pesoInicial)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++) soma += d[i] * (pesoInicial - i);
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    // ISBN-13 sintético com dígito verificador válido
    private static string IsbnFicticio(int numero)
    {
        var corpo = "978000" + numero.ToString("000000", CultureInfo.InvariantCulture); // 12 dígitos
        var soma = 0;
        for (var i = 0; i < 12; i++) soma += (corpo[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return corpo + ((10 - soma % 10) % 10);
    }
}
