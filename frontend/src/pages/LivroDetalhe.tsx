import { useState } from "react";
import { useParams, Link } from "react-router-dom";
import { useLivros } from "../contexts/LivrosContext";
import { useCarrinho } from "../contexts/CarrinhoContext";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import TextField from "@mui/material/TextField";
import Breadcrumbs from "@mui/material/Breadcrumbs";
import ArrowBackIcon from "@mui/icons-material/ArrowBack";

export default function LivroDetalhe() {
  const { id } = useParams();
  const { livros, carregando } = useLivros();
  const { adicionarAoCarrinho } = useCarrinho();
  const { enqueueSnackbar } = useSnackbar();
  const [quantidadeTexto, setQuantidadeTexto] = useState("1");

  const livro = livros.find((l) => l.id === Number(id));

  if (carregando) {
    return (
      <Box sx={{ padding: 3 }}>
        <Typography>Carregando...</Typography>
      </Box>
    );
  }

  if (!livro) {
    return (
      <Box sx={{ padding: 3 }}>
        <Typography variant="h5">Livro não encontrado.</Typography>
        <Button component={Link} to="/" sx={{ marginTop: 2 }}>Voltar ao catálogo</Button>
      </Box>
    );
  }

  const estoque = livro.estoque ?? 0;
  const indisponivel = estoque <= 0;

  async function handleAdicionar() {
    if (!livro) return;
    const quantidade = parseInt(quantidadeTexto, 10);
    if (isNaN(quantidade) || quantidade < 1) {
      enqueueSnackbar("Informe uma quantidade válida (mínimo 1).", { variant: "warning" });
      return;
    }

    // RN0031 / RN0044 - o carrinho no servidor recusa item indisponível ou acima do estoque e bloqueia o item
    const erro = await adicionarAoCarrinho(livro, quantidade);
    if (erro) {
      enqueueSnackbar(erro, { variant: "error" });
      return;
    }
    enqueueSnackbar(`${quantidade}x "${livro.titulo}" adicionado ao carrinho!`, { variant: "success" });
  }

  return (
    <Box sx={{ padding: 3, maxWidth: 900 }}>
      <Breadcrumbs sx={{ marginBottom: 3 }}>
        <Typography
          component={Link}
          to="/"
          sx={{ display: "flex", alignItems: "center", gap: 0.5, color: "text.secondary", textDecoration: "none" }}
        >
          <ArrowBackIcon fontSize="small" /> Catálogo
        </Typography>
        <Typography color="text.primary">{livro.titulo}</Typography>
      </Breadcrumbs>

      <Grid container spacing={4}>
        <Grid size={{ xs: 12, sm: 5 }}>
          <Box
            component="img"
            src={livro.capa}
            alt={livro.titulo}
            sx={{ width: "100%", borderRadius: 1, boxShadow: 3 }}
          />
        </Grid>

        <Grid size={{ xs: 12, sm: 7 }}>
          <Typography variant="h4" sx={{ marginBottom: 0.5 }} data-testid="livro-titulo">{livro.titulo}</Typography>
          <Typography variant="body1" color="text.secondary" sx={{ marginBottom: 2 }}>
            {livro.autor} — {livro.anoPublicacao} · {livro.categoria}
          </Typography>

          <Typography variant="h4" sx={{ color: "secondary.main", fontFamily: '"Lora", serif', fontWeight: 700, marginBottom: 1 }}>
            R$ {livro.preco.toFixed(2)}
          </Typography>

          <Typography
            variant="body2"
            sx={{ marginBottom: 3, fontWeight: 600, color: indisponivel ? "error.main" : "success.main" }}
            data-testid="livro-estoque"
          >
            {indisponivel ? "Indisponível em estoque" : `${estoque} em estoque`}
          </Typography>

          <Typography variant="subtitle2" sx={{ marginBottom: 1 }}>Sinopse</Typography>
          <Typography variant="body1" color="text.secondary" sx={{ marginBottom: 3, lineHeight: 1.7 }}>
            {livro.sinopse}
          </Typography>

          <Box sx={{ display: "flex", gap: 2, alignItems: "center" }}>
            <TextField
              type="number"
              size="small"
              label="Quantidade"
              value={quantidadeTexto}
              onChange={(e) => setQuantidadeTexto(e.target.value)}
              sx={{ width: 100 }}
              disabled={indisponivel}
              slotProps={{ htmlInput: { min: 1, "data-testid": "input-quantidade-livro" } }}
            />
            <Button
              variant="contained"
              color="primary"
              size="large"
              onClick={handleAdicionar}
              disabled={indisponivel}
              data-testid="botao-adicionar-carrinho"
            >
              Adicionar ao carrinho
            </Button>
          </Box>
        </Grid>
      </Grid>
    </Box>
  );
}