import { usePedidos } from "../contexts/PedidoContext";
import { useSessao } from "../contexts/SessaoContext";
import MeuPedidoCard from "../components/MeusPedidosCard";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

export default function MeusPedidos() {
  const { pedidos } = usePedidos();
  const { usuarioAtual } = useSessao();

  if (!usuarioAtual) return null;

  const meusPedidos = pedidos.filter((p) => p.clienteId === usuarioAtual.id);

  return (
    <Box sx={{ padding: 3, maxWidth: 600 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Meus Pedidos</Typography>
      {meusPedidos.length === 0 && <Typography>Você ainda não fez nenhum pedido.</Typography>}
      {meusPedidos.map((pedido) => (
        <MeuPedidoCard key={pedido.id} pedido={pedido} />
      ))}
    </Box>
  );
}