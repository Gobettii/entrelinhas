import { useState } from "react";
import { useLivros } from "../contexts/LivrosContext";
import LivroCard from "../components/LivroCard";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";
import Paper from "@mui/material/Paper";
import Chip from "@mui/material/Chip";
import Stack from "@mui/material/Stack";
import TextField from "@mui/material/TextField";
import Button from "@mui/material/Button";
import Divider from "@mui/material/Divider";
import InputAdornment from "@mui/material/InputAdornment";
import { useSnackbar } from "notistack";
import LocalShippingIcon from "@mui/icons-material/LocalShipping";
import VerifiedUserIcon from "@mui/icons-material/VerifiedUser";
import CreditCardIcon from "@mui/icons-material/CreditCard";
import SearchIcon from "@mui/icons-material/Search";

export default function Home() {
  const { enqueueSnackbar } = useSnackbar();
  const { livros } = useLivros();
  const categorias = Array.from(new Set(livros.map((l) => l.categoria)));
  const [categoriaAtiva, setCategoriaAtiva] = useState<string | null>(null);
  const [busca, setBusca] = useState("");
  const [email, setEmail] = useState("");

  const maisVendidos = livros.filter((l) => l.destaque);

  const livrosFiltrados = livros
    .filter((l) => (categoriaAtiva ? l.categoria === categoriaAtiva : true))
    .filter((l) => {
      const termo = busca.trim().toLowerCase();
      if (!termo) return true;
      return l.titulo.toLowerCase().includes(termo) || l.autor.toLowerCase().includes(termo);
    });

  function handleNewsletter() {
    if (!email.trim()) {
      enqueueSnackbar("Digite um e-mail válido", { variant: "warning" });
      return;
    }
    enqueueSnackbar("Inscrição confirmada! Fique de olho no seu e-mail.", { variant: "success" });
    setEmail("");
  }

  const beneficios = [
    { icon: <LocalShippingIcon />, texto: "Entrega para todo o Brasil" },
    { icon: <VerifiedUserIcon />, texto: "Compra 100% segura" },
    { icon: <CreditCardIcon />, texto: "Parcele em até 3x sem juros" },
  ];

  return (
    <Box>
      {/* Barra de benefícios */}
      <Box sx={{ backgroundColor: "grey.100", borderBottom: "1px solid", borderColor: "divider" }}>
        <Stack
          direction={{ xs: "column", sm: "row" }}
          spacing={{ xs: 1, sm: 4 }}
          sx={{ padding: 1.5, justifyContent: "center", alignItems: "center" }}
        >
          {beneficios.map((b, i) => (
            <Box key={i} sx={{ display: "flex", alignItems: "center", gap: 1, color: "text.secondary" }}>
              <Box sx={{ display: "flex", color: "secondary.main" }}>{b.icon}</Box>
              <Typography variant="body2">{b.texto}</Typography>
            </Box>
          ))}
        </Stack>
      </Box>

      {/* Banner principal */}
      <Box
        sx={{
          position: "relative",
          minHeight: { xs: 320, md: 480 },
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          justifyContent: "center",
          backgroundImage: `linear-gradient(rgba(17, 28, 58, 0.85), rgba(17, 28, 58, 0.85)), url('https://images.unsplash.com/photo-1512820790803-83ca734da794?w=1600')`,
          backgroundSize: "cover",
          backgroundPosition: "center",
          color: "white",
          padding: { xs: 5, md: 10 },
          textAlign: "center",
        }}
      >
        <Typography
          variant="h3"
          sx={{
            fontFamily: '"Lora", serif',
            fontWeight: 700,
            marginBottom: 1.5,
            position: "relative",
            zIndex: 1,
          }}
        >
          Sua próxima leitura está aqui
        </Typography>
        <Typography variant="body1" sx={{ color: "grey.300", maxWidth: 480, marginX: "auto" }}>
          Livros selecionados para quem gosta de se perder{" "}
          <Box component="span" sx={{ color: "secondary.main", fontWeight: 600 }}>
            entre linhas
          </Box>
          .
        </Typography>
      </Box>

      {/* Prateleira: mais vendidos */}
      {maisVendidos.length > 0 && (
        <Box sx={{ padding: 3, paddingBottom: 0 }}>
          <Typography variant="h4" sx={{ marginBottom: 2 }}>Mais vendidos</Typography>
          <Grid container spacing={3}>
            {maisVendidos.map((livro) => (
              <Grid key={livro.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
                <LivroCard livro={livro} />
              </Grid>
            ))}
          </Grid>
        </Box>
      )}

      {/* Catálogo completo com busca e filtros */}
      <Box sx={{ padding: 3 }}>
        <Typography variant="h4" sx={{ marginBottom: 2 }}>Catálogo completo</Typography>

        <TextField
          fullWidth
          placeholder="Buscar por título ou autor..."
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          sx={{
            marginBottom: 3,
            maxWidth: 480,
            backgroundColor: "white",
            borderRadius: 3,
            boxShadow: "0 2px 8px rgba(17, 28, 58, 0.08)",
            "& .MuiOutlinedInput-root": {
              borderRadius: 3,
              "& fieldset": {
                borderColor: "transparent",
              },
              "&:hover fieldset": {
                borderColor: "secondary.main",
              },
              "&.Mui-focused fieldset": {
                borderColor: "secondary.main",
                borderWidth: 2,
              },
            },
          }}
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon sx={{ color: "primary.main" }} />
                </InputAdornment>
              ),
            },
          }}
        />

        <Stack direction="row" spacing={1} sx={{ marginBottom: 3, flexWrap: "wrap", gap: 1 }}>
          <Chip
            label="Todos"
            onClick={() => setCategoriaAtiva(null)}
            color={categoriaAtiva === null ? "primary" : "default"}
            variant={categoriaAtiva === null ? "filled" : "outlined"}
          />
          {categorias.map((categoria) => (
            <Chip
              key={categoria}
              label={categoria}
              onClick={() => setCategoriaAtiva(categoria)}
              color={categoriaAtiva === categoria ? "primary" : "default"}
              variant={categoriaAtiva === categoria ? "filled" : "outlined"}
            />
          ))}
        </Stack>

        {livrosFiltrados.length === 0 ? (
          <Typography color="text.secondary">
            Nenhum livro encontrado{busca ? ` para "${busca}"` : " nessa categoria"}.
          </Typography>
        ) : (
          <Grid container spacing={3}>
            {livrosFiltrados.map((livro) => (
              <Grid key={livro.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
                <LivroCard livro={livro} />
              </Grid>
            ))}
          </Grid>
        )}
      </Box>

      {/* Bloco institucional */}
      <Box sx={{ backgroundColor: "grey.100", padding: { xs: 3, md: 6 } }}>
        <Box sx={{ maxWidth: 700, marginX: "auto", textAlign: "center" }}>
          <Typography variant="h5" sx={{ marginBottom: 2 }}>Sobre a Entrelinhas</Typography>
          <Typography variant="body1" color="text.secondary" sx={{ lineHeight: 1.8 }}>
            A Entrelinhas nasceu para conectar leitores aos livros certos, com uma curadoria
            cuidadosa e uma experiência de compra simples, do clique à entrega. Aqui, cada
            recomendação é pensada para quem enxerga em cada página uma nova possibilidade.
          </Typography>
        </Box>
      </Box>

      {/* Newsletter */}
      <Box sx={{ padding: { xs: 3, md: 6 }, textAlign: "center" }}>
        <Typography variant="h5" sx={{ marginBottom: 1 }}>Receba nossas novidades</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 3 }}>
          Cadastre seu e-mail e fique por dentro de lançamentos e promoções.
        </Typography>
        <Stack direction={{ xs: "column", sm: "row" }} spacing={1} sx={{ maxWidth: 420, marginX: "auto", justifyContent: "center" }}>
          <TextField
            size="small"
            fullWidth
            placeholder="seu@email.com"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
          <Button variant="contained" color="secondary" sx={{ color: "primary.main", fontWeight: 700, whiteSpace: "nowrap" }} onClick={handleNewsletter}>
            Inscrever
          </Button>
        </Stack>
      </Box>

      <Divider />

      {/* Rodapé simples */}
      <Box sx={{ backgroundColor: "primary.main", color: "grey.300", padding: 4 }}>
        <Grid container spacing={4} sx={{ maxWidth: 1000, marginX: "auto" }}>
          <Grid size={{ xs: 12, sm: 4 }}>
            <Typography variant="subtitle2" sx={{ color: "white", marginBottom: 1 }}>Entrelinhas</Typography>
            <Typography variant="body2">Livraria online, feita para quem ama ler.</Typography>
          </Grid>
          <Grid size={{ xs: 12, sm: 4 }}>
            <Typography variant="subtitle2" sx={{ color: "white", marginBottom: 1 }}>Ajuda</Typography>
            <Typography variant="body2">Formas de entrega</Typography>
            <Typography variant="body2">Trocas e devoluções</Typography>
          </Grid>
          <Grid size={{ xs: 12, sm: 4 }}>
            <Typography variant="subtitle2" sx={{ color: "white", marginBottom: 1 }}>Contato</Typography>
            <Typography variant="body2">contato@entrelinhas.com.br</Typography>
          </Grid>
        </Grid>
      </Box>
    </Box>
  );
}