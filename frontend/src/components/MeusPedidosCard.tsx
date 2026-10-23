import { corDoStatus, formatarData, type Pedido } from "../types/Pedido";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Chip from "@mui/material/Chip";

// Pedido do cliente com seus status (consulta do cliente e do administrador)
export default function MeuPedidoCard({ pedido }: { pedido: Pedido }) {
  return (
    <Card sx={{ marginBottom: 2 }} data-testid={`card-pedido-${pedido.id}`}>
      <CardContent>
        <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <Typography variant="subtitle1">Pedido #{pedido.id} — {formatarData(pedido.dataCriacao)}</Typography>
          <Chip
            label={pedido.status}
            color={corDoStatus(pedido.status)}
            size="small"
            data-testid={`status-card-pedido-${pedido.id}`}
          />
        </Box>

        <Box sx={{ marginTop: 1.5, paddingTop: 1.5, borderTop: "1px solid", borderColor: "divider" }}>
          {pedido.itens.map((item) => (
            <Box key={item.livroId} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }}>
              <Typography variant="body2" color="text.secondary">
                {item.titulo} × {item.quantidade}
              </Typography>
              <Typography variant="body2">R$ {(item.precoUnitario * item.quantidade).toFixed(2)}</Typography>
            </Box>
          ))}
        </Box>

        <Typography variant="body2" sx={{ marginTop: 1 }}>
          Total: R$ {pedido.total.toFixed(2)} (frete R$ {pedido.frete.toFixed(2)})
        </Typography>
        <Typography variant="body2" color="text.secondary">
          Pagamento: {pedido.pagamentos.map((p) => `${p.descricao} (R$ ${p.valor.toFixed(2)})`).join(", ")}
        </Typography>
        <Typography variant="body2" color="text.secondary">Entrega: {pedido.enderecoEntrega}</Typography>
        {pedido.cupomTrocaGerado && (
          <Typography variant="body2" color="info.main">
            Cupom de troca gerado: {pedido.cupomTrocaGerado.codigo} — R$ {pedido.cupomTrocaGerado.valor.toFixed(2)}
          </Typography>
        )}

        <Box sx={{ marginTop: 1.5 }} data-testid={`historico-pedido-${pedido.id}`}>
          <Typography variant="body2" sx={{ fontWeight: 600 }}>Histórico</Typography>
          {pedido.historico.map((h, i) => (
            <Typography key={i} variant="caption" component="div" color="text.secondary">
              {formatarData(h.dataHora)} — {h.status}{h.observacao ? `: ${h.observacao}` : ""}
            </Typography>
          ))}
        </Box>
      </CardContent>
    </Card>
  );
}
