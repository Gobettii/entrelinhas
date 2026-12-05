import { useEffect, useState } from "react";
import { useCarrinho } from "../contexts/CarrinhoContext";
import { useSessao } from "../contexts/SessaoContext";
import { useLocation, useNavigate } from "react-router-dom";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import List from "@mui/material/List";
import ListItem from "@mui/material/ListItem";
import ListItemAvatar from "@mui/material/ListItemAvatar";
import Avatar from "@mui/material/Avatar";
import ListItemText from "@mui/material/ListItemText";
import IconButton from "@mui/material/IconButton";
import Divider from "@mui/material/Divider";
import Button from "@mui/material/Button";
import Paper from "@mui/material/Paper";
import Alert from "@mui/material/Alert";
import DeleteIcon from "@mui/icons-material/Delete";
import AddIcon from "@mui/icons-material/Add";
import RemoveIcon from "@mui/icons-material/Remove";
import ReplayIcon from "@mui/icons-material/Replay";

function formatarTempo(segundos: number) {
  const s = Math.max(0, Math.floor(segundos));
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, "0")}`;
}

export default function Carrinho() {
  const {
    itens, expirados, expiraEm, avisoAntesMinutos, tempoBloqueioMinutos, avisos,
    removerDoCarrinho, atualizarQuantidade, readicionar, recarregarCarrinho, obterTotalCarrinho, carrinhoVazio,
  } = useCarrinho();
  const { usuarioAtual } = useSessao();
  const navigate = useNavigate();
  const location = useLocation();
  const { enqueueSnackbar } = useSnackbar();
  const [agora, setAgora] = useState(() => Date.now());

  // A expiração é avaliada no servidor ao ler o carrinho. Relê a cada navegação até a página (location.key):
  // numa troca rápida de telas o React Router pode interromper a transição sem desmontar este componente.
  useEffect(() => {
    recarregarCarrinho();
  }, [location.key]); // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => {
    const relogio = setInterval(() => setAgora(Date.now()), 1000);
    return () => clearInterval(relogio);
  }, []);

  const segundosRestantes = expiraEm ? (new Date(expiraEm).getTime() - agora) / 1000 : null;

  // Terminou o prazo com a página aberta: o servidor passa os itens para "removidos"
  useEffect(() => {
    if (segundosRestantes !== null && segundosRestantes <= 0 && itens.length > 0) {
      recarregarCarrinho();
    }
  }, [segundosRestantes !== null && segundosRestantes <= 0]); // eslint-disable-line react-hooks/exhaustive-deps

  async function alterarQuantidade(livroId: number, novaQuantidade: number) {
    const erro = await atualizarQuantidade(livroId, novaQuantidade);
    if (erro) {
      enqueueSnackbar(erro, { variant: "error" });
    }
  }

  async function handleReadicionar(livroId: number) {
    const erro = await readicionar(livroId);
    if (erro) {
      enqueueSnackbar(erro, { variant: "error" });
    }
  }

  function handleContinuar() {
    if (!usuarioAtual) {
      enqueueSnackbar("Entre na sua conta para continuar a compra.", { variant: "warning" });
      navigate("/entrar");
      return;
    }
    navigate("/checkout/endereco");
  }

  if (carrinhoVazio()) {
    return (
      <Box sx={{ padding: 3 }}>
        <Typography variant="h4" sx={{ marginBottom: 1 }}>Meu Carrinho</Typography>
        {avisos.length > 0 && (
          <Alert severity="warning" sx={{ marginBottom: 2, maxWidth: 600 }} data-testid="aviso-revalidacao">
            {avisos.map((a) => <div key={a}>{a}</div>)}
          </Alert>
        )}
        <Typography color="text.secondary" data-testid="carrinho-vazio">
          Seu carrinho está vazio. Que tal dar uma olhada no catálogo?
        </Typography>
      </Box>
    );
  }

  const avisoProximo =
    segundosRestantes !== null && segundosRestantes > 0 && segundosRestantes <= avisoAntesMinutos * 60;

  return (
    <Box sx={{ padding: 3, maxWidth: 600 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Meu Carrinho</Typography>

      {/* RN0032: o estoque mudou desde que o item foi incluído */}
      {avisos.length > 0 && (
        <Alert severity="warning" sx={{ marginBottom: 2 }} data-testid="aviso-revalidacao">
          {avisos.map((a) => <div key={a}>{a}</div>)}
        </Alert>
      )}

      {/* RN0044: o cliente é avisado antes de o bloqueio expirar */}
      {avisoProximo && (
        <Alert severity="warning" sx={{ marginBottom: 2 }} data-testid="aviso-expiracao-proxima">
          A reserva dos seus itens expira em {formatarTempo(segundosRestantes!)}. Finalize a compra para não perdê-los.
        </Alert>
      )}

      {itens.length > 0 && (
        <Paper elevation={0} sx={{ border: "1px solid", borderColor: "divider" }}>
          <List sx={{ padding: 0 }}>
            {itens.map((item) => (
              <Box key={item.livro.id}>
                <ListItem
                  sx={{ paddingY: 2 }}
                  data-testid={`item-carrinho-${item.livro.id}`}
                  secondaryAction={
                    <IconButton
                      edge="end"
                      onClick={() => removerDoCarrinho(item.livro.id)}
                      sx={{ color: "grey.400", "&:hover": { color: "error.main" } }}
                      data-testid={`botao-remover-${item.livro.id}`}
                    >
                      <DeleteIcon />
                    </IconButton>
                  }
                >
                  <ListItemAvatar>
                    <Avatar variant="rounded" src={item.livro.capa} sx={{ width: 56, height: 72, marginRight: 2 }} />
                  </ListItemAvatar>
                  <ListItemText
                    primary={item.livro.titulo}
                    secondary={`R$ ${item.livro.preco.toFixed(2)} cada`}
                    slotProps={{ primary: { sx: { fontWeight: 500 } } }}
                  />
                  <Box sx={{ display: "flex", alignItems: "center", gap: 0.5, marginRight: 5 }}>
                    <IconButton
                      size="small"
                      disabled={item.quantidade <= 1}
                      onClick={() => alterarQuantidade(item.livro.id, item.quantidade - 1)}
                      data-testid={`botao-diminuir-${item.livro.id}`}
                    >
                      <RemoveIcon fontSize="small" />
                    </IconButton>
                    <Typography
                      sx={{ minWidth: 28, textAlign: "center", fontWeight: 600 }}
                      data-testid={`quantidade-item-${item.livro.id}`}
                    >
                      {item.quantidade}
                    </Typography>
                    <IconButton
                      size="small"
                      onClick={() => alterarQuantidade(item.livro.id, item.quantidade + 1)}
                      data-testid={`botao-aumentar-${item.livro.id}`}
                    >
                      <AddIcon fontSize="small" />
                    </IconButton>
                  </Box>
                </ListItem>
                <Divider />
              </Box>
            ))}
          </List>
        </Paper>
      )}

      {/* RNF0042: itens retirados pelo prazo continuam visíveis; a compra fica desabilitada até readicioná-los */}
      {expirados.length > 0 && (
        <Box sx={{ marginTop: 2 }}>
          <Alert severity="info" sx={{ marginBottom: 1.5 }} data-testid="aviso-itens-expirados">
            {expirados.length === 1 ? "Um item foi retirado" : `${expirados.length} itens foram retirados`} do carrinho porque o prazo
            de reserva de {tempoBloqueioMinutos} minutos terminou. Adicione novamente para continuar a compra.
          </Alert>
          <Paper elevation={0} sx={{ border: "1px dashed", borderColor: "divider" }}>
            <List sx={{ padding: 0 }}>
              {expirados.map((item) => (
                <Box key={item.livro.id}>
                  <ListItem
                    sx={{ paddingY: 1.5, opacity: 0.75 }}
                    data-testid={`item-expirado-${item.livro.id}`}
                    secondaryAction={
                      <IconButton
                        edge="end"
                        onClick={() => removerDoCarrinho(item.livro.id)}
                        sx={{ color: "grey.400", "&:hover": { color: "error.main" } }}
                        data-testid={`botao-remover-expirado-${item.livro.id}`}
                      >
                        <DeleteIcon />
                      </IconButton>
                    }
                  >
                    <ListItemText
                      primary={item.livro.titulo}
                      secondary={`${item.quantidade} × R$ ${item.livro.preco.toFixed(2)} — reserva expirada`}
                    />
                    <Button
                      size="small"
                      startIcon={<ReplayIcon />}
                      sx={{ marginRight: 5 }}
                      onClick={() => handleReadicionar(item.livro.id)}
                      data-testid={`botao-readicionar-${item.livro.id}`}
                    >
                      Adicionar novamente
                    </Button>
                  </ListItem>
                  <Divider />
                </Box>
              ))}
            </List>
          </Paper>
        </Box>
      )}

      <Paper elevation={0} sx={{ marginTop: 2, padding: 2, backgroundColor: "primary.main", color: "white", display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <Typography variant="subtitle1">Subtotal (sem frete)</Typography>
        <Typography
          variant="h5"
          sx={{ color: "secondary.main", fontFamily: '"Lora", serif', fontWeight: 700 }}
          data-testid="total-carrinho"
        >
          R$ {obterTotalCarrinho().toFixed(2)}
        </Typography>
      </Paper>

      <Button
        variant="contained"
        color="primary"
        fullWidth
        size="large"
        sx={{ marginTop: 2 }}
        disabled={expirados.length > 0 || itens.length === 0}
        onClick={handleContinuar}
        data-testid="botao-ir-para-endereco"
      >
        Continuar para entrega
      </Button>

      {/* RN0044: prazo da reserva, abaixo do botão para as mensagens do canto da tela não o cobrirem */}
      {itens.length > 0 && segundosRestantes !== null && segundosRestantes > 0 && (
        <Typography variant="body2" color="text.secondary" sx={{ marginTop: 1.5 }} data-testid="tempo-bloqueio">
          Itens reservados para você por mais {formatarTempo(segundosRestantes)} (prazo de {tempoBloqueioMinutos} minutos a partir do último item incluído).
        </Typography>
      )}
    </Box>
  );
}
