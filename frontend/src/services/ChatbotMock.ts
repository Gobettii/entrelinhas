import { useLivros } from "../contexts/LivrosContext";

export function gerarRespostaBot(mensagemUsuario: string): string {
  const texto = mensagemUsuario.toLowerCase();

  const { livros } = useLivros();
  const categoriaEncontrada = livros.find((livro) =>
    texto.includes(livro.categoria.toLowerCase())
  );

  if (categoriaEncontrada) {
    const recomendacoes = livros.filter((l) => l.categoria === categoriaEncontrada.categoria);
    const titulos = recomendacoes.map((l) => l.titulo).join(", ");
    return `Encontrei alguns livros de ${categoriaEncontrada.categoria} pra você: ${titulos}. Quer saber mais sobre algum deles?`;
  }

  if (texto.includes("obrigad")) {
    return "Disponha! Se quiser mais recomendações, é só perguntar.";
  }

  if (texto.includes("oi") || texto.includes("olá") || texto.includes("ola")) {
    return "Olá! Posso te ajudar a encontrar um livro. Me conta que tipo de história você curte (ficção, romance, etc)?";
  }

  return "Não encontrei nada exatamente sobre isso, mas me diga um gênero (ex: ficção científica) que eu busco recomendações no catálogo!";
}