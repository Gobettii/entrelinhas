import { useEffect } from "react";
import { Link } from "react-router-dom";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import IconButton from "@mui/material/IconButton";
import Paper from "@mui/material/Paper";
import Typography from "@mui/material/Typography";
import CloseIcon from "@mui/icons-material/Close";
import OpenInFullIcon from "@mui/icons-material/OpenInFull";
import ChatListaMensagens from "./ChatListaMensagens";
import ChatEntrada from "./ChatEntrada";
import ChatBoasVindas from "./ChatBoasVindas";
import { useChat } from "../hooks/useChat";

interface ChatWidgetPainelProps {
  id: string;
  clienteId: number;
  aberto: boolean;
  // O histórico só é lido depois da primeira abertura
  carregar: boolean;
  onFechar: () => void;
}

const TITULO_ID = "widget-chat-titulo";

// Painel do widget: mesma conversa e mesmas funções da página /assistente (useChat)
export default function ChatWidgetPainel({ id, clienteId, aberto, carregar, onFechar }: ChatWidgetPainelProps) {
  const chat = useChat(clienteId, carregar);
  const { inputRef, carregandoHistorico } = chat;

  // Ao abrir (e quando o histórico termina de carregar), o foco vai para o campo de pergunta
  useEffect(() => {
    if (aberto && !carregandoHistorico) inputRef.current?.focus();
  }, [aberto, carregandoHistorico, inputRef]);

  return (
    <Paper
      id={id}
      role="dialog"
      aria-labelledby={TITULO_ID}
      elevation={8}
      data-testid="widget-chat-painel"
      sx={{
        display: aberto ? "flex" : "none",
        flexDirection: "column",
        position: "fixed",
        bottom: 96,
        right: { xs: 16, sm: 24 },
        left: { xs: 16, sm: "auto" },
        width: { sm: 380 },
        height: 560,
        maxHeight: "calc(100vh - 120px)",
        zIndex: (t) => t.zIndex.drawer + 1,
        overflow: "hidden",
      }}
    >
      <Box
        sx={{
          display: "flex",
          alignItems: "center",
          gap: 0.5,
          paddingX: 2,
          paddingY: 1,
          backgroundColor: "primary.main",
          color: "primary.contrastText",
        }}
      >
        <Typography id={TITULO_ID} variant="subtitle1" sx={{ flexGrow: 1, fontWeight: 600 }}>
          Assistente de leitura
        </Typography>
        <IconButton
          component={Link}
          to="/assistente"
          size="small"
          color="inherit"
          aria-label="Abrir o assistente em tela cheia"
          title="Abrir em tela cheia"
          data-testid="widget-chat-tela-cheia"
        >
          <OpenInFullIcon fontSize="small" />
        </IconButton>
        <IconButton
          size="small"
          color="inherit"
          onClick={onFechar}
          aria-label="Fechar o painel do assistente"
          data-testid="widget-chat-fechar"
        >
          <CloseIcon fontSize="small" />
        </IconButton>
      </Box>

      {chat.erro && (
        <Alert severity="error" onClose={() => chat.setErro(null)} sx={{ margin: 1 }} data-testid="widget-chat-erro">
          {chat.erro}
        </Alert>
      )}

      {carregandoHistorico ? (
        <Box sx={{ flexGrow: 1, display: "flex", alignItems: "center", justifyContent: "center" }}>
          <Typography variant="body2" sx={{ color: "text.secondary" }}>Carregando conversa...</Typography>
        </Box>
      ) : (
        <ChatListaMensagens
          mensagens={chat.mensagens}
          enviando={chat.enviando}
          onAvaliar={chat.avaliar}
          onSalvarPreferencia={chat.salvarPreferencia}
          vazio={<ChatBoasVindas onSugestao={chat.usarSugestao} />}
        />
      )}
      <ChatEntrada
        valor={chat.pergunta}
        onChange={chat.setPergunta}
        onEnviar={chat.enviar}
        enviando={chat.enviando || carregandoHistorico}
        inputRef={inputRef}
      />
    </Paper>
  );
}
