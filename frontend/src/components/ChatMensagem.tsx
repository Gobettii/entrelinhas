import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import ChatLivroCard from "./ChatLivroCard";
import ChatFeedback from "./ChatFeedback";
import ChatSugestoesPreferencia from "./ChatSugestoesPreferencia";
import { useChatVariante } from "../contexts/ChatVarianteContext";
import type { MensagemChatTela } from "../types/Chat";
import type { SugestaoPreferencia } from "../types/Preferencia";

interface ChatMensagemProps {
  mensagem: MensagemChatTela;
  onAvaliar: (mensagemId: number, util: boolean) => Promise<boolean>;
  onSalvarPreferencia: (sugestao: SugestaoPreferencia) => Promise<boolean>;
}

// Cliente à direita, assistente à esquerda (com os livros indicados, sugestões de preferência e o feedback)
export default function ChatMensagem({ mensagem, onAvaliar, onSalvarPreferencia }: ChatMensagemProps) {
  const { prefixo, compacto } = useChatVariante();
  const doCliente = mensagem.papel === "cliente";

  return (
    <Box
      sx={{ alignSelf: doCliente ? "flex-end" : "flex-start", maxWidth: compacto ? "92%" : { xs: "92%", md: "75%" } }}
      data-testid={doCliente ? `${prefixo}-mensagem-cliente` : `${prefixo}-mensagem-assistente`}
    >
      <Typography variant="caption" sx={{ color: "text.secondary", display: "block", textAlign: doCliente ? "right" : "left" }}>
        {doCliente ? "Você" : "Assistente"}
      </Typography>
      <Box
        sx={{
          backgroundColor: doCliente ? "primary.main" : "background.paper",
          color: doCliente ? "primary.contrastText" : "text.primary",
          border: doCliente ? "none" : "1px solid",
          borderColor: "divider",
          borderRadius: 2,
          paddingX: 1.5,
          paddingY: 1,
        }}
      >
        <Typography variant="body2" sx={{ whiteSpace: "pre-line" }}>
          {mensagem.texto}
        </Typography>
      </Box>

      {!doCliente && mensagem.livros.length > 0 && (
        <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", marginTop: 1 }}>
          {mensagem.livros.map((livro) => (
            <ChatLivroCard key={livro.id} livro={livro} />
          ))}
        </Box>
      )}

      {!doCliente && mensagem.sugestoesPreferencia && mensagem.sugestoesPreferencia.length > 0 && (
        <ChatSugestoesPreferencia sugestoes={mensagem.sugestoesPreferencia} onSalvar={onSalvarPreferencia} />
      )}

      {!doCliente && (
        <ChatFeedback util={mensagem.util} onAvaliar={(util) => onAvaliar(mensagem.id, util)} />
      )}
    </Box>
  );
}
