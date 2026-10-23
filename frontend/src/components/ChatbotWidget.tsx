import { useState, useRef, useEffect } from "react";
import type { Mensagem } from "../types/Mensagem";
import { gerarRespostaBot } from "../services/ChatbotMock";
import Fab from "@mui/material/Fab";
import Paper from "@mui/material/Paper";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import TextField from "@mui/material/TextField";
import IconButton from "@mui/material/IconButton";
import ChatIcon from "@mui/icons-material/Chat";
import CloseIcon from "@mui/icons-material/Close";
import SendIcon from "@mui/icons-material/Send";

const mensagemInicial: Mensagem = {
  id: "inicial",
  autor: "bot",
  texto: "Olá! Sou o assistente da Entrelinhas. Me diga um gênero de livro que você gosta e eu te dou algumas sugestões!",
};

export default function ChatbotWidget() {
  const [aberto, setAberto] = useState(false);
  const [mensagens, setMensagens] = useState<Mensagem[]>([mensagemInicial]);
  const [textoInput, setTextoInput] = useState("");
  const fimDasMensagensRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    fimDasMensagensRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [mensagens]);

  function handleEnviar() {
    if (!textoInput.trim()) return;

    const mensagemUsuario: Mensagem = { id: `m${Date.now()}`, autor: "usuario", texto: textoInput };
    setMensagens((atual) => [...atual, mensagemUsuario]);
    setTextoInput("");

    setTimeout(() => {
      const resposta: Mensagem = { id: `m${Date.now() + 1}`, autor: "bot", texto: gerarRespostaBot(textoInput) };
      setMensagens((atual) => [...atual, resposta]);
    }, 600);
  }

  function handleKeyDown(e: React.KeyboardEvent) {
    if (e.key === "Enter") handleEnviar();
  }

  if (!aberto) {
    return (
      <Fab color="primary" sx={{ position: "fixed", bottom: 24, right: 24 }} onClick={() => setAberto(true)}>
        <ChatIcon />
      </Fab>
    );
  }

  return (
    <Paper elevation={4} sx={{ position: "fixed", bottom: 24, right: 24, width: 320, height: 420, display: "flex", flexDirection: "column" }}>
      <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center", padding: 1.5, backgroundColor: "primary.main", color: "white" }}>
        <Typography variant="subtitle1">Assistente Entrelinhas</Typography>
        <IconButton size="small" onClick={() => setAberto(false)} sx={{ color: "white" }}>
          <CloseIcon fontSize="small" />
        </IconButton>
      </Box>

      <Box sx={{ flexGrow: 1, overflowY: "auto", padding: 1.5, display: "flex", flexDirection: "column", gap: 1 }}>
        {mensagens.map((msg) => (
          <Box
            key={msg.id}
            sx={{
              alignSelf: msg.autor === "usuario" ? "flex-end" : "flex-start",
              backgroundColor: msg.autor === "usuario" ? "primary.main" : "grey.200",
              color: msg.autor === "usuario" ? "white" : "black",
              borderRadius: 2,
              padding: 1,
              maxWidth: "80%",
            }}
          >
            <Typography variant="body2">{msg.texto}</Typography>
          </Box>
        ))}
        <div ref={fimDasMensagensRef} />
      </Box>

      <Box sx={{ display: "flex", gap: 1, padding: 1.5, borderTop: "1px solid #eee" }}>
        <TextField
          size="small"
          fullWidth
          placeholder="Digite sua mensagem..."
          value={textoInput}
          onChange={(e) => setTextoInput(e.target.value)}
          onKeyDown={handleKeyDown}
        />
        <IconButton color="primary" onClick={handleEnviar}>
          <SendIcon />
        </IconButton>
      </Box>
    </Paper>
  );
}