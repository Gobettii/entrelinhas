import { useCarrinho } from "../contexts/CarrinhoContext";
import { useSessao } from "../contexts/SessaoContext";
import { useNavigate } from "react-router-dom";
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
import DeleteIcon from "@mui/icons-material/Delete";
import AddIcon from "@mui/icons-material/Add";
import RemoveIcon from "@mui/icons-material/Remove";

export default function Carrinho() {
  const { itens, removerDoCarrinho, atualizarQuantidade, obterTotalCarrinho, carrinhoVazio } = useCarrinho();
  const { usuarioAtual } = useSessao();
  const navigate = useNavigate();
  const { enqueueSnackbar } = useSnackbar();

  function alterarQuantidade(livroId: number, novaQuantidade: number) {
    const erro = atualizarQuantidade(livroId, novaQuantidade);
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
        <Typography color="text.secondary" data-testid="carrinho-vazio">
          Seu carrinho está vazio. Que tal dar uma olhada no catálogo?
        </Typography>
      </Box>
    );
  }

  return (
    <Box sx={{ padding: 3, maxWidth: 600 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Meu Carrinho</Typography>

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
        onClick={handleContinuar}
        data-testid="botao-ir-para-endereco"
      >
        Continuar para entrega
      </Button>
    </Box>
  );
}