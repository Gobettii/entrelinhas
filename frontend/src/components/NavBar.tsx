import { useState } from "react";
import AppBar from '@mui/material/AppBar';
import Box from '@mui/material/Box';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import Button from '@mui/material/Button';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import ListItemIcon from '@mui/material/ListItemIcon';
import PersonIcon from '@mui/icons-material/Person';
import LogoutIcon from '@mui/icons-material/Logout';
import KeyboardArrowDownIcon from '@mui/icons-material/KeyboardArrowDown';
import { Link, useNavigate } from 'react-router-dom';
import { useSessao } from '../contexts/SessaoContext';
import logo from '../assets/entrelinhas-logo-1.png';
import SinoNotificacoes from './SinoNotificacoes';

export default function NavBar() {
  const { usuarioAtual, sair } = useSessao();
  const navigate = useNavigate();
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const menuAberto = Boolean(anchorEl);

  function handleAbrirMenu(e: React.MouseEvent<HTMLElement>) {
    setAnchorEl(e.currentTarget);
  }

  function handleFecharMenu() {
    setAnchorEl(null);
  }

  function handleIrParaPerfil() {
    handleFecharMenu();
    navigate("/perfil");
  }

  function handleSair() {
    handleFecharMenu();
    sair();
    navigate("/entrar");
  }

  return (
    <Box sx={{ flexGrow: 1 }}>
      <AppBar position="static">
        <Toolbar>
          <Box sx={{ flexGrow: 1, display: "flex", alignItems: "center" }}>
            <Box component={Link} to={usuarioAtual?.admin ? "/admin/pedidos" : "/"} sx={{ display: "flex", alignItems: "center" }}>
              <img src={logo} alt="Entrelinhas" style={{ height: 36 }} />
            </Box>
          </Box>

          {usuarioAtual ? (
            usuarioAtual.admin ? (
              <>
                <Button color="inherit" component={Link} to="/admin/pedidos">Pedidos</Button>
                <Button color="inherit" component={Link} to="/admin/trocas" data-testid="link-nav-trocas">Trocas</Button>
                <Button color="inherit" component={Link} to="/clientes" data-testid="link-nav-clientes">Clientes</Button>
                <Button color="inherit" component={Link} to="/admin/analise" data-testid="link-nav-analise">Análise</Button>
                <Button color="inherit" component={Link} to="/admin/cupons">Cupons</Button>
              </>
            ) : (
              <>
                <SinoNotificacoes clienteId={usuarioAtual.id} />
                <Button color="inherit" component={Link} to="/cupons" data-testid="link-nav-cupons">Cupons</Button>
                <Button color="inherit" component={Link} to="/" data-testid="link-nav-catalogo">Catálogo</Button>
                <Button color="inherit" component={Link} to="/carrinho" data-testid="link-nav-carrinho">Carrinho</Button>
                <Button color="inherit" component={Link} to="/assistente" data-testid="link-nav-assistente">Assistente</Button>
              </>
            )
          ) : null}

          {usuarioAtual ? (
            <>
              <Button
                color="inherit"
                onClick={handleAbrirMenu}
                endIcon={<KeyboardArrowDownIcon />}
                sx={{ marginLeft: 1 }}
                data-testid="botao-menu-usuario"
              >
                {usuarioAtual.nome}
              </Button>
              <Menu anchorEl={anchorEl} open={menuAberto} onClose={handleFecharMenu}>
                <MenuItem onClick={handleIrParaPerfil} data-testid="menu-item-meu-perfil">
                  <ListItemIcon><PersonIcon fontSize="small" /></ListItemIcon>
                  Meu Perfil
                </MenuItem>
                <MenuItem onClick={handleSair} data-testid="menu-item-sair">
                  <ListItemIcon><LogoutIcon fontSize="small" /></ListItemIcon>
                  Sair
                </MenuItem>
              </Menu>
            </>
          ) : (
            <Button color="inherit" component={Link} to="/entrar">Entrar</Button>
          )}
        </Toolbar>
      </AppBar>
    </Box>
  );
}