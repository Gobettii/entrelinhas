import { useEffect, useState } from "react";
import { useSessao } from "../contexts/SessaoContext";
import { useClientes } from "../contexts/ClientesContext";
import { listarPedidos } from "../services/pedidos";
import { listarTrocas } from "../services/trocas";
import type { Pedido } from "../types/Pedido";
import type { Troca } from "../types/Troca";
import { useNavigate, Link } from "react-router-dom";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import TextField from "@mui/material/TextField";
import Paper from "@mui/material/Paper";
import Chip from "@mui/material/Chip";
import Tabs from "@mui/material/Tabs";
import Tab from "@mui/material/Tab";
import Dialog from "@mui/material/Dialog";
import DialogTitle from "@mui/material/DialogTitle";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogActions from "@mui/material/DialogActions";
import EditIcon from "@mui/icons-material/Edit";
import AddIcon from "@mui/icons-material/Add";
import DeleteForeverIcon from "@mui/icons-material/DeleteForever";
import MeuPedidoCard from "../components/MeusPedidosCard";
import PreferenciasLeitura from "../components/PreferenciasLeitura";

const enderecoVazio = {
  tag: "", logradouro: "", numero: "", bairro: "", cidade: "", estado: "", cep: "",
  tipoEndereco: "Entrega" as const, tipoLogradouro: "Rua" as const, tipoResidencia: "Casa" as const,
  complemento: "", observacao: "",
};

