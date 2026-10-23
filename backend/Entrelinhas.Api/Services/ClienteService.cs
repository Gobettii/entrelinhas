namespace Entrelinhas.Api.Services;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Exceptions;


public class ClienteService : IClienteService
{
    private ApplicationDbContext _context;

    public ClienteService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClienteResponseDto> CriarAsync(ClienteCreateDto clienteCreateDto)
    {
        ValidarNome(clienteCreateDto.Nome);

        foreach(var cartao in clienteCreateDto.CartoesCredito)
        {
        var bandeiraValida = await _context.Bandeiras.AnyAsync(b => b.Nome.ToLower() == cartao.Bandeira.ToLower());
        if (!bandeiraValida)
        {
            throw new ValidacaoException($"A bandeira {cartao.Bandeira} não é válida.");
        }
            
        }

        var cpf = await _context.Clientes.AnyAsync(c => c.Cpf == clienteCreateDto.Cpf);
        if (cpf)
        {
            throw new ValidacaoException("Já existe um cliente com este CPF.");
        }

        var email = await _context.Clientes.AnyAsync(c => c.Email == clienteCreateDto.Email);
        if (email)
        {
            throw new ValidacaoException("Já existe um cliente com este e-mail.");
        }
 
        if (clienteCreateDto.CartoesCredito.Count(c => c.Preferencial == true) > 1)
        {
            throw new ValidacaoException("Apenas um cartão de crédito pode ser marcado como preferencial.");
        }

        if (!clienteCreateDto.Enderecos.Any(e => e.TipoEndereco == "Cobranca"))
        {
            throw new ValidacaoException("É obrigatório ao menos um endereço de cobrança.");
        }

        if (!clienteCreateDto.Enderecos.Any(c => c.TipoEndereco == "Entrega"))
        {
            throw new ValidacaoException("É obrigatório ao menos um endereço de entrega.");
        }
        var cliente = new Cliente
        {
            Nome = clienteCreateDto.Nome,
            Genero = clienteCreateDto.Genero,
            DataNascimento = clienteCreateDto.DataNascimento,
            Cpf = clienteCreateDto.Cpf,
            Email = clienteCreateDto.Email,
            SenhaHash = clienteCreateDto.Senha,
            TelefoneTipo = clienteCreateDto.TelefoneTipo,
            TelefoneDdd = clienteCreateDto.TelefoneDdd,
            TelefoneNumero = clienteCreateDto.TelefoneNumero,
            Enderecos = clienteCreateDto.Enderecos.Select(e => new Endereco
            {
                Nome = e.Nome,
                Tipo = Enum.Parse<TipoEndereco>(e.TipoEndereco, true),
                TipoResidencia = e.TipoDeResidencia,
                TipoLogradouro = e.TipoLogradouro,
                Logradouro = e.Logradouro,
                Numero = e.Numero,
                Complemento = e.Complemento,
                Bairro = e.Bairro,
                Cidade = e.Cidade,
                Estado = e.Estado,
                Cep = e.Cep,
                Pais = e.Pais,
                Observacoes = e.Observacao
            }).ToList(),
            Cartoes = clienteCreateDto.CartoesCredito.Select(c => new CartaoCredito
            {
                NumeroCartao = c.Numero,
                NomeImpresso = c.NomeTitular,
                DataValidade = c.DataValidade,
                Bandeira = c.Bandeira,
                Preferencial = c.Preferencial,
                CodigoSeguranca = c.CodigoSeguranca
            }).ToList()
        };

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        return ParaResponseDto(cliente);
    }

