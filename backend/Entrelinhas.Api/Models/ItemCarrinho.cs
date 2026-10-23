namespace Entrelinhas.Api.Models;

// RN0044: item no carrinho fica bloqueado até ExpiraEm
public class ItemCarrinho
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public int LivroId { get; set; }
    public Livro? Livro { get; set; }
    public int Quantidade { get; set; }
    public DateTime IncluidoEm { get; set; }
    public DateTime ExpiraEm { get; set; } // passado o prazo, o item é exibido como removido (RNF0042)
}
