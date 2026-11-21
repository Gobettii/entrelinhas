using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    // Usuário responsável pelas escritas desta requisição (RNF0012)
    public string UsuarioResponsavel { get; set; } = "sistema";

    public DbSet<Cliente> Clientes { get; set; } = null!;
    public DbSet<Endereco> Enderecos { get; set; } = null!;
    public DbSet<CartaoCredito> CartaoCreditos { get; set; } = null!;
    public DbSet<Bandeira> Bandeiras { get; set; } = null!;
    public DbSet<GrupoPrecificacao> GruposPrecificacao { get; set; } = null!;
    public DbSet<Livro> Livros { get; set; } = null!;
    public DbSet<EntradaEstoque> EntradasEstoque { get; set; } = null!;
    public DbSet<Cupom> Cupons { get; set; } = null!;
    public DbSet<Pedido> Pedidos { get; set; } = null!;
    public DbSet<ItemPedido> ItensPedido { get; set; } = null!;
    public DbSet<PagamentoPedido> PagamentosPedido { get; set; } = null!;
    public DbSet<HistoricoStatusPedido> HistoricosStatusPedido { get; set; } = null!;
    public DbSet<PedidoTroca> PedidosTroca { get; set; } = null!;
    public DbSet<ItemTroca> ItensTroca { get; set; } = null!;
    public DbSet<Notificacao> Notificacoes { get; set; } = null!;
    public DbSet<ItemCarrinho> ItensCarrinho { get; set; } = null!;
    public DbSet<LogOperacao> LogsOperacao { get; set; } = null!;

    // RNF0044 (IA): chatbot de recomendação
    public DbSet<PreferenciaCliente> PreferenciasCliente { get; set; } = null!;
    public DbSet<MensagemChat> MensagensChat { get; set; } = null!;
    public DbSet<FeedbackResposta> FeedbacksResposta { get; set; } = null!;
    public DbSet<VersaoModelo> VersoesModelo { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // RNF0013 - tabela de domínio populada na implantação
        modelBuilder.Entity<GrupoPrecificacao>().HasData(
            new GrupoPrecificacao { Id = 1, Nome = "Padrão", MargemPercentual = 30m },
            new GrupoPrecificacao { Id = 2, Nome = "Premium", MargemPercentual = 50m });

        modelBuilder.Entity<Livro>().HasIndex(l => l.Codigo).IsUnique();
        modelBuilder.Entity<Cupom>().HasIndex(c => c.Codigo).IsUnique();
        modelBuilder.Entity<Pedido>().OwnsOne(p => p.EnderecoEntrega);
        // RNF0011: a análise de vendas filtra por status e período da compra
        modelBuilder.Entity<Pedido>().HasIndex(p => new { p.Status, p.DataCriacao });
        modelBuilder.Entity<Pedido>()
            .HasOne(p => p.CupomTrocaGerado)
            .WithMany()
            .HasForeignKey(p => p.CupomTrocaGeradoId);
        modelBuilder.Entity<PedidoTroca>()
            .HasOne(t => t.CupomGerado)
            .WithMany()
            .HasForeignKey(t => t.CupomGeradoId);
        modelBuilder.Entity<Notificacao>().HasIndex(n => n.ClienteId);
        modelBuilder.Entity<ItemCarrinho>().HasIndex(c => new { c.ClienteId, c.LivroId }).IsUnique();
        modelBuilder.Entity<ItemCarrinho>().HasIndex(c => new { c.LivroId, c.ExpiraEm });

        // RNF0044 (IA): chatbot de recomendação
        modelBuilder.Entity<PreferenciaCliente>()
            .HasIndex(p => new { p.ClienteId, p.Tipo, p.Valor }).IsUnique();

        modelBuilder.Entity<MensagemChat>()
            .HasIndex(m => new { m.ClienteId, m.DataCriacao });
        modelBuilder.Entity<MensagemChat>()
            .Property(m => m.ContextoJson).HasColumnType("jsonb");
        modelBuilder.Entity<MensagemChat>()
            .HasOne(m => m.VersaoModelo)
            .WithMany()
            .HasForeignKey(m => m.VersaoModeloId);

        // Uma avaliação por resposta (reavaliar altera a existente)
        modelBuilder.Entity<FeedbackResposta>()
            .HasIndex(f => f.MensagemChatId).IsUnique();

        modelBuilder.Entity<VersaoModelo>().HasIndex(v => v.Nome).IsUnique();
        modelBuilder.Entity<VersaoModelo>().Property(v => v.Metricas).HasColumnType("jsonb");
        // O banco garante que só existe uma versão ativa
        modelBuilder.Entity<VersaoModelo>()
            .HasIndex(v => v.Ativa).IsUnique().HasFilter("\"Ativa\" = true");
    }

    // RNF0012 - registra data, hora, usuário e dados de toda inserção/alteração
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var alteradas = ChangeTracker.Entries()
            .Where(e => e.Entity is not LogOperacao &&
                        (e.State == EntityState.Added || e.State == EntityState.Modified))
            .Select(e => (Entrada: e, Operacao: e.State == EntityState.Added ? "Inserção" : "Alteração"))
            .ToList();

        var resultado = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        if (alteradas.Count > 0)
        {
            var dataHora = DateTime.UtcNow;
            foreach (var (entrada, operacao) in alteradas)
            {
                LogsOperacao.Add(new LogOperacao
                {
                    DataHora = dataHora,
                    Usuario = UsuarioResponsavel,
                    Entidade = entrada.Entity.GetType().Name,
                    Operacao = operacao,
                    Dados = SerializarDados(entrada)
                });
            }
            await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        return resultado;
    }

    private static string SerializarDados(EntityEntry entrada)
    {
        // Senha e CVV nunca vão para o log
        var dados = entrada.Properties
            .Where(p => !p.Metadata.Name.Contains("Senha") && p.Metadata.Name != "CodigoSeguranca")
            .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
        return JsonSerializer.Serialize(dados);
    }
}