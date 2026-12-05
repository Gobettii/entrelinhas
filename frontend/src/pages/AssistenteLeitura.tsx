import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Paper from "@mui/material/Paper";
import Typography from "@mui/material/Typography";
import ChatListaMensagens from "../components/ChatListaMensagens";
import ChatEntrada from "../components/ChatEntrada";
import ChatBoasVindas from "../components/ChatBoasVindas";
import { useSessao } from "../contexts/SessaoContext";
import { useChat } from "../hooks/useChat";

// RNF0044 (IA): chat de recomendação do perfil cliente
export default function AssistenteLeitura() {
  const { usuarioAtual } = useSessao();
  const clienteId = Number(usuarioAtual?.id);
  const chat = useChat(clienteId);

  return (
    <Box sx={{ padding: 3 }} data-testid="chat-pagina">
      <Typography variant="h5" sx={{ marginBottom: 2 }}>
        Assistente de leitura
      </Typography>

      {chat.erro && (
        <Alert severity="error" onClose={() => chat.setErro(null)} sx={{ marginBottom: 2 }} data-testid="chat-erro">
          {chat.erro}
        </Alert>
      )}

      <Paper
        elevation={1}
        sx={{ display: "flex", flexDirection: "column", height: "calc(100vh - 220px)", minHeight: 420 }}
      >
        {chat.carregandoHistorico ? (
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
          enviando={chat.enviando || chat.carregandoHistorico}
          inputRef={chat.inputRef}
        />
      </Paper>
    </Box>
  );
}