export default function Perfil() {
  const { usuarioAtual, entrar, sair } = useSessao();
  const { atualizarCliente, inativarCliente, adicionarEndereco } = useClientes();
  const navigate = useNavigate();
  const { enqueueSnackbar } = useSnackbar();

  const [aba, setAba] = useState(0);
  const [novoEndereco, setNovoEndereco] = useState(enderecoVazio);
  const [mostrarFormulario, setMostrarFormulario] = useState(false);
  const [dialogAberto, setDialogAberto] = useState(false);
  const [meusPedidos, setMeusPedidos] = useState<Pedido[]>([]);
  const [minhasTrocas, setMinhasTrocas] = useState<Troca[]>([]);

  // Consulta dos pedidos do cliente, seus status e as trocas solicitadas
  function carregarPedidos() {
    if (!usuarioAtual) return;
    listarPedidos({ clienteId: usuarioAtual.id }).then(setMeusPedidos).catch(() => setMeusPedidos([]));
    listarTrocas({ clienteId: usuarioAtual.id }).then(setMinhasTrocas).catch(() => setMinhasTrocas([]));
  }

  useEffect(carregarPedidos, [usuarioAtual?.id]); // eslint-disable-line react-hooks/exhaustive-deps

  if (!usuarioAtual) {
    navigate("/entrar");
    return null;
  }

  function handleChange(e: React.ChangeEvent<HTMLInputElement>) {
    setNovoEndereco({ ...novoEndereco, [e.target.name]: e.target.value });
  }

  async function handleAdicionarEndereco() {
  if (!usuarioAtual) return;
  if (!novoEndereco.tag || !novoEndereco.logradouro || !novoEndereco.cep) {
    enqueueSnackbar("Preencha ao menos a tag, logradouro e CEP", { variant: "warning" });
    return;
  }

  try {
    const enderecoCriado = await adicionarEndereco(usuarioAtual.id, novoEndereco);
    const usuarioAtualizado = { ...usuarioAtual, enderecos: [...usuarioAtual.enderecos, enderecoCriado] };
    entrar(usuarioAtualizado);

    setNovoEndereco(enderecoVazio);
    setMostrarFormulario(false);
    enqueueSnackbar("Endereço adicionado!", { variant: "success" });
  } catch (error) {
    const mensagem = error instanceof Error ? error.message : "Erro ao adicionar endereço.";
    enqueueSnackbar(mensagem, { variant: "error" });
  }
}

  function handleInativarConta() {
    if (!usuarioAtual) return;
    inativarCliente(usuarioAtual.id);
    sair();
    navigate("/entrar");
    enqueueSnackbar("Sua conta foi inativada.", { variant: "info" });
  }

  return (
    <Box sx={{ padding: 3, maxWidth: 900 }}>
      <Typography variant="h4" sx={{ marginBottom: 2 }}>Meu Perfil</Typography>

      <Tabs
        value={aba}
        onChange={(_, novaAba) => setAba(novaAba)}
        sx={{ marginBottom: 3, borderBottom: "1px solid", borderColor: "divider" }}
      >
        <Tab label="Minhas informações" />
        <Tab label={`Meus Pedidos ${meusPedidos.length > 0 ? `(${meusPedidos.length})` : ""}`} data-testid="aba-meus-pedidos" />
      </Tabs>

      {aba === 0 && (
        <>
          <Grid container spacing={3}>
            <Grid size={{ xs: 12, md: 6 }}>
              <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", height: "100%" }}>
                <Typography variant="h6" sx={{ marginBottom: 2 }}>Dados pessoais</Typography>
                <Typography sx={{ marginBottom: 0.5 }}><strong>Nome:</strong> {usuarioAtual.nome}</Typography>
                <Typography sx={{ marginBottom: 0.5 }}><strong>E-mail:</strong> {usuarioAtual.email}</Typography>
                <Typography sx={{ marginBottom: 0.5 }}><strong>Telefone:</strong> {usuarioAtual.telefone}</Typography>
                <Typography sx={{ marginBottom: 2 }}><strong>CPF:</strong> {usuarioAtual.cpf}</Typography>
                <Button
                  component={Link}
                  to={`/clientes/editar/${usuarioAtual.id}`}
                  variant="contained"
                  size="small"
                  startIcon={<EditIcon />}
                >
                  Editar informações
                </Button>
              </Paper>
            </Grid>

            <Grid size={{ xs: 12, md: 6 }}>
              <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", height: "100%" }}>
                <Typography variant="h6" sx={{ marginBottom: 2 }}>Endereços</Typography>

                {usuarioAtual.enderecos.map((endereco) => (
                  <Box key={endereco.id} sx={{ marginBottom: 1.5, paddingBottom: 1.5, borderBottom: "1px solid", borderColor: "divider" }}>
                    <Chip
                      label={endereco.tag}
                      size="small"
                      sx={{ backgroundColor: "secondary.main", color: "primary.main", fontWeight: 600, marginBottom: 0.5 }}
                    />
                    <Typography variant="body2">
                      {endereco.logradouro}, {endereco.numero} — {endereco.bairro}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      {endereco.cidade} - {endereco.estado}, {endereco.cep}
                    </Typography>
                  </Box>
                ))}

                {mostrarFormulario ? (
                  <Box sx={{ display: "flex", flexDirection: "column", gap: 1.5, marginTop: 2 }}>
                    <TextField label="Tag (ex: Casa, Trabalho)" name="tag" size="small" value={novoEndereco.tag} onChange={handleChange} />
                    <TextField label="Logradouro" name="logradouro" size="small" value={novoEndereco.logradouro} onChange={handleChange} />
                    <TextField label="Número" name="numero" size="small" value={novoEndereco.numero} onChange={handleChange} />
                    <TextField label="Bairro" name="bairro" size="small" value={novoEndereco.bairro} onChange={handleChange} />
                    <TextField label="Cidade" name="cidade" size="small" value={novoEndereco.cidade} onChange={handleChange} />
                    <TextField label="Estado" name="estado" size="small" value={novoEndereco.estado} onChange={handleChange} />
                    <TextField label="CEP" name="cep" size="small" value={novoEndereco.cep} onChange={handleChange} />
                    <Box sx={{ display: "flex", gap: 1 }}>
                      <Button variant="contained" size="small" onClick={handleAdicionarEndereco}>Salvar endereço</Button>
                      <Button size="small" onClick={() => setMostrarFormulario(false)}>Cancelar</Button>
                    </Box>
                  </Box>
                ) : (
                  <Button
                    variant="outlined"
                    size="small"
                    startIcon={<AddIcon />}
                    sx={{ marginTop: 1 }}
                    onClick={() => setMostrarFormulario(true)}
                  >
                    Adicionar novo endereço
                  </Button>
                )}
              </Paper>
            </Grid>
          </Grid>

          {!usuarioAtual.admin && <PreferenciasLeitura clienteId={Number(usuarioAtual.id)} />}

          <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "error.main", marginTop: 3 }}>
            <Typography variant="h6" sx={{ marginBottom: 1, color: "error.main" }}>Zona de risco</Typography>
            <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 2 }}>
              Ao inativar sua conta, você não conseguirá mais fazer login nem realizar novas compras.
            </Typography>
            <Button
              variant="outlined"
              color="error"
              size="small"
              startIcon={<DeleteForeverIcon />}
              onClick={() => setDialogAberto(true)}
            >
              Inativar minha conta
            </Button>
          </Paper>
        </>
      )}

      {aba === 1 && (
        <Box sx={{ maxWidth: 600 }}>
          {meusPedidos.length === 0 ? (
            <Typography color="text.secondary">Você ainda não fez nenhum pedido.</Typography>
          ) : (
            meusPedidos.map((pedido) => (
              <MeuPedidoCard
                key={pedido.id}
                pedido={pedido}
                trocas={minhasTrocas.filter((t) => t.pedidoId === pedido.id)}
                podeSolicitarTroca
                onTrocaSolicitada={carregarPedidos}
              />
            ))
          )}
        </Box>
      )}

      <Dialog open={dialogAberto} onClose={() => setDialogAberto(false)}>
        <DialogTitle>Inativar sua conta?</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Essa ação vai inativar seu cadastro e encerrar sua sessão. Você pode pedir para um administrador reativar sua conta depois, se mudar de ideia.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDialogAberto(false)}>Cancelar</Button>
          <Button color="error" variant="contained" onClick={handleInativarConta}>
            Sim, inativar
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}