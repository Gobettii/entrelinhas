import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import CardActionArea from "@mui/material/CardActionArea";
import CardActions from "@mui/material/CardActions";
import type { Cliente } from "../types/Cliente";
import { Link } from "react-router-dom";

interface ClienteCardProps {
  cliente: Cliente;
  onInativar: (id: string) => void;
  onAtivar: (id: string) => void;
}

export default function ClienteCard({ cliente, onInativar, onAtivar }: ClienteCardProps) {
  return (
    <Card sx={{ maxWidth: 345, opacity: cliente.ativo ? 1 : 0.5 }}>
      <CardActionArea>
        <CardContent>
          <Typography gutterBottom variant="h5" component="div">
            {cliente.nome}
          </Typography>
          <Typography variant="body2" sx={{ color: "text.secondary" }}>
            {cliente.email} — {cliente.telefone} - {cliente.cpf} - {cliente.ativo ? "Ativo" : "Inativo"}
          </Typography>
        </CardContent>
      </CardActionArea>
      <CardActions>
        <Button size="small" color="primary" component={Link} to={`/clientes/editar/${cliente.id}`}>
          Editar
        </Button>
        <Button
          size="small"
          color="secondary"
          disabled={!cliente.ativo}
          onClick={() => onInativar(cliente.id)}
        >
          {cliente.ativo ? "Inativar" : "Inativado"}
        </Button>
        <Button
          size="small"
          color="secondary"
          disabled={cliente.ativo}
          onClick={() => onAtivar(cliente.id)}
        >
          {cliente.ativo ? "Ativado" : "Ativar"}
        </Button>
        <Button size="small" color="primary" component={Link} to={`/clientes/${cliente.id}/pedidos`}>
          Ver pedidos
        </Button>
      </CardActions>
    
    </Card>
  );
}