import { type Ref } from "react";
import Fab from "@mui/material/Fab";
import ChatIcon from "@mui/icons-material/Chat";
import CloseIcon from "@mui/icons-material/Close";

interface ChatWidgetBotaoProps {
  aberto: boolean;
  onClick: () => void;
  botaoRef: Ref<HTMLButtonElement>;
  painelId: string;
}

// Botão redondo fixo no canto inferior direito; vira "fechar" com o painel aberto
export default function ChatWidgetBotao({ aberto, onClick, botaoRef, painelId }: ChatWidgetBotaoProps) {
  return (
    <Fab
      color="primary"
      ref={botaoRef}
      onClick={onClick}
      aria-label={aberto ? "Fechar assistente de leitura" : "Abrir assistente de leitura"}
      aria-expanded={aberto}
      aria-controls={painelId}
      data-testid="widget-chat-botao"
      sx={{ position: "fixed", bottom: 24, right: 24, zIndex: (t) => t.zIndex.drawer + 1 }}
    >
      {aberto ? <CloseIcon /> : <ChatIcon />}
    </Fab>
  );
}
