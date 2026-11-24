import { useEffect, useRef, useState } from "react";
import { useLocation } from "react-router-dom";
import ChatWidgetBotao from "./ChatWidgetBotao";
import ChatWidgetPainel from "./ChatWidgetPainel";
import { useSessao } from "../contexts/SessaoContext";
import { ChatVarianteContext, type ChatVariante } from "../contexts/ChatVarianteContext";

const VARIANTE: ChatVariante = { prefixo: "widget-chat", compacto: true };
const PAINEL_ID = "widget-chat-painel";

// Telas sem o widget: entrada, o próprio chat em tela cheia e as telas de compra (botões de ação no rodapé)
function ocultoNaRota(caminho: string): boolean {
  return caminho === "/entrar" || caminho === "/assistente" || caminho === "/carrinho" || caminho.startsWith("/checkout");
}

// RNF0044 (IA): chat flutuante, só para o perfil cliente logado
export default function ChatWidget() {
  const { usuarioAtual } = useSessao();
  const { pathname } = useLocation();

  if (!usuarioAtual || usuarioAtual.admin || ocultoNaRota(pathname)) return null;

  // key: trocar de cliente recria o widget (conversa e estado do zero)
  return <ChatWidgetCliente key={usuarioAtual.id} clienteId={Number(usuarioAtual.id)} />;
}

function ChatWidgetCliente({ clienteId }: { clienteId: number }) {
  // Aberto/fechado só em memória; fechar não desmonta o painel, então a conversa continua
  const [aberto, setAberto] = useState(false);
  const [jaAberto, setJaAberto] = useState(false);
  const botaoRef = useRef<HTMLButtonElement>(null);

  function abrir() {
    setAberto(true);
    setJaAberto(true);
  }

  function fechar() {
    setAberto(false);
    botaoRef.current?.focus();
  }

  // Esc fecha o painel (com o foco dentro ou fora dele) e devolve o foco ao botão
  useEffect(() => {
    if (!aberto) return;
    function handleKeyDown(e: globalThis.KeyboardEvent) {
      if (e.key !== "Escape") return;
      setAberto(false);
      botaoRef.current?.focus();
    }
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [aberto]);

  return (
    <ChatVarianteContext.Provider value={VARIANTE}>
      <ChatWidgetPainel id={PAINEL_ID} clienteId={clienteId} aberto={aberto} carregar={jaAberto} onFechar={fechar} />
      <ChatWidgetBotao aberto={aberto} onClick={aberto ? fechar : abrir} botaoRef={botaoRef} painelId={PAINEL_ID} />
    </ChatVarianteContext.Provider>
  );
}
