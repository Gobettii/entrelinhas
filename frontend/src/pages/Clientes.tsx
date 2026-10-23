import { useState } from "react";
import { useClientes } from "../contexts/ClientesContext";
import { Link } from "react-router-dom";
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
import IconButton from "@mui/material/IconButton";
import Tooltip from "@mui/material/Tooltip";
import EditIcon from "@mui/icons-material/Edit";
import ReceiptLongIcon from "@mui/icons-material/ReceiptLong";
import BlockIcon from "@mui/icons-material/Block";
import CheckCircleIcon from "@mui/icons-material/CheckCircle";

type FiltroStatus = "todos" | "ativos" | "inativos";

export default function Clientes() {
  const { clientes, inativarCliente, ativarCliente } = useClientes();
  const [busca, setBusca] = useState("");
  const [filtroStatus, setFiltroStatus] = useState<FiltroStatus>("todos");

  const clientesParaExibir = clientes
    .filter((c) => !c.admin)
    .filter((c) => {
      if (filtroStatus === "ativos") return c.ativo;
      if (filtroStatus === "inativos") return !c.ativo;
      return true;
    })
    .filter((c) => {
      const termo = busca.trim().toLowerCase();
      if (!termo) return true;
      return (
        c.nome.toLowerCase().includes(termo) ||
        c.email.toLowerCase().includes(termo) ||
        c.cpf.includes(termo)
      );
    });

  return (
    <Box sx={{ padding: 3 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Clientes</Typography>

      <Stack direction={{ xs: "column", sm: "row" }} spacing={2} sx={{ marginBottom: 3 }}>
        <TextField
          label="Buscar por nome, e-mail ou CPF"
          size="small"
          fullWidth
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          slotProps={{ htmlInput: { "data-testid": "input-busca-cliente" } }}
        />
        <FormControl size="small" sx={{ minWidth: 160 }}>
          <InputLabel>Status</InputLabel>
          <Select
            label="Status"
            value={filtroStatus}
            onChange={(e) => setFiltroStatus(e.target.value as FiltroStatus)}
            data-testid="select-filtro-status"
          >
            <MenuItem value="todos">Todos</MenuItem>
            <MenuItem value="ativos">Ativos</MenuItem>
            <MenuItem value="inativos">Inativos</MenuItem>
          </Select>
        </FormControl>
      </Stack>

      <TableContainer component={Paper} elevation={0} sx={{ border: "1px solid", borderColor: "divider" }}>
        <Table>
          <TableHead>
            <TableRow sx={{ backgroundColor: "grey.100" }}>
              <TableCell>Nome</TableCell>
              <TableCell>E-mail</TableCell>
              <TableCell>Telefone</TableCell>
              <TableCell>CPF</TableCell>
              <TableCell>Status</TableCell>
              <TableCell align="right">Ações</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {clientesParaExibir.map((cliente) => (
              <TableRow key={cliente.id} sx={{ opacity: cliente.ativo ? 1 : 0.6 }} data-testid={`linha-cliente-${cliente.id}`}>
                <TableCell>{cliente.nome}</TableCell>
                <TableCell>{cliente.email}</TableCell>
                <TableCell>{cliente.telefone}</TableCell>
                <TableCell>{cliente.cpf}</TableCell>
                <TableCell>
                  <Chip
                    label={cliente.ativo ? "Ativo" : "Inativo"}
                    size="small"
                    data-testid={`chip-status-${cliente.id}`}
                    sx={{
                      backgroundColor: cliente.ativo ? "success.light" : "grey.300",
                      color: cliente.ativo ? "success.dark" : "text.secondary",
                      fontWeight: 600,
                    }}
                  />
                </TableCell>
                <TableCell align="right">
                  <Tooltip title="Editar">
                    <IconButton size="small" component={Link} to={`/clientes/editar/${cliente.id}`} data-testid={`botao-editar-${cliente.id}`}>
                      <EditIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                  <Tooltip title="Ver pedidos">
                    <IconButton size="small" component={Link} to={`/clientes/${cliente.id}/pedidos`}>
                      <ReceiptLongIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                  {cliente.ativo ? (
                    <Tooltip title="Inativar">
                      <IconButton size="small" color="error" onClick={() => inativarCliente(cliente.id)} data-testid={`botao-inativar-${cliente.id}`}>
                        <BlockIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                  ) : (
                    <Tooltip title="Ativar">
                      <IconButton size="small" color="success" onClick={() => ativarCliente(cliente.id)} data-testid={`botao-ativar-${cliente.id}`}>
                        <CheckCircleIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                  )}
                </TableCell>
              </TableRow>
            ))}

            {clientesParaExibir.length === 0 && (
              <TableRow>
                <TableCell colSpan={6} align="center" sx={{ padding: 4, color: "text.secondary" }}>
                  Nenhum cliente encontrado.
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  );
}