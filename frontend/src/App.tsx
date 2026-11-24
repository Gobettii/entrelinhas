import './App.css'
import Catalogo from './pages/Catalogo'
import Carrinho from './pages/Carrinho'
import Perfil from './pages/Perfil'
import { Routes, Route } from 'react-router-dom'
import NavBar from './components/NavBar'
import CadastroCliente from './pages/CadastroCliente'
import Clientes from './pages/Clientes'
import SelecaoUsuario from './pages/SelecaoUsuario'
import RotaProtegida from './components/RotaProtegida'
import SelecionarEndereco from './pages/SelecionarEndereco'
import Pagamento from './pages/Pagamento'
import PainelAdmin from './pages/PainelAdmin'
import RotaAdmin from './components/RotaAdmin'
import Cupons from './pages/Cupons'
import RotaCliente from './components/RotaCliente'
import AssistenteLeitura from './pages/AssistenteLeitura'
import GraficoAnalise from './pages/GraficoAnalise'
import PedidosDoCliente from './pages/PedidosDoCliente'
import GerenciarCupons from './pages/GerenciarCupons'
import { Box } from '@mui/material'
import Home from './pages/Home'
import LivroDetalhe from './pages/LivroDetalhe'
import ConfirmacaoPedido from './pages/ConfirmacaoPedido'
import AdminTrocas from './pages/AdminTrocas'
import ChatWidget from './components/ChatWidget'

function App() {
  return (
    <>
      <NavBar />
       <Box sx={{ maxWidth: 1400, marginX: "auto" }}>
      <Routes>
        <Route path="/" element={<RotaProtegida><Home /></RotaProtegida>} />
        <Route path="/livro/:id" element={<RotaProtegida><LivroDetalhe /></RotaProtegida>} />
        <Route path="/clientes/:id/pedidos" element={<RotaAdmin><PedidosDoCliente /></RotaAdmin>} />
        <Route path="/admin/cupons" element={<RotaAdmin><GerenciarCupons /></RotaAdmin>} />
        <Route path="/admin/pedidos" element={<RotaAdmin><PainelAdmin /></RotaAdmin>} />
        <Route path="/admin/trocas" element={<RotaAdmin><AdminTrocas /></RotaAdmin>} />
        <Route path="/cupons" element={<RotaProtegida><Cupons /></RotaProtegida>} />
        <Route path="/assistente" element={<RotaCliente><AssistenteLeitura /></RotaCliente>} />
        <Route path="/checkout/pagamento" element={<RotaProtegida><Pagamento /></RotaProtegida>} />
        <Route path="/checkout/confirmacao" element={<RotaProtegida><ConfirmacaoPedido /></RotaProtegida>} />
        <Route path="/checkout/endereco" element={<SelecionarEndereco />} />
        <Route path="/" element={<RotaProtegida><Catalogo /></RotaProtegida>} />
        <Route path="/entrar" element={<SelecaoUsuario />} />
        <Route path="/carrinho" element={<Carrinho />} />
        <Route path="/perfil" element={<RotaProtegida><Perfil /></RotaProtegida>} />
        <Route path="/cadastro-cliente" element={<CadastroCliente />} />
        <Route path="/clientes/editar/:id" element={<CadastroCliente />} />
        <Route path="/admin/analise" element={<RotaAdmin><GraficoAnalise /></RotaAdmin>} />
        <Route path="/clientes" element={<RotaAdmin><Clientes /></RotaAdmin>} />
        <Route path="*" element={<h1>404 - Página não encontrada</h1>} />
      </Routes>
      </Box>
      <ChatWidget />
    </>
  )
}

export default App