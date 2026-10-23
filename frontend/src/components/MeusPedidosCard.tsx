import { useState } from "react";
import type { Pedido } from "../types/Pedido";
import { statusLabels } from "../types/Pedido";
import { usePedidos } from "../contexts/PedidoContext";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import TextField from "@mui/material/TextField";
import RadioGroup from "@mui/material/RadioGroup";
import Radio from "@mui/material/Radio";
import FormControlLabel from "@mui/material/FormControlLabel";
import MenuItem from "@mui/material/MenuItem";

export default function MeuPedidoCard({ pedido }: { pedido: Pedido }) {
  const { cancelarPedido, solicitarTroca, informarDespacho, confirmarRecebimento } = usePedidos();
  const [mostrarFormularioTroca, setMostrarFormularioTroca] = useState(false);
  const [motivo, setMotivo] = useState("");
  const [itemParaTroca, setItemParaTroca] = useState<number | null>(null);
  const [quantidadeTroca, setQuantidadeTroca] = useState(1);

  const podeCancelar = pedido.status === "EM_ABERTO" || pedido.status === "EM_PROCESSAMENTO";

  const itemSelecionado = pedido.itens.find((i) => i.livro.id === itemParaTroca);

  function handleSelecionarItem(livroId: number) {
    setItemParaTroca(livroId);
    setQuantidadeTroca(1);
  }

  function handleConfirmarTroca() {
    if (!motivo.trim() || itemParaTroca === null) return;
    solicitarTroca(pedido.id, motivo, itemParaTroca, quantidadeTroca);
    setMostrarFormularioTroca(false);
    setMotivo("");
    setItemParaTroca(null);
    setQuantidadeTroca(1);
  }

  return (
    <Card sx={{ marginBottom: 2 }}>
      <CardContent>
        <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <Typography variant="subtitle1">Pedido #{pedido.id.slice(-4)} — {pedido.dataCriacao}</Typography>
          <Chip label={statusLabels[pedido.status]} color={pedido.status === "CANCELADO" ? "default" : "primary"} size="small" />
        </Box>

        <Box sx={{ marginTop: 1.5, paddingTop: 1.5, borderTop: "1px solid", borderColor: "divider" }}>
          {pedido.itens.map((item) => (
            <Box key={item.livro.id} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }}>
              <Typography variant="body2" color="text.secondary">
                {item.livro.titulo} × {item.quantidade}
              </Typography>
              <Typography variant="body2">R$ {(item.livro.preco * item.quantidade).toFixed(2)}</Typography>
            </Box>
          ))}
        </Box>

        <Typography variant="body2" sx={{ marginTop: 1 }}>
          Total: R$ {pedido.total.toFixed(2)}
        </Typography>
        {pedido.parcelas > 1 && (
          <Typography variant="body2" color="text.secondary" sx={{ marginTop: 0.5 }}>
            Pago em {pedido.parcelas}x de R$ {(pedido.total / pedido.parcelas).toFixed(2)} sem juros
          </Typography>
        )}
        <Typography variant="body2">Entrega: {pedido.endereco.tag} — {pedido.endereco.cidade}</Typography>

        {pedido.motivoTroca && (
          <Typography variant="body2" sx={{ marginTop: 1, fontStyle: "italic" }}>
            Troca — {pedido.itemTrocaQuantidade}x {pedido.itens.find((i) => i.livro.id === pedido.itemTrocaId)?.livro.titulo}: {pedido.motivoTroca}
          </Typography>
        )}

        <Box sx={{ display: "flex", gap: 1, marginTop: 2, flexWrap: "wrap" }}>
          {podeCancelar && (
            <Button size="small" color="error" onClick={() => cancelarPedido(pedido.id)}>
              Cancelar pedido
            </Button>
          )}

          {pedido.status === "ENTREGUE" && !pedido.recebimentoConfirmado && (
            <Button size="small" onClick={() => confirmarRecebimento(pedido.id)}>
              Confirmar recebimento
            </Button>
          )}

          {pedido.status === "ENTREGUE" && !mostrarFormularioTroca && (
            <Button size="small" onClick={() => setMostrarFormularioTroca(true)}>
              Solicitar troca
            </Button>
          )}

          {pedido.status === "TROCA_ACEITA" && (
            <Button size="small" onClick={() => informarDespacho(pedido.id)}>
              Informar despacho do item
            </Button>
          )}
        </Box>

        {mostrarFormularioTroca && (
          <Box sx={{ marginTop: 2 }}>
            <Typography variant="body2">Qual item você quer trocar?</Typography>
            <RadioGroup value={itemParaTroca ?? ""} onChange={(e) => handleSelecionarItem(Number(e.target.value))}>
              {pedido.itens.map((item) => (
                <FormControlLabel
                  key={item.livro.id}
                  value={item.livro.id}
                  control={<Radio size="small" />}
                  label={`${item.livro.titulo} (você comprou ${item.quantidade})`}
                />
              ))}
            </RadioGroup>

            {itemSelecionado && (
              <TextField
                select
                label="Quantidade a trocar"
                size="small"
                value={quantidadeTroca}
                onChange={(e) => setQuantidadeTroca(Number(e.target.value))}
                sx={{ width: 200, marginTop: 1 }}
              >
                {Array.from({ length: itemSelecionado.quantidade }, (_, i) => i + 1).map((n) => (
                  <MenuItem key={n} value={n}>{n} {n === 1 ? "unidade" : "unidades"}</MenuItem>
                ))}
              </TextField>
            )}

            <Box sx={{ display: "flex", gap: 1, marginTop: 1.5 }}>
              <TextField label="Motivo da troca" size="small" fullWidth value={motivo} onChange={(e) => setMotivo(e.target.value)} />
              <Button variant="contained" size="small" onClick={handleConfirmarTroca}>Enviar</Button>
            </Box>
          </Box>
        )}
      </CardContent>
    </Card>
  );
}