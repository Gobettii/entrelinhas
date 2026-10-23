import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useSnackbar } from "notistack";
import { corDoStatus, formatarData, statusPedido, type Pedido, type StatusPedido } from "../types/Pedido";
import { confirmarEntregaPedido, despacharPedido, listarPedidos } from "../services/pedidos";
import { mensagemDeErro } from "../services/api";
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

// Consulta de pedidos pelo administrador, com despacho (RF0039) e confirmação de entrega (RF0040)
export default function PainelAdmin() {
  const { enqueueSnackbar } = useSnackbar();
  const [pedidos, setPedidos] = useState<Pedido[]>([]);
  const [carregando, setCarregando] = useState(true);
  const [busca, setBusca] = useState("");
  const [filtroStatus, setFiltroStatus] = useState<StatusPedido | "todos">("todos");
  const [atualizando, setAtualizando] = useState<number | null>(null);

  async function carregar() {
    try {
      setPedidos(await listarPedidos());
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err, "Não foi possível carregar os pedidos."), { variant: "error" });
    } finally {
      setCarregando(false);
    }
  }

  useEffect(() => {
    carregar();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function executar(pedido: Pedido, acao: (id: number) => Promise<Pedido>, mensagem: string) {
    setAtualizando(pedido.id);
    try {
      const atualizado = await acao(pedido.id);
      setPedidos((lista) => lista.map((p) => (p.id === atualizado.id ? atualizado : p)));
      enqueueSnackbar(`Pedido #${pedido.id}: ${mensagem}`, { variant: "success" });
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err), { variant: "error" });
    } finally {
      setAtualizando(null);
    }
  }

  const pedidosFiltrados = pedidos
    .filter((p) => (filtroStatus === "todos" ? true : p.status === filtroStatus))
    .filter((p) => {
      const termo = busca.trim().toLowerCase();
      if (!termo) return true;
      return p.clienteNome.toLowerCase().includes(termo) || String(p.id).includes(termo.replace("#", ""));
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
          slotProps={{ htmlInput: { "data-testid": "input-busca-pedidos" } }}
        />
        <FormControl size="small" sx={{ minWidth: 220 }}>
          <InputLabel>Status</InputLabel>
          <Select
            label="Status"
            value={filtroStatus}
            onChange={(e) => setFiltroStatus(e.target.value as StatusPedido | "todos")}
            data-testid="filtro-status-pedidos"
          >
            <MenuItem value="todos">Todos</MenuItem>
            {statusPedido.map((status) => (
              <MenuItem key={status} value={status}>{status}</MenuItem>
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
              <TableCell>Itens</TableCell>
              <TableCell>Total</TableCell>
              <TableCell>Status</TableCell>
              <TableCell align="right">Ações</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {pedidosFiltrados.map((pedido) => (
              <TableRow key={pedido.id} data-testid={`linha-pedido-${pedido.id}`}>
                <TableCell>#{pedido.id}</TableCell>
                <TableCell>
                  <Link to={`/clientes/${pedido.clienteId}/pedidos`}>{pedido.clienteNome}</Link>
                </TableCell>
                <TableCell>{formatarData(pedido.dataCriacao)}</TableCell>
                <TableCell>
                  {pedido.itens.map((i) => (
                    <Typography key={i.livroId} variant="body2">{i.quantidade}× {i.titulo}</Typography>
                  ))}
                </TableCell>
                <TableCell>R$ {pedido.total.toFixed(2)}</TableCell>
                <TableCell>
                  <Chip
                    label={pedido.status}
                    color={corDoStatus(pedido.status)}
                    size="small"
                    data-testid={`status-pedido-${pedido.id}`}
                  />
                </TableCell>
                <TableCell align="right">
                  {pedido.status === "APROVADA" && (
                    <Button
                      size="small"
                      variant="outlined"
                      disabled={atualizando === pedido.id}
                      onClick={() => executar(pedido, despacharPedido, "despachado para entrega")}
                      data-testid={`botao-despachar-${pedido.id}`}
                    >
                      Despachar
                    </Button>
                  )}
                  {pedido.status === "EM TRANSPORTE" && (
                    <Button
                      size="small"
                      variant="outlined"
                      disabled={atualizando === pedido.id}
                      onClick={() => executar(pedido, confirmarEntregaPedido, "entrega confirmada")}
                      data-testid={`botao-confirmar-entrega-${pedido.id}`}
                    >
                      Confirmar entrega
                    </Button>
                  )}
                </TableCell>
              </TableRow>
            ))}

            {!carregando && pedidosFiltrados.length === 0 && (
              <TableRow>
                <TableCell colSpan={7} align="center" sx={{ padding: 4, color: "text.secondary" }}>
                  Nenhum pedido encontrado.
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  );
}
