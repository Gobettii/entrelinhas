import LivroCard from "../components/LivroCard";
import { useLivros } from "../contexts/LivrosContext";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";

export default function Catalogo() {
  const { livros } = useLivros();

  return (
    <Box sx={{ flexGrow: 1, padding: 3 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>
        Catálogo
      </Typography>

      <Grid container spacing={3}>
        {livros.map((livro) => (
          <Grid key={livro.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
            <LivroCard livro={livro} />
          </Grid>
        ))}
      </Grid>
    </Box>
  );
}