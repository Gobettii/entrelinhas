import { useEffect, useState } from "react";
import { useSnackbar } from "notistack";
import { corDoStatusTroca, statusTroca, type StatusTroca, type Troca } from "../types/Troca";
import { formatarData } from "../types/Pedido";
import { autorizarTroca, confirmarRecebimentoTroca, listarTrocas } from "../services/trocas";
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
import Dialog from "@mui/material/Dialog";
import DialogTitle from "@mui/material/DialogTitle";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogActions from "@mui/material/DialogActions";

// Visualização (RF0043), autorização (RF0042) e recebimento (RF0044) das trocas pelo administrador
export default function AdminTrocas() {
  const { enqueueSnackbar } = useSnackbar();
  const [trocas, setTrocas] = useState<Troca[]>([]);
  const [carregando, setCarregando] = useState(true);
  const [busca, setBusca] = useState("");
  const [filtroStatus, setFiltroStatus] = useState<StatusTroca | "todos">("todos");
  const [atualizando, setAtualizando] = useState<number | null>(null);
  const [trocaRecebida, setTrocaRecebida] = useState<Troca | null>(null);

  useEffect(() => {
    listarTrocas()
      .then(setTrocas)
      .catch((err) => enqueueSnackbar(mensagemDeErro(err, "Não foi possível carregar as trocas."), { variant: "error" }))
      .finally(() => setCarregando(false));
  }, [enqueueSnackbar]);

  function substituir(atualizada: Troca) {
    setTrocas((lista) => lista.map((t) => (t.id === atualizada.id ? atualizada : t)));
  }

  async function handleAutorizar(troca: Troca) {
    setAtualizando(troca.id);
    try {
      substituir(await autorizarTroca(troca.id));
      enqueueSnackbar(`Troca #${troca.id} autorizada. O cliente foi notificado.`, { variant: "success" });
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err), { variant: "error" });
    } finally {
      setAtualizando(null);
    }
  }

  // RF0044: o administrador informa se os itens voltam ao estoque
  async function handleConfirmarRecebimento(retornaEstoque: boolean) {
    if (!trocaRecebida) return;
    const troca = trocaRecebida;
    setTrocaRecebida(null);
    setAtualizando(troca.id);
    try {
      const atualizada = await confirmarRecebimentoTroca(troca.id, retornaEstoque);
      substituir(atualizada);
      enqueueSnackbar(
        `Troca #${troca.id} recebida. Cupom ${atualizada.cupomGerado?.codigo} de R$ ${atualizada.cupomGerado?.valor.toFixed(2)} gerado.`,
        { variant: "success" }
      );
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err), { variant: "error" });
    } finally {
      setAtualizando(null);
    }
  }

  const trocasFiltradas = trocas
    .filter((t) => (filtroStatus === "todos" ? true : t.status === filtroStatus))
    .filter((t) => {
      const termo = busca.trim().toLowerCase().replace("#", "");
      if (!termo) return true;
      return t.clienteNome.toLowerCase().includes(termo) || String(t.pedidoId).includes(termo) || String(t.id).includes(termo);
    });

  return (
    <Box sx={{ padding: 3 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Trocas</Typography>

      <Stack direction={{ xs: "column", sm: "row" }} spacing={2} sx={{ marginBottom: 3 }}>
        <TextField
          label="Buscar por cliente, nº da troca ou do pedido"
          size="small"
          fullWidth
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          slotProps={{ htmlInput: { "data-testid": "input-busca-trocas" } }}
        />
        <FormControl size="small" sx={{ minWidth: 220 }}>
          <InputLabel>Status</InputLabel>
          <Select
            label="Status"
            value={filtroStatus}
            onChange={(e) => setFiltroStatus(e.target.value as StatusTroca | "todos")}
            data-testid="filtro-status-trocas"
          >
            <MenuItem value="todos">Todos</MenuItem>
            {statusTroca.map((status) => (
              <MenuItem key={status} value={status}>{status}</MenuItem>
            ))}
          </Select>
        </FormControl>
      </Stack>

      <TableContainer component={Paper} elevation={0} sx={{ border: "1px solid", borderColor: "divider" }}>
        <Table>
          <TableHead>
            <TableRow sx={{ backgroundColor: "grey.100" }}>
              <TableCell>Troca</TableCell>
              <TableCell>Pedido</TableCell>
              <TableCell>Cliente</TableCell>
              <TableCell>Data</TableCell>
              <TableCell>Itens</TableCell>
              <TableCell>Valor</TableCell>
              <TableCell>Status</TableCell>
              <TableCell align="right">Ações</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {trocasFiltradas.map((troca) => (
              <TableRow key={troca.id} data-testid={`linha-troca-${troca.id}`}>
                <TableCell>#{troca.id}</TableCell>
                <TableCell>
                  #{troca.pedidoId}
                  {troca.tipo === "Compra" && (
                    <Typography variant="caption" component="div" color="text.secondary">compra inteira</Typography>
                  )}
                </TableCell>
                <TableCell>{troca.clienteNome}</TableCell>
                <TableCell>{formatarData(troca.dataSolicitacao)}</TableCell>
                <TableCell>
                  {troca.itens.map((i) => (
                    <Typography key={i.livroId} variant="body2">{i.quantidade}× {i.titulo}</Typography>
                  ))}
                  {troca.motivo && (
                    <Typography variant="caption" color="text.secondary">Motivo: {troca.motivo}</Typography>
                  )}
                </TableCell>
                <TableCell>R$ {troca.valor.toFixed(2)}</TableCell>
                <TableCell>
                  <Chip
                    label={troca.status}
                    color={corDoStatusTroca(troca.status)}
                    size="small"
                    data-testid={`status-troca-${troca.id}`}
                  />
                  {troca.retornaEstoque !== null && (
                    <Typography variant="caption" component="div" color="text.secondary">
                      {troca.retornaEstoque ? "Itens voltaram ao estoque" : "Itens não voltaram ao estoque"}
                    </Typography>
                  )}
                  {troca.cupomGerado && (
                    <Typography variant="caption" component="div" color="info.main" data-testid={`cupom-troca-${troca.id}`}>
                      Cupom {troca.cupomGerado.codigo}
                    </Typography>
                  )}
                </TableCell>
                <TableCell align="right">
                  {troca.status === "EM TROCA" && (
                    <Button
                      size="small"
                      variant="outlined"
                      disabled={atualizando === troca.id}
                      onClick={() => handleAutorizar(troca)}
                      data-testid={`botao-autorizar-troca-${troca.id}`}
                    >
                      Autorizar
                    </Button>
                  )}
                  {troca.status === "TROCA AUTORIZADA" && (
                    <Button
                      size="small"
                      variant="outlined"
                      disabled={atualizando === troca.id}
                      onClick={() => setTrocaRecebida(troca)}
                      data-testid={`botao-confirmar-recebimento-${troca.id}`}
                    >
                      Confirmar recebimento
                    </Button>
                  )}
                </TableCell>
              </TableRow>
            ))}

            {!carregando && trocasFiltradas.length === 0 && (
              <TableRow>
                <TableCell colSpan={8} align="center" sx={{ padding: 4, color: "text.secondary" }}>
                  Nenhuma troca encontrada.
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>

      <Dialog open={Boolean(trocaRecebida)} onClose={() => setTrocaRecebida(null)}>
        <DialogTitle>Itens recebidos</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Os itens trocados devem voltar ao estoque? Avalie se estão em condições de ser revendidos.
            Um cupom de troca de R$ {trocaRecebida?.valor.toFixed(2)} será gerado para o cliente.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => handleConfirmarRecebimento(false)} data-testid="botao-retorna-estoque-nao">
            Não voltar ao estoque
          </Button>
          <Button variant="contained" onClick={() => handleConfirmarRecebimento(true)} data-testid="botao-retorna-estoque-sim">
            Voltar ao estoque
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
