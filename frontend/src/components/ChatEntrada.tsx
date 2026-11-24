import { type KeyboardEvent, type Ref } from "react";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import TextField from "@mui/material/TextField";
import Typography from "@mui/material/Typography";
import SendIcon from "@mui/icons-material/Send";
import { MAXIMO_PERGUNTA } from "../services/chat";
import { useChatVariante } from "../contexts/ChatVarianteContext";

interface ChatEntradaProps {
  valor: string;
  onChange: (valor: string) => void;
  onEnviar: () => void;
  enviando: boolean;
  inputRef: Ref<HTMLInputElement>;
}

export default function ChatEntrada({ valor, onChange, onEnviar, enviando, inputRef }: ChatEntradaProps) {
  const { prefixo } = useChatVariante();
  const podeEnviar = valor.trim().length > 0 && !enviando;

  function handleKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    if (e.key === "Enter" && !e.nativeEvent.isComposing) {
      e.preventDefault();
      if (podeEnviar) onEnviar();
    }
  }

  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "flex-start", padding: 2, borderTop: "1px solid", borderColor: "divider" }}>
      <Box sx={{ flexGrow: 1 }}>
        <TextField
          fullWidth
          size="small"
          placeholder="Pergunte sobre livros, peça uma indicação..."
          value={valor}
          onChange={(e) => onChange(e.target.value.slice(0, MAXIMO_PERGUNTA))}
          onKeyDown={handleKeyDown}
          disabled={enviando}
          inputRef={inputRef}
          slotProps={{
            htmlInput: {
              maxLength: MAXIMO_PERGUNTA,
              "aria-label": "Sua pergunta para o assistente",
              "data-testid": `${prefixo}-input`,
            },
          }}
        />
        <Typography variant="caption" sx={{ color: "text.secondary", display: "block", textAlign: "right" }} data-testid={`${prefixo}-contador`}>
          {valor.length}/{MAXIMO_PERGUNTA}
        </Typography>
      </Box>
      <Button
        variant="contained"
        endIcon={<SendIcon />}
        onClick={onEnviar}
        disabled={!podeEnviar}
        aria-label="Enviar pergunta"
        data-testid={`${prefixo}-enviar`}
      >
        Enviar
      </Button>
    </Box>
  );
}
