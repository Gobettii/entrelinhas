import { useEffect, useRef, useState } from "react";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Chip from "@mui/material/Chip";
import Paper from "@mui/material/Paper";
import Typography from "@mui/material/Typography";
import ChatListaMensagens from "../components/ChatListaMensagens";
import ChatEntrada from "../components/ChatEntrada";
import { useSessao } from "../contexts/SessaoContext";
import { avaliarResposta, enviarPergunta, erroDoChat, listarMensagens } from "../services/chat";
import { adicionarPreferencia, erroDePreferencia } from "../services/preferencias";
import type { MensagemChat, MensagemChatTela } from "../types/Chat";
import type { SugestaoPreferencia } from "../types/Preferencia";

const SUGESTOES = [
  "Quero um livro de fantasia",
  "Quanto tem de páginas o livro que comprei por último?",
  "Qual livro você me recomenda hoje?",
];

// RNF0044 (IA): chat de recomendação do perfil cliente
export default function AssistenteLeitura() {
  const { usuarioAtual } = useSessao();
  const clienteId = Number(usuarioAtual?.id);

  const [mensagens, setMensagens] = useState<MensagemChatTela[]>([]);
  const [carregandoHistorico, setCarregandoHistorico] = useState(true);
  const [pergunta, setPergunta] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    let ativo = true;
    listarMensagens(clienteId)
      .then((historico) => { if (ativo) setMensagens(historico); })
      .catch((err) => { if (ativo) setErro(erroDoChat(err, "Não foi possível carregar a conversa.")); })
      .finally(() => { if (ativo) setCarregandoHistorico(false); });
    return () => { ativo = false; };
  }, [clienteId]);

  // O campo fica desabilitado durante o envio; ao liberar, o foco volta para ele
  useEffect(() => {
    if (!enviando) inputRef.current?.focus();
  }, [enviando]);

  async function handleEnviar() {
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

  async function handleAvaliar(mensagemId: number, util: boolean): Promise<boolean> {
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
  async function handleSalvarPreferencia(sugestao: SugestaoPreferencia): Promise<boolean> {
    try {
      await adicionarPreferencia(clienteId, { tipo: sugestao.tipo, valor: sugestao.valor, origem: "Conversa" });
      return true;
    } catch (err) {
      setErro(erroDePreferencia(err, "Não foi possível salvar a preferência. Tente novamente."));
      return false;
    }
  }

  function handleSugestao(texto: string) {
    setPergunta(texto);
    inputRef.current?.focus();
  }

  const boasVindas = (
    <Box sx={{ margin: "auto", textAlign: "center", maxWidth: 520 }}>
      <Typography variant="h6" sx={{ marginBottom: 1 }}>
        Olá! Sou o assistente de leitura da Entrelinhas.
      </Typography>
      <Typography variant="body2" sx={{ color: "text.secondary", marginBottom: 2 }}>
        Peça uma indicação ou tire dúvidas sobre os livros do catálogo e sobre as suas compras.
      </Typography>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", justifyContent: "center" }}>
        {SUGESTOES.map((s) => (
          <Chip
            key={s}
            label={s}
            variant="outlined"
            onClick={() => handleSugestao(s)}
            aria-label={`Usar a sugestão: ${s}`}
            data-testid="chat-sugestao"
          />
        ))}
      </Box>
    </Box>
  );

  return (
    <Box sx={{ padding: 3 }} data-testid="chat-pagina">
      <Typography variant="h5" sx={{ marginBottom: 2 }}>
        Assistente de leitura
      </Typography>

      {erro && (
        <Alert severity="error" onClose={() => setErro(null)} sx={{ marginBottom: 2 }} data-testid="chat-erro">
          {erro}
        </Alert>
      )}

      <Paper
        elevation={1}
        sx={{ display: "flex", flexDirection: "column", height: "calc(100vh - 220px)", minHeight: 420 }}
      >
        {carregandoHistorico ? (
          <Box sx={{ flexGrow: 1, display: "flex", alignItems: "center", justifyContent: "center" }}>
            <Typography variant="body2" sx={{ color: "text.secondary" }}>Carregando conversa...</Typography>
          </Box>
        ) : (
          <ChatListaMensagens
            mensagens={mensagens}
            enviando={enviando}
            onAvaliar={handleAvaliar}
            onSalvarPreferencia={handleSalvarPreferencia}
            vazio={boasVindas}
          />
        )}
        <ChatEntrada
          valor={pergunta}
          onChange={setPergunta}
          onEnviar={handleEnviar}
          enviando={enviando || carregandoHistorico}
          inputRef={inputRef}
        />
      </Paper>
    </Box>
  );
}
