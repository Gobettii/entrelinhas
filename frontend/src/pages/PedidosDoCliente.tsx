import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useClientes } from "../contexts/ClientesContext";
import { listarPedidos } from "../services/pedidos";
import type { Pedido } from "../types/Pedido";
import MeuPedidoCard from "../components/MeusPedidosCard";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";

export default function PedidosDoCliente() {
  const { id } = useParams();
  const { clientes } = useClientes();
  const [pedidos, setPedidos] = useState<Pedido[] | null>(null);

  const cliente = clientes.find((c) => c.id === id);

  useEffect(() => {
    if (id) {
      listarPedidos({ clienteId: id }).then(setPedidos).catch(() => setPedidos([]));
    }
  }, [id]);

  if (!cliente) return <Typography sx={{ padding: 3 }}>Cliente não encontrado.</Typography>;

  return (
    <Box sx={{ padding: 3, maxWidth: 650 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Pedidos de {cliente.nome}</Typography>

      {pedidos?.length === 0 && <Typography>Este cliente ainda não fez pedidos.</Typography>}

      {pedidos?.map((pedido) => <MeuPedidoCard key={pedido.id} pedido={pedido} />)}
    </Box>
  );
}
