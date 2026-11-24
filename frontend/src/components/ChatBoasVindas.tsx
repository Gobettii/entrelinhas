import Box from "@mui/material/Box";
import Chip from "@mui/material/Chip";
import Typography from "@mui/material/Typography";
import { useChatVariante } from "../contexts/ChatVarianteContext";

const SUGESTOES = [
  "Quero um livro de fantasia",
  "Quanto tem de páginas o livro que comprei por último?",
  "Qual livro você me recomenda hoje?",
];

// Estado vazio da conversa: boas-vindas e as 3 sugestões clicáveis
export default function ChatBoasVindas({ onSugestao }: { onSugestao: (texto: string) => void }) {
  const { prefixo } = useChatVariante();

  return (
    <Box sx={{ margin: "auto", textAlign: "center", maxWidth: 520 }}>
      <Typography variant="h6" sx={{ marginBottom: 1 }}>
        Olá! Sou o assistente de leitura da Entrelinhas.
      </Typography>
      <Typography variant="body2" sx={{ color: "text.secondary", marginBottom: 2 }}>
        Peça uma indicação ou tire dúvidas sobre os livros do catálogo e sobre as suas compras.
      </Typography>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", justifyContent: "center" }}>
        {SUGESTOES.map((s) => (
          <Chip
            key={s}
            label={s}
            variant="outlined"
            onClick={() => onSugestao(s)}
            aria-label={`Usar a sugestão: ${s}`}
            data-testid={`${prefixo}-sugestao`}
          />
        ))}
      </Box>
    </Box>
  );
}
