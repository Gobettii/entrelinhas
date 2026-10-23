import { useEffect, useState } from "react";
import { formatarData } from "../types/Pedido";
import type { Notificacao } from "../types/Troca";
import { listarNotificacoes, marcarNotificacaoComoLida } from "../services/trocas";
import IconButton from "@mui/material/IconButton";
import Badge from "@mui/material/Badge";
import Menu from "@mui/material/Menu";
import MenuItem from "@mui/material/MenuItem";
import Typography from "@mui/material/Typography";
import Box from "@mui/material/Box";
import NotificationsIcon from "@mui/icons-material/Notifications";

// RN0046: o cliente recebe as notificações (por exemplo, troca autorizada)
export default function SinoNotificacoes({ clienteId }: { clienteId: string }) {
  const [notificacoes, setNotificacoes] = useState<Notificacao[]>([]);
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);

  function carregar() {
    listarNotificacoes(clienteId).then(setNotificacoes).catch(() => undefined);
  }

  useEffect(carregar, [clienteId]); // eslint-disable-line react-hooks/exhaustive-deps

  function handleAbrir(e: React.MouseEvent<HTMLElement>) {
    setAnchorEl(e.currentTarget);
    carregar();
  }

  async function handleLer(notificacao: Notificacao) {
    if (notificacao.lida) return;
    const lida = await marcarNotificacaoComoLida(notificacao.id);
    setNotificacoes((lista) => lista.map((n) => (n.id === lida.id ? lida : n)));
  }

  const naoLidas = notificacoes.filter((n) => !n.lida).length;

  return (
    <>
      <IconButton color="inherit" onClick={handleAbrir} aria-label={`${naoLidas} notificações não lidas`} data-testid="botao-notificacoes">
        <Badge badgeContent={naoLidas} color="error" data-testid="contador-notificacoes">
          <NotificationsIcon />
        </Badge>
      </IconButton>
      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={() => setAnchorEl(null)}>
        {notificacoes.length === 0 && (
          <MenuItem disabled>Nenhuma notificação.</MenuItem>
        )}
        {notificacoes.map((n) => (
          <MenuItem
            key={n.id}
            onClick={() => handleLer(n)}
            sx={{ whiteSpace: "normal", maxWidth: 380, fontWeight: n.lida ? 400 : 600 }}
            data-testid={`notificacao-${n.id}`}
          >
            <Box>
              <Typography variant="body2" sx={{ fontWeight: "inherit" }}>{n.mensagem}</Typography>
              <Typography variant="caption" color="text.secondary">
                {formatarData(n.dataCriacao)}{n.lida ? "" : " — nova"}
              </Typography>
            </Box>
          </MenuItem>
        ))}
      </Menu>
    </>
  );
}