    // RF0021: o cliente precisa ter nome (não há RN específica no DRS; decisão declarada)
    private static void ValidarNome(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ValidacaoException("O nome do cliente é obrigatório.");
        }
    }

    public async Task<List<ClienteResponseDto>> ConsultarAsync()
    {
        List<Cliente> clientes = await _context.Clientes
            .Include(c => c.Enderecos)
            .Include(c => c.Cartoes)
            .ToListAsync();
        return clientes.Select(ParaResponseDto).ToList();
    }

    public async Task<ClienteResponseDto?> ConsultarPorIdAsync(int id)
    {
        var cliente = await _context.Clientes
            .Include(c => c.Enderecos)
            .Include(c => c.Cartoes)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente == null)
        {
            return null;
        }

        return ParaResponseDto(cliente);
    }

    public async Task AtualizarAsync(ClienteUpdateDto clienteUpdateDto, int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            throw new Exception("Cliente não encontrado");
        }
        ValidarNome(clienteUpdateDto.Nome);

        cliente.Nome = clienteUpdateDto.Nome;
        cliente.Genero = clienteUpdateDto.Genero;
        cliente.DataNascimento = clienteUpdateDto.DataNascimento;
        cliente.Cpf = clienteUpdateDto.Cpf;
        cliente.Email = clienteUpdateDto.Email;
        cliente.TelefoneTipo = clienteUpdateDto.TelefoneTipo;
        cliente.TelefoneDdd = clienteUpdateDto.TelefoneDdd;
        cliente.TelefoneNumero = clienteUpdateDto.TelefoneNumero;

        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }

    public async Task InativarAsync(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            throw new Exception("Cliente não encontrado");
        }

        cliente.Ativo = false;

        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }

    private ClienteResponseDto ParaResponseDto(Cliente cliente)
    {
        return new ClienteResponseDto
        {
            Id = cliente.Id,
            Codigo = cliente.Codigo,
            Nome = cliente.Nome,
            Genero = cliente.Genero,
            DataNascimento = cliente.DataNascimento,
            Cpf = cliente.Cpf,
            Email = cliente.Email,
            TelefoneTipo = cliente.TelefoneTipo,
            TelefoneDdd = cliente.TelefoneDdd,
            TelefoneNumero = cliente.TelefoneNumero,
            Ativo = cliente.Ativo,
            Ranking = cliente.Ranking,
            Enderecos = cliente.Enderecos.Select(e => new EnderecoResponseDto
            {
                Id = e.Id,
                Nome = e.Nome,
                TipoEndereco = e.Tipo.ToString(),
                TipoDeResidencia = e.TipoResidencia,
                TipoLogradouro = e.TipoLogradouro,
                Logradouro = e.Logradouro,
                Numero = e.Numero,
                Complemento = e.Complemento,
                Bairro = e.Bairro,
                Cidade = e.Cidade,
                Estado = e.Estado,
                Cep = e.Cep,
                Pais = e.Pais,
                Observacao = e.Observacoes
            }).ToList(),
            Cartoes = cliente.Cartoes.Select(c => new CartaoCreditoResponseDto
            {
                Id = c.Id,
                Numero = c.NumeroCartao,
                NomeTitular = c.NomeImpresso,
                DataValidade = c.DataValidade,
                Bandeira = c.Bandeira,
                Preferencial = c.Preferencial
            }).ToList()
        };
    }

   
    public async Task ReativarAsync(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            throw new Exception("Cliente não encontrado");
        }

        cliente.Ativo = true;

        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }

    public async Task<EnderecoResponseDto> AdicionarEnderecoAsync(EnderecoDto enderecoCreateDto, int clienteId)
    {
        var cliente = await _context.Clientes.FindAsync(clienteId);
        if (cliente == null)
        {
            throw new Exception("Cliente não encontrado");
        }

        var endereco = new Endereco
        {
            Nome = enderecoCreateDto.Nome,
            Tipo = Enum.Parse<TipoEndereco>(enderecoCreateDto.TipoEndereco, true),
            TipoResidencia = enderecoCreateDto.TipoDeResidencia,
            TipoLogradouro = enderecoCreateDto.TipoLogradouro,
            Logradouro = enderecoCreateDto.Logradouro,
            Numero = enderecoCreateDto.Numero,
            Complemento = enderecoCreateDto.Complemento,
            Bairro = enderecoCreateDto.Bairro,
            Cidade = enderecoCreateDto.Cidade,
            Estado = enderecoCreateDto.Estado,
            Cep = enderecoCreateDto.Cep,
            Pais = enderecoCreateDto.Pais,
            Observacoes = enderecoCreateDto.Observacao
        };

        cliente.Enderecos.Add(endereco);
        await _context.SaveChangesAsync();

        return new EnderecoResponseDto
        {
            Id = endereco.Id,
            Nome = endereco.Nome,
            TipoEndereco = endereco.Tipo.ToString(),
            TipoDeResidencia = endereco.TipoResidencia,
            TipoLogradouro = endereco.TipoLogradouro,
            Logradouro = endereco.Logradouro,
            Numero = endereco.Numero,
            Complemento = endereco.Complemento,
            Bairro = endereco.Bairro,
            Cidade = endereco.Cidade,
            Estado = endereco.Estado,
            Cep = endereco.Cep,
            Pais = endereco.Pais,
            Observacao = endereco.Observacoes
        };
    }

}