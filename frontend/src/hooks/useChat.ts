import { useEffect, useRef, useState } from "react";
import { avaliarResposta, enviarPergunta, erroDoChat, listarMensagens } from "../services/chat";
import { adicionarPreferencia, erroDePreferencia } from "../services/preferencias";
import type { MensagemChat, MensagemChatTela } from "../types/Chat";
import type { SugestaoPreferencia } from "../types/Preferencia";

// RNF0044 (IA): estado e ações da conversa, compartilhados pela página /assistente e pelo widget.
// "carregar" adia a leitura do histórico até ser true (o widget só carrega ao abrir).
export function useChat(clienteId: number, carregar = true) {
  const [mensagens, setMensagens] = useState<MensagemChatTela[]>([]);
  const [carregandoHistorico, setCarregandoHistorico] = useState(true);
  const [pergunta, setPergunta] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!carregar) return;
    let ativo = true;
    listarMensagens(clienteId)
      .then((historico) => { if (ativo) setMensagens(historico); })
      .catch((err) => { if (ativo) setErro(erroDoChat(err, "Não foi possível carregar a conversa.")); })
      .finally(() => { if (ativo) setCarregandoHistorico(false); });
    return () => { ativo = false; };
  }, [clienteId, carregar]);

  // O campo fica desabilitado durante o envio; ao liberar, o foco volta para ele
  useEffect(() => {
    if (!enviando) inputRef.current?.focus();
  }, [enviando]);

  async function enviar() {
    const texto = pergunta.trim();
    if (!texto || enviando) return;

    // A pergunta aparece na conversa enquanto o assistente pensa; se der erro, volta para o campo
    const provisoria: MensagemChat = {
      id: -Date.now(),
      papel: "cliente",
      texto,
      dataCriacao: new Date().toISOString(),
      livros: [],
      util: null,
    };
    setErro(null);
    setEnviando(true);
    setMensagens((atuais) => [...atuais, provisoria]);
    setPergunta("");

    try {
      const resposta = await enviarPergunta(clienteId, texto);
      setMensagens((atuais) => [
        ...atuais,
        {
          id: resposta.mensagemId,
          papel: "assistente",
          texto: resposta.texto,
          dataCriacao: new Date().toISOString(),
          livros: resposta.livros,
          util: null,
          sugestoesPreferencia: resposta.sugestoesPreferencia,
        },
      ]);
    } catch (err) {
      setMensagens((atuais) => atuais.filter((m) => m.id !== provisoria.id));
      setPergunta(texto);
      setErro(erroDoChat(err, "Não foi possível enviar sua pergunta. Tente novamente."));
    } finally {
      setEnviando(false);
    }
  }

  async function avaliar(mensagemId: number, util: boolean): Promise<boolean> {
    try {
      await avaliarResposta(clienteId, mensagemId, util);
      setMensagens((atuais) => atuais.map((m) => (m.id === mensagemId ? { ...m, util } : m)));
      return true;
    } catch (err) {
      setErro(erroDoChat(err, "Não foi possível registrar sua avaliação. Tente novamente."));
      return false;
    }
  }

  // Critério (e): a preferência sugerida pela conversa só é gravada quando o cliente confirma
  async function salvarPreferencia(sugestao: SugestaoPreferencia): Promise<boolean> {
    try {
      await adicionarPreferencia(clienteId, { tipo: sugestao.tipo, valor: sugestao.valor, origem: "Conversa" });
      return true;
    } catch (err) {
      setErro(erroDePreferencia(err, "Não foi possível salvar a preferência. Tente novamente."));
      return false;
    }
  }

  function usarSugestao(texto: string) {
    setPergunta(texto);
    inputRef.current?.focus();
  }

  return {
    mensagens,
    carregandoHistorico,
    pergunta,
    setPergunta,
    enviando,
    erro,
    setErro,
    inputRef,
    enviar,
    avaliar,
    salvarPreferencia,
    usarSugestao,
  };
}
