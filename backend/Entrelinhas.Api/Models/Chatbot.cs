namespace Entrelinhas.Api.Models;

// RNF0044 (IA): entidades do chatbot de recomendação.
// Contrato: CONTRATO_CHATBOT.md v2.1 (seções 2, 6 e 9).

public enum TipoPreferencia
{
    Categoria,
    Autor
}

// Perfil: o cliente marcou na tela de perfil. Conversa: ele declarou no chat.
public enum OrigemPreferencia
{
    Perfil,
    Conversa
}

public enum PapelMensagem
{
    Cliente,
    Assistente
}

// Categorias e autores que o cliente gosta (alimenta o prompt e o dataset)
public class PreferenciaCliente
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public TipoPreferencia Tipo { get; set; }
    public string Valor { get; set; } = string.Empty;
    public OrigemPreferencia Origem { get; set; }
    public DateTime DataCriacao { get; set; }
}

// Uma linha por mensagem. Nas do assistente, guarda tudo o que é preciso para
// auditar a resposta e reaproveitá-la no treino (contexto enviado, saída bruta, validação).
public class MensagemChat
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public PapelMensagem Papel { get; set; }

    // Cliente: a pergunta (até 300 caracteres). Assistente: texto final já com títulos preenchidos.
    public string Texto { get; set; } = string.Empty;

    // Somente do assistente
    public string? TipoResposta { get; set; }                   // recomendacao, duvida, ...
    public List<int> LivroIds { get; set; } = new();            // livros recomendados (integer[])
    public string? ContextoJson { get; set; }                   // prompt exato enviado ao modelo
    public string? SaidaBruta { get; set; }                     // JSON como o modelo devolveu
    public int? VersaoModeloId { get; set; }
    public VersaoModelo? VersaoModelo { get; set; }
    public string? ResultadoValidacao { get; set; }             // "ok" ou a regra violada
    public int Tentativas { get; set; }                         // 1 ou 2 (uma nova tentativa)

    public DateTime DataCriacao { get; set; }
}

// Avaliação útil / não útil de uma resposta do assistente (critério d do enunciado)
public class FeedbackResposta
{
    public int Id { get; set; }
    public int MensagemChatId { get; set; }
    public MensagemChat? MensagemChat { get; set; }
    public bool Util { get; set; }
    public DateTime DataCriacao { get; set; }
}

// Cada treinamento gera uma versão. Só uma fica ativa por vez.
public class VersaoModelo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;            // entrelinhas-rec:v1
    public DateTime DataCriacao { get; set; }
    public string HashDataset { get; set; } = string.Empty;     // SHA-256 do dataset de treino
    public int ExemplosHerdados { get; set; }                   // vindos da versão anterior
    public int ExemplosNovos { get; set; }                      // novas vendas e feedbacks
    public string Metricas { get; set; } = "{}";                // JSON com o resultado da avaliação
    public bool Aprovada { get; set; }
    public bool Ativa { get; set; }
}