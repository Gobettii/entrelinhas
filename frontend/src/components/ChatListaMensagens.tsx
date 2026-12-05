import { useEffect, useRef, type ReactNode } from "react";
import Box from "@mui/material/Box";
import CircularProgress from "@mui/material/CircularProgress";
import Typography from "@mui/material/Typography";
import ChatMensagem from "./ChatMensagem";
import { useChatVariante } from "../contexts/ChatVarianteContext";
import type { MensagemChatTela } from "../types/Chat";
import type { SugestaoPreferencia } from "../types/Preferencia";

interface ChatListaMensagensProps {
  mensagens: MensagemChatTela[];
  enviando: boolean;
  onAvaliar: (mensagemId: number, util: boolean) => Promise<boolean>;
  onSalvarPreferencia: (sugestao: SugestaoPreferencia) => Promise<boolean>;
  // Exibido quando ainda não há mensagens (boas-vindas e sugestões)
  vazio?: ReactNode;
}

export default function ChatListaMensagens({ mensagens, enviando, onAvaliar, onSalvarPreferencia, vazio }: ChatListaMensagensProps) {
  const { prefixo } = useChatVariante();
  const listaRef = useRef<HTMLDivElement>(null);

  // Rola só a área de mensagens (não a página) até a última mensagem
  useEffect(() => {
    const lista = listaRef.current;
    if (lista) lista.scrollTop = lista.scrollHeight;
  }, [mensagens, enviando]);

  return (
    <Box
      ref={listaRef}
      role="log"
      aria-live="polite"
      aria-label="Conversa com o assistente de leitura"
      data-testid={`${prefixo}-lista`}
      sx={{ flexGrow: 1, overflowY: "auto", padding: 2, display: "flex", flexDirection: "column", gap: 2 }}
    >
      {mensagens.length === 0 && !enviando && vazio}

      {mensagens.map((mensagem) => (
        <ChatMensagem key={mensagem.id} mensagem={mensagem} onAvaliar={onAvaliar} onSalvarPreferencia={onSalvarPreferencia} />
      ))}

      {enviando && (
        <Box
          sx={{ alignSelf: "flex-start", display: "flex", alignItems: "center", gap: 1, color: "text.secondary" }}
          role="status"
          data-testid={`${prefixo}-carregando`}
        >
          <CircularProgress size={16} color="inherit" />
          <Typography variant="body2">Pensando...</Typography>
        </Box>
      )}
    </Box>
  );
}
