import { useState } from "react";
import { usePedidos } from "../contexts/PedidoContext";
import { useClientes } from "../contexts/ClientesContext";
import { useCupons } from "../contexts/CuponsContext";
import { statusLabels, proximosStatusAdmin, statusAnterior, type StatusPedido } from "../types/Pedido";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import TextField from "@mui/material/TextField";
import Select from "@mui/material/Select";
import MenuItem from "@mui/material/MenuItem";
import FormControl from "@mui/material/FormControl";
import InputLabel from "@mui/material/InputLabel";
import Stack from "@mui/material/Stack";
import Table from "@mui/material/Table";
import TableBody from "@mui/material/TableBody";
import TableCell from "@mui/material/TableCell";
import TableContainer from "@mui/material/TableContainer";
import TableHead from "@mui/material/TableHead";
import TableRow from "@mui/material/TableRow";
import Paper from "@mui/material/Paper";
import Chip from "@mui/material/Chip";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogTitle from "@mui/material/DialogTitle";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogActions from "@mui/material/DialogActions";

const statusOptions = Object.keys(statusLabels) as StatusPedido[];
const PERCENTUAL_CUPOM_TROCA = 0.8; // cupom vale 80% do valor do item trocado

export default function PainelAdmin() {
  const { clientes } = useClientes();
  const { pedidos, alterarStatus, reverterStatus, confirmarRecebimentoTroca } = usePedidos();
  const { adicionarCupom } = useCupons();
  const { enqueueSnackbar } = useSnackbar();
  const [busca, setBusca] = useState("");
  const [filtroStatus, setFiltroStatus] = useState<StatusPedido | "todos">("todos");
  const [atualizando, setAtualizando] = useState<string | null>(null);
  const [pedidoParaConfirmar, setPedidoParaConfirmar] = useState<string | null>(null);

  function nomeCliente(clienteId: string) {
    return clientes.find((c) => c.id === clienteId)?.nome || "Desconhecido";
  }

  function handleAlterarStatus(pedidoId: string, novoStatus: StatusPedido) {
    setAtualizando(pedidoId);
    alterarStatus(pedidoId, novoStatus);
    setTimeout(() => setAtualizando(null), 500);
  }

  function handleReverter(pedidoId: string) {
    setAtualizando(pedidoId);
    reverterStatus(pedidoId);
    setTimeout(() => setAtualizando(null), 500);
  }

  function handleConfirmarComEstoque(voltaEstoque: boolean) {
    if (!pedidoParaConfirmar) return;

    const pedido = pedidos.find((p) => p.id === pedidoParaConfirmar);
    if (pedido && pedido.itemTrocaId && pedido.itemTrocaQuantidade) {
      const itemTrocado = pedido.itens.find((i) => i.livro.id === pedido.itemTrocaId);
      if (itemTrocado) {
        const valorIntegral = itemTrocado.livro.preco * pedido.itemTrocaQuantidade;
        const valorCupom = Math.round(valorIntegral * PERCENTUAL_CUPOM_TROCA * 100) / 100;
        const codigoCupom = `TROCA-${pedido.id.slice(-4)}`;

        adicionarCupom({
          codigo: codigoCupom,
          tipo: "troca",
          valor: valorCupom,
          clienteId: pedido.clienteId,
          visualizado: false,
        });

        enqueueSnackbar(`Cupom ${codigoCupom} (R$ ${valorCupom.toFixed(2)}) gerado para o cliente`, { variant: "success" });
      }
    }

    confirmarRecebimentoTroca(pedidoParaConfirmar, voltaEstoque);
    setPedidoParaConfirmar(null);
  }

  const pedidosFiltrados = pedidos
    .filter((p) => (filtroStatus === "todos" ? true : p.status === filtroStatus))
    .filter((p) => {
      const termo = busca.trim().toLowerCase();
      if (!termo) return true;
      return nomeCliente(p.clienteId).toLowerCase().includes(termo) || p.id.toLowerCase().includes(termo);
    });

  return (
    <Box sx={{ padding: 3 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Pedidos</Typography>

      <Stack direction={{ xs: "column", sm: "row" }} spacing={2} sx={{ marginBottom: 3 }}>
        <TextField
          label="Buscar por cliente ou nº do pedido"
          size="small"
          fullWidth
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
        />
        <FormControl size="small" sx={{ minWidth: 200 }}>
          <InputLabel>Status</InputLabel>
          <Select
            label="Status"
            value={filtroStatus}
            onChange={(e) => setFiltroStatus(e.target.value as StatusPedido | "todos")}
          >
            <MenuItem value="todos">Todos</MenuItem>
            {statusOptions.map((status) => (
              <MenuItem key={status} value={status}>{statusLabels[status]}</MenuItem>
            ))}
          </Select>
        </FormControl>
      </Stack>

      <TableContainer component={Paper} elevation={0} sx={{ border: "1px solid", borderColor: "divider" }}>
        <Table>
          <TableHead>
            <TableRow sx={{ backgroundColor: "grey.100" }}>
              <TableCell>Pedido</TableCell>
              <TableCell>Cliente</TableCell>
              <TableCell>Data</TableCell>
              <TableCell>Total</TableCell>
              <TableCell>Pagamento</TableCell>
              <TableCell>Status</TableCell>
              <TableCell align="right">Ações</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {pedidosFiltrados.map((pedido) => (
              <TableRow key={pedido.id}>
                <TableCell>#{pedido.id.slice(-4)}</TableCell>
                <TableCell>{nomeCliente(pedido.clienteId)}</TableCell>
                <TableCell>{pedido.dataCriacao}</TableCell>
                <TableCell>R$ {pedido.total.toFixed(2)}</TableCell>
                <TableCell>
                  {pedido.parcelas > 1 ? `${pedido.parcelas}x de R$ ${(pedido.total / pedido.parcelas).toFixed(2)}` : "À vista"}
                </TableCell>
                <TableCell>
                  <Chip label={statusLabels[pedido.status]} color="primary" size="small" />
                </TableCell>
                <TableCell align="right">
                  <Stack
                    direction="row"
                    spacing={0.5}
                    sx={{ justifyContent: "flex-end", flexWrap: "wrap", gap: 0.5 }}
                  >
                    {statusAnterior[pedido.status] && (
                      <Button
                        size="small"
                        variant="text"
                        disabled={atualizando === pedido.id}
                        onClick={() => handleReverter(pedido.id)}
                      >
                        ← {statusLabels[statusAnterior[pedido.status]!]}
                      </Button>
                    )}
                    {proximosStatusAdmin[pedido.status].map((proximo) =>
                      proximo === "ITEM_RECEBIDO" ? (
                        <Button
                          key={proximo}
                          size="small"
                          variant="outlined"
                          disabled={atualizando === pedido.id}
                          onClick={() => setPedidoParaConfirmar(pedido.id)}
                        >
                          {statusLabels[proximo]}
                        </Button>
                      ) : (
                        <Button
                          key={proximo}
                          size="small"
                          variant="outlined"
                          disabled={atualizando === pedido.id}
                          onClick={() => handleAlterarStatus(pedido.id, proximo)}
                        >
                          {statusLabels[proximo]}
                        </Button>
                      )
                    )}
                  </Stack>
                </TableCell>
              </TableRow>
            ))}

            {pedidosFiltrados.length === 0 && (
              <TableRow>
                <TableCell colSpan={7} align="center" sx={{ padding: 4, color: "text.secondary" }}>
                  Nenhum pedido encontrado.
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>

      <Dialog open={Boolean(pedidoParaConfirmar)} onClose={() => setPedidoParaConfirmar(null)}>
        <DialogTitle>Item recebido</DialogTitle>
        <DialogContent>
          <DialogContentText>
            O produto trocado deve voltar ao estoque? Avalie se ele está em condições de ser revendido.
            Um cupom de troca (80% do valor do item) será gerado automaticamente para o cliente.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => handleConfirmarComEstoque(false)}>Não voltar ao estoque</Button>
          <Button variant="contained" onClick={() => handleConfirmarComEstoque(true)}>Voltar ao estoque</Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}