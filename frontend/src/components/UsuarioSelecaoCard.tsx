import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import CardActions from "@mui/material/CardActions";
import type { Cliente } from "../types/Cliente";

interface UsuarioSelecaoCardProps {
  cliente: Cliente;
  onSelecionar: (cliente: Cliente) => void;
}

export default function UsuarioSelecaoCard({ cliente, onSelecionar }: UsuarioSelecaoCardProps) {
  return (
    <Card sx={{ maxWidth: 345 }}>
      <CardContent>
        <Typography gutterBottom variant="h5" component="div">
          {cliente.nome}
        </Typography>
        <Typography variant="body2" sx={{ color: "text.secondary" }}>
          {cliente.email}
        </Typography>
      </CardContent>
      <CardActions>
        <Button size="small" color="primary" onClick={() => onSelecionar(cliente)}>
          Entrar
        </Button>
      </CardActions>
    </Card>
  );
}