import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import UsuarioSelecaoCard from "../components/UsuarioSelecaoCard";
import { useClientes } from "../contexts/ClientesContext";
import { useSessao } from "../contexts/SessaoContext";
import { useNavigate, Link } from "react-router-dom";
import type { Cliente } from "../types/Cliente";

export default function SelecaoUsuarios() {
  const { clientes } = useClientes();
  const { entrar } = useSessao();
  const navigate = useNavigate();

  function handleSelecionar(cliente: Cliente) {
  entrar(cliente);
  navigate(cliente.admin ? "/admin/pedidos" : "/");
}

  return (
    <Box sx={{ flexGrow: 1, padding: 3 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>
        Quem está usando o sistema?
      </Typography>

      <Grid container spacing={3}>
        {clientes.filter((c) => c.ativo).map((cliente) => (
          <Grid key={cliente.id} size={{ xs: 12, sm: 6, md: 4, lg: 3 }}>
            <UsuarioSelecaoCard cliente={cliente} onSelecionar={handleSelecionar} />
          </Grid>
        ))}
      </Grid>

      <Button component={Link} to="/cadastro-cliente" variant="outlined" sx={{ marginTop: 3 }}>
        Cadastrar novo cliente
      </Button>
    </Box>
  );
}