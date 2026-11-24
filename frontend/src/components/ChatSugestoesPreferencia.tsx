import { useState } from "react";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import BookmarkAddOutlinedIcon from "@mui/icons-material/BookmarkAddOutlined";
import type { SugestaoPreferencia } from "../types/Preferencia";
import { useChatVariante } from "../contexts/ChatVarianteContext";

interface ChatSugestoesPreferenciaProps {
  sugestoes: SugestaoPreferencia[];
  // Devolve true se a preferência foi gravada; em caso de falha o botão continua disponível
  onSalvar: (sugestao: SugestaoPreferencia) => Promise<boolean>;
}

// Critério (e): o cliente confirma a preferência sugerida pela conversa (origem Conversa)
export default function ChatSugestoesPreferencia({ sugestoes, onSalvar }: ChatSugestoesPreferenciaProps) {
  const { prefixo } = useChatVariante();
  const [salvas, setSalvas] = useState<string[]>([]);
  const [salvando, setSalvando] = useState<string | null>(null);

  const chave = (s: SugestaoPreferencia) => `${s.tipo}:${s.valor}`;

  async function salvar(sugestao: SugestaoPreferencia) {
    if (salvando) return;
    setSalvando(chave(sugestao));
    const ok = await onSalvar(sugestao);
    setSalvando(null);
    if (ok) setSalvas((atuais) => [...atuais, chave(sugestao)]);
  }

  return (
    <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", alignItems: "center", marginTop: 1 }}>
      {sugestoes.map((s) =>
        salvas.includes(chave(s)) ? (
          <Typography key={chave(s)} variant="caption" sx={{ color: "text.secondary" }} role="status" data-testid={`${prefixo}-preferencia-confirmacao`}>
            Preferência salva: {s.valor}
          </Typography>
        ) : (
          <Button
            key={chave(s)}
            size="small"
            variant="text"
            startIcon={<BookmarkAddOutlinedIcon fontSize="small" />}
            onClick={() => salvar(s)}
            disabled={salvando !== null}
            aria-label={`Salvar ${s.valor} como preferência de ${s.tipo === "Autor" ? "autor" : "categoria"}`}
            data-testid={`${prefixo}-salvar-preferencia`}
          >
            Salvar {s.valor} como preferência
          </Button>
        ),
      )}
    </Box>
  );
}
