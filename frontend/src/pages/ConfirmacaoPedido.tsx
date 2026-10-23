import { useCheckout } from "../contexts/CheckoutContext";
import { Link } from "react-router-dom";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Paper from "@mui/material/Paper";
import Chip from "@mui/material/Chip";
import Button from "@mui/material/Button";
import Divider from "@mui/material/Divider";

export default function ConfirmacaoPedido() {
  const { ultimoPedido } = useCheckout();

  if (!ultimoPedido) {
    return (
      <Box sx={{ padding: 3 }}>
        <Typography variant="h5" sx={{ marginBottom: 2 }}>Nenhum pedido recente.</Typography>
        <Button component={Link} to="/" variant="contained">Voltar ao catálogo</Button>
      </Box>
    );
  }

  // RN0038: o pedido volta da operadora APROVADO ou REPROVADO
  const reprovado = ultimoPedido.status === "REPROVADA";
  const motivo = ultimoPedido.historico.at(-1)?.observacao;

  return (
    <Box sx={{ padding: 3, maxWidth: 640 }} data-testid="confirmacao-pedido">
      <Typography variant="h4" sx={{ marginBottom: 1 }}>
        {reprovado ? "Pagamento reprovado" : "Pedido realizado!"}
      </Typography>
      <Box sx={{ display: "flex", alignItems: "center", gap: 1.5, marginBottom: reprovado ? 1 : 3 }}>
        <Typography variant="subtitle1" data-testid="pedido-numero">Pedido #{ultimoPedido.id}</Typography>
        <Chip
          label={ultimoPedido.status}
          color={reprovado ? "error" : ultimoPedido.status === "APROVADA" ? "success" : "primary"}
          size="small"
          data-testid="pedido-status"
        />
      </Box>
      {reprovado && (
        <Typography variant="body2" color="error" sx={{ marginBottom: 3 }} data-testid="pedido-motivo-reprovacao">
          {motivo} Os itens continuam no seu carrinho.
        </Typography>
      )}

      <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2 }}>
        <Typography variant="subtitle1" sx={{ marginBottom: 1 }}>Itens</Typography>
        {ultimoPedido.itens.map((item, i) => (
          <Box key={item.livroId} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }} data-testid={`pedido-item-${i}`}>
            <Typography variant="body2">{item.titulo} × {item.quantidade}</Typography>
            <Typography variant="body2">R$ {(item.precoUnitario * item.quantidade).toFixed(2)}</Typography>
          </Box>
        ))}
        <Divider sx={{ marginY: 1.5 }} />
        <Box sx={{ display: "flex", justifyContent: "space-between" }}>
          <Typography variant="body2" color="text.secondary">Subtotal</Typography>
          <Typography variant="body2" data-testid="pedido-subtotal">R$ {ultimoPedido.subtotal.toFixed(2)}</Typography>
        </Box>
        <Box sx={{ display: "flex", justifyContent: "space-between" }}>
          <Typography variant="body2" color="text.secondary">Frete</Typography>
          <Typography variant="body2" data-testid="pedido-frete">R$ {ultimoPedido.frete.toFixed(2)}</Typography>
        </Box>
        <Box sx={{ display: "flex", justifyContent: "space-between", marginTop: 0.5 }}>
          <Typography variant="subtitle1">Total</Typography>
          <Typography variant="subtitle1" data-testid="pedido-total">R$ {ultimoPedido.total.toFixed(2)}</Typography>
        </Box>
      </Paper>

      <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2 }}>
        <Typography variant="subtitle1" sx={{ marginBottom: 1 }}>Pagamento</Typography>
        {ultimoPedido.pagamentos.map((p, i) => (
          <Box key={i} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }} data-testid={`pedido-pagamento-${i}`}>
            <Typography variant="body2">{p.descricao}</Typography>
            <Typography variant="body2">R$ {p.valor.toFixed(2)}</Typography>
          </Box>
        ))}
        {ultimoPedido.cupomTrocaGerado && (
          <Typography variant="body2" sx={{ marginTop: 1.5, color: "info.main", fontWeight: 600 }} data-testid="pedido-cupom-troca">
            Cupom de troca gerado: {ultimoPedido.cupomTrocaGerado.codigo} — R$ {ultimoPedido.cupomTrocaGerado.valor.toFixed(2)}
          </Typography>
        )}
      </Paper>

      <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 3 }}>
        <Typography variant="subtitle1" sx={{ marginBottom: 1 }}>Entrega</Typography>
        <Typography variant="body2" data-testid="pedido-endereco">{ultimoPedido.enderecoEntrega}</Typography>
      </Paper>

      <Button component={Link} to="/" variant="contained" data-testid="botao-voltar-catalogo">
        Voltar ao catálogo
      </Button>
    </Box>
  );
}