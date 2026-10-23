import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { SnackbarProvider } from 'notistack'
import { ClientesProvider } from './contexts/ClientesContext'
import { SessaoProvider } from './contexts/SessaoContext'
import { CarrinhoProvider } from './contexts/CarrinhoContext'
import { CheckoutProvider } from './contexts/CheckoutContext.tsx'
import { PedidosProvider } from './contexts/PedidoContext'
import { CuponsProvider } from './contexts/CuponsContext'
import './index.css'
import App from './App.tsx'
import { ThemeProvider, CssBaseline } from '@mui/material';
import { theme } from './theme';
import { LivrosProvider } from './contexts/LivrosContext.tsx';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider theme={theme}>
    <CssBaseline />
      <ClientesProvider>
      <LivrosProvider>
       <CheckoutProvider>
        <SessaoProvider>
          <CarrinhoProvider>
            <PedidosProvider>
              <CuponsProvider>
                <BrowserRouter>
                  <SnackbarProvider maxSnack={3}>
                    <App />
                  </SnackbarProvider>
                </BrowserRouter>
              </CuponsProvider>
            </PedidosProvider>
          </CarrinhoProvider>
        </SessaoProvider>
      </CheckoutProvider>
      </LivrosProvider>
      </ClientesProvider>
    </ThemeProvider>
  </StrictMode>,
)