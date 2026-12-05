import { useState } from "react";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import ThumbUpOutlinedIcon from "@mui/icons-material/ThumbUpOutlined";
import ThumbDownOutlinedIcon from "@mui/icons-material/ThumbDownOutlined";
import { useChatVariante } from "../contexts/ChatVarianteContext";

interface ChatFeedbackProps {
  util: boolean | null;
  // Devolve true se a avaliação foi registrada; em caso de falha, o estado anterior é mantido
  onAvaliar: (util: boolean) => Promise<boolean>;
}

export default function ChatFeedback({ util, onAvaliar }: ChatFeedbackProps) {
  const { prefixo } = useChatVariante();
  const [enviando, setEnviando] = useState(false);
  const [confirmado, setConfirmado] = useState(false);

  async function avaliar(valor: boolean) {
    if (enviando) return;
    setEnviando(true);
    const registrado = await onAvaliar(valor);
    setEnviando(false);
    if (registrado) setConfirmado(true);
  }

  return (
    <Box sx={{ display: "flex", alignItems: "center", gap: 1, marginTop: 1, flexWrap: "wrap" }}>
      <Button
        size="small"
        variant={util === true ? "contained" : "outlined"}
        startIcon={<ThumbUpOutlinedIcon fontSize="small" />}
        onClick={() => avaliar(true)}
        disabled={enviando}
        aria-pressed={util === true}
        aria-label="Marcar esta resposta como útil"
        data-testid={`${prefixo}-feedback-util`}
      >
        Útil
      </Button>
      <Button
        size="small"
        variant={util === false ? "contained" : "outlined"}
        startIcon={<ThumbDownOutlinedIcon fontSize="small" />}
        onClick={() => avaliar(false)}
        disabled={enviando}
        aria-pressed={util === false}
        aria-label="Marcar esta resposta como não útil"
        data-testid={`${prefixo}-feedback-nao-util`}
      >
        Não útil
      </Button>
      {confirmado && (
        <Typography variant="caption" sx={{ color: "text.secondary" }} role="status" data-testid={`${prefixo}-feedback-confirmacao`}>
          Obrigado pelo feedback
        </Typography>
      )}
    </Box>
  );
}
