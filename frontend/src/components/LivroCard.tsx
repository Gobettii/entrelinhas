import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import CardMedia from "@mui/material/CardMedia";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import CardActionArea from "@mui/material/CardActionArea";
import CardActions from "@mui/material/CardActions";
import Box from "@mui/material/Box";
import { type Livro } from "../types/Livro";
import { Link } from "react-router-dom";
import { useLivros } from "../contexts/LivrosContext";

export default function LivroCard({ livro }: { livro: Livro }) {
  const { capaPadrao } = useLivros();
  const estoque = (livro as Partial<Record<"estoque", number>>).estoque;
  const indisponivel = estoque !== undefined && estoque <= 0;

  return (
    <Card
      sx={{
        maxWidth: 345,
        transition: "transform 0.2s ease, box-shadow 0.2s ease",
        "&:hover": { transform: "translateY(-4px)", boxShadow: 6 },
      }}
    >
      <CardActionArea component={Link} to={`/livro/${livro.id}`} data-testid={`card-livro-${livro.id}`}>
        <Box sx={{ height: 260, backgroundColor: "grey.100", display: "flex", alignItems: "center", justifyContent: "center" }}>
          <CardMedia
            component="img"
            image={livro.capa}
            alt={livro.titulo}
            onError={(e: React.SyntheticEvent<HTMLImageElement>) => {
              // capa externa não carregou: volta ao placeholder (só troca uma vez)
              const reserva = capaPadrao(livro.titulo);
              if (e.currentTarget.src !== reserva) e.currentTarget.src = reserva;
            }}
            sx={{ height: "100%", width: "100%", objectFit: "contain" }}
          />
        </Box>
        <CardContent>
          <Typography gutterBottom variant="subtitle1" component="div" sx={{ lineHeight: 1.3 }}>
            {livro.titulo}
          </Typography>
          <Typography variant="body2" sx={{ color: "text.secondary" }}>
            {livro.autor} — {livro.anoPublicacao} - {livro.categoria}
          </Typography>
          <Typography
            variant="h6"
            sx={{ marginTop: 1, color: "secondary.main", fontFamily: '"Lora", serif', fontWeight: 700 }}
          >
            R$ {livro.preco.toFixed(2)}
          </Typography>
          {indisponivel && (
            <Typography variant="body2" sx={{ color: "error.main", fontWeight: 600 }}>
              Indisponível
            </Typography>
          )}
        </CardContent>
      </CardActionArea>
      <CardActions>
        <Button size="small" variant="contained" color="primary" fullWidth component={Link} to={`/livro/${livro.id}`}>
          Ver Detalhes
        </Button>
      </CardActions>
    </Card>
  );
}