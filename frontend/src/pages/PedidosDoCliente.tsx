import { useParams } from "react-router-dom";
import { usePedidos } from "../contexts/PedidoContext";
import { useClientes } from "../contexts/ClientesContext";
import { statusLabels } from "../types/Pedido";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Chip from "@mui/material/Chip";
import Divider from "@mui/material/Divider";

export default function PedidosDoCliente() {
  const { id } = useParams();
  const { pedidos } = usePedidos();
  const { clientes } = useClientes();

  const cliente = clientes.find((c) => c.id === id);
  const pedidosDoCliente = pedidos.filter((p) => p.clienteId === id);

  if (!cliente) return <Typography sx={{ padding: 3 }}>Cliente não encontrado.</Typography>;

  return (
    <Box sx={{ padding: 3, maxWidth: 650 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Pedidos de {cliente.nome}</Typography>

      {pedidosDoCliente.length === 0 && <Typography>Este cliente ainda não fez pedidos.</Typography>}

      {pedidosDoCliente.map((pedido) => (
        <Card key={pedido.id} sx={{ marginBottom: 2 }}>
          <CardContent>
            <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
              <Typography variant="subtitle1">Pedido #{pedido.id.slice(-4)} — {pedido.dataCriacao}</Typography>
              <Chip label={statusLabels[pedido.status]} color="primary" size="small" />
            </Box>

            <Divider sx={{ marginY: 1 }} />

            <Typography variant="body2"><strong>Itens:</strong></Typography>
            {pedido.itens.map((item) => (
              <Typography key={item.livro.id} variant="body2">
                — {item.livro.titulo} (x{item.quantidade}) — R$ {(item.livro.preco * item.quantidade).toFixed(2)}
              </Typography>
            ))}

            <Typography variant="body2" sx={{ marginTop: 1 }}>
              <strong>Endereço de entrega:</strong> {pedido.endereco.tag} — {pedido.endereco.logradouro}, {pedido.endereco.numero} — {pedido.endereco.cidade}
            </Typography>

            <Typography variant="body2" sx={{ marginTop: 1 }}>
              <strong>Cupons aplicados:</strong> {pedido.cuponsAplicados.length > 0 ? pedido.cuponsAplicados.map((c) => c.codigo).join(", ") : "Nenhum"}
            </Typography>

            <Typography variant="body2">
              <strong>Cartões usados:</strong> {pedido.cartoesUsados.length > 0 ? `${pedido.cartoesUsados.length} cartão(ões)` : "Nenhum (só cupom)"}
            </Typography>

            <Typography variant="body2">
              <strong>Parcelamento:</strong>{" "}
              {pedido.parcelas > 1 ? `${pedido.parcelas}x de R$ ${(pedido.total / pedido.parcelas).toFixed(2)} sem juros` : "À vista"}
            </Typography>

            {pedido.motivoTroca && (
              <Typography variant="body2" sx={{ marginTop: 1 }}>
                <strong>Troca solicitada:</strong> {pedido.itemTrocaQuantidade}x{" "}
                {pedido.itens.find((i) => i.livro.id === pedido.itemTrocaId)?.livro.titulo} — {pedido.motivoTroca}
              </Typography>
            )}

            {pedido.itemVoltouEstoque !== undefined && (
              <Typography variant="body2">
                <strong>Item da troca:</strong> {pedido.itemVoltouEstoque ? "Retornou ao estoque" : "Não retornou ao estoque"}
              </Typography>
            )}

            <Typography variant="h6" sx={{ marginTop: 1 }}>Total: R$ {pedido.total.toFixed(2)}</Typography>
          </CardContent>
        </Card>
      ))}
    </Box>
  );
}