import { useEffect, useState } from "react";
import { useCarrinho } from "../contexts/CarrinhoContext";
import { useSessao } from "../contexts/SessaoContext";
import { useCheckout } from "../contexts/CheckoutContext";
import { useClientes } from "../contexts/ClientesContext";
import { useLivros } from "../contexts/LivrosContext";
import { useNavigate } from "react-router-dom";
import { useSnackbar } from "notistack";
import type { Cupom } from "../types/Cupom";
import { api, mensagemDeErro } from "../services/api";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";
import FormControlLabel from "@mui/material/FormControlLabel";
import Checkbox from "@mui/material/Checkbox";
import Button from "@mui/material/Button";
import Divider from "@mui/material/Divider";
import TextField from "@mui/material/TextField";
import IconButton from "@mui/material/IconButton";
import DeleteIcon from "@mui/icons-material/Delete";
import Paper from "@mui/material/Paper";
import LocalShippingIcon from "@mui/icons-material/LocalShipping";

interface CartaoNovo {
  id: string;
  numero: string;
  nomeImpresso: string;
  bandeira: string;
  codigoSeguranca: string;
  incorporar: boolean;
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function paraCupom(dto: any): Cupom {
  return {
    codigo: dto.codigo,
    tipo: dto.tipo === "Troca" ? "troca" : "promocional",
    valor: dto.valor,
    clienteId: dto.clienteId != null ? String(dto.clienteId) : undefined,
  };
}

function arredondar(valor: number): number {
  return Math.round(valor * 100) / 100;
}

function lerValor(texto: string | undefined): number {
  const n = parseFloat((texto ?? "").replace(",", "."));
  return isNaN(n) ? 0 : n;
}

const formCartaoVazio = { numero: "", nomeImpresso: "", bandeira: "", codigoSeguranca: "" };

export default function Pagamento() {
  const { itens, obterTotalCarrinho, obterQuantidadeTotal, limparCarrinho } = useCarrinho();
  const { recarregarLivros } = useLivros();
  const { usuarioAtual, entrar } = useSessao();
  const { enderecoSelecionadoId, novoEndereco, incorporarEndereco, registrarPedido } = useCheckout();
  const { buscarCliente } = useClientes();
  const navigate = useNavigate();
  const { enqueueSnackbar } = useSnackbar();

  const [valores, setValores] = useState<Record<string, string>>({});
  const [cartoesNovos, setCartoesNovos] = useState<CartaoNovo[]>([]);
  const [formCartao, setFormCartao] = useState(formCartaoVazio);
  const [incorporarCartao, setIncorporarCartao] = useState(false);
  const [codigoCupom, setCodigoCupom] = useState("");
  const [cuponsAplicados, setCuponsAplicados] = useState<Cupom[]>([]);
  const [cuponsDisponiveis, setCuponsDisponiveis] = useState<Cupom[]>([]);
  const [frete, setFrete] = useState<number | null>(null);
  const [enviando, setEnviando] = useState(false);

  const enderecoExistente = usuarioAtual?.enderecos.find((e) => e.id === enderecoSelecionadoId);
  const temEndereco = Boolean(novoEndereco || enderecoExistente);
  const cepEntrega = novoEndereco ? novoEndereco.cep : enderecoExistente?.cep ?? "";
  const quantidadeTotal = obterQuantidadeTotal();

  // RF0034 - frete calculado pelo backend com base nos itens e no CEP de entrega
  useEffect(() => {
    if (!cepEntrega || quantidadeTotal === 0) {
      setFrete(null);
      return;
    }
    let ativo = true;
    api
      .get("/Frete", { params: { cep: cepEntrega, quantidade: quantidadeTotal } })
      .then(({ data }) => {
        if (ativo) setFrete(data.valor);
      })
      .catch((err) => {
        if (ativo) {
          setFrete(null);
          enqueueSnackbar(mensagemDeErro(err, "Não foi possível calcular o frete."), { variant: "error" });
        }
      });
    return () => {
      ativo = false;
    };
  }, [cepEntrega, quantidadeTotal]);

  // Cupons disponíveis para este cliente (troca do próprio cliente + promocionais)
  useEffect(() => {
    if (!usuarioAtual) return;
    api
      .get("/Cupons", { params: { clienteId: usuarioAtual.id } })
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      .then(({ data }) => setCuponsDisponiveis(data.map((dto: any) => paraCupom(dto))))
      .catch(() => setCuponsDisponiveis([]));
  }, [usuarioAtual?.id]);

  if (!usuarioAtual || !temEndereco) {
    return (
      <Box sx={{ padding: 3 }}>
        <Typography variant="h5" sx={{ marginBottom: 2 }}>Escolha um endereço de entrega primeiro.</Typography>
        <Button variant="contained" onClick={() => navigate("/checkout/endereco")}>Escolher endereço</Button>
      </Box>
    );
  }

  const subtotal = obterTotalCarrinho();
  const total = arredondar(subtotal + (frete ?? 0));
  const totalCupons = arredondar(cuponsAplicados.reduce((soma, c) => soma + c.valor, 0));
  const restante = Math.max(arredondar(total - totalCupons), 0);
  const trocaPrevista = Math.max(arredondar(totalCupons - total), 0);

  const opcoesCartao = [
    ...usuarioAtual.cartoes.map((c) => ({ id: c.id, rotulo: `${c.bandeira} •••• ${c.numero.slice(-4)}` })),
    ...cartoesNovos.map((c) => ({ id: c.id, rotulo: `${c.bandeira} •••• ${c.numero.slice(-4)} (novo)` })),
  ];
  const idsSelecionados = Object.keys(valores);
  const multiplos = idsSelecionados.length > 1;

  // Com um único cartão, ele paga todo o restante; com vários, cada valor é informado
  function valorDoCartao(id: string): number {
    return idsSelecionados.length === 1 ? restante : lerValor(valores[id]);
  }
  const totalAlocado = arredondar(idsSelecionados.reduce((soma, id) => soma + valorDoCartao(id), 0));
  const faltaAlocar = arredondar(restante - totalAlocado);

  function alternarCartao(id: string) {
    setValores((atual) => {
      if (id in atual) {
        const { [id]: _removido, ...resto } = atual;
        return resto;
      }
      return { ...atual, [id]: "" };
    });
  }

  function handleAdicionarCartaoNovo() {
    // RN0024 - número, nome impresso, bandeira e código de segurança
    if (Object.values(formCartao).some((v) => !v.trim())) {
      enqueueSnackbar("Preencha número, nome impresso, bandeira e código de segurança do cartão.", { variant: "warning" });
      return;
    }
    const id = `novo-${cartoesNovos.length + 1}`;
    setCartoesNovos([...cartoesNovos, { id, ...formCartao, incorporar: incorporarCartao }]);
    setValores((atual) => ({ ...atual, [id]: "" }));
    setFormCartao(formCartaoVazio);
    setIncorporarCartao(false);
    enqueueSnackbar("Cartão adicionado a esta compra.", { variant: "success" });
  }

  function handleAplicarCupom() {
    const codigo = codigoCupom.trim().toUpperCase();
    if (!codigo) return;

    if (cuponsAplicados.some((c) => c.codigo === codigo)) {
      enqueueSnackbar("Esse cupom já foi aplicado", { variant: "warning" });
      return;
    }
    const encontrado = cuponsDisponiveis.find((c) => c.codigo === codigo);
    if (!encontrado) {
      enqueueSnackbar("Cupom inválido ou já utilizado", { variant: "error" });
      return;
    }
    setCuponsAplicados([...cuponsAplicados, encontrado]);
    setCodigoCupom("");
    enqueueSnackbar(`Cupom ${encontrado.codigo} aplicado!`, { variant: "success" });
  }

  function removerCupom(codigo: string) {
    setCuponsAplicados(cuponsAplicados.filter((c) => c.codigo !== codigo));
  }

  async function handleFinalizar() {
    if (!usuarioAtual) return;
    if (frete === null) {
      enqueueSnackbar("Aguarde o cálculo do frete.", { variant: "warning" });
      return;
    }

    // Se os cupons cobrem a compra, nenhum cartão é enviado
    const cartoes =
      restante > 0
        ? idsSelecionados.map((id) => {
            const valor = valorDoCartao(id);
            if (id.startsWith("novo-")) {
              const novo = cartoesNovos.find((c) => c.id === id)!;
              return {
                novoCartao: {
                  numero: novo.numero,
                  nomeTitular: novo.nomeImpresso,
                  bandeira: novo.bandeira,
                  codigoSeguranca: novo.codigoSeguranca,
                  preferencial: false,
                },
                incorporarAoPerfil: novo.incorporar,
                valor,
              };
            }
            return { cartaoId: Number(id), valor };
          })
        : [];

    if (restante > 0 && cartoes.length === 0) {
      enqueueSnackbar("Selecione ao menos um cartão para o valor restante", { variant: "warning" });
      return;
    }

    const corpo = {
      clienteId: Number(usuarioAtual.id),
      itens: itens.map((i) => ({ livroId: i.livro.id, quantidade: i.quantidade })),
      ...(novoEndereco
        ? {
            novoEnderecoEntrega: {
              nome: novoEndereco.tag,
              tipoEndereco: "Entrega",
              tipoLogradouro: novoEndereco.tipoLogradouro,
              tipoDeResidencia: novoEndereco.tipoResidencia,
              logradouro: novoEndereco.logradouro,
              numero: novoEndereco.numero,
              complemento: novoEndereco.complemento,
              bairro: novoEndereco.bairro,
              cidade: novoEndereco.cidade,
              estado: novoEndereco.estado,
              cep: novoEndereco.cep,
              pais: novoEndereco.pais,
              observacao: novoEndereco.observacao,
            },
            incorporarEnderecoAoPerfil: incorporarEndereco,
          }
        : { enderecoEntregaId: Number(enderecoSelecionadoId) }),
      cartoes,
      codigosCupons: cuponsAplicados.map((c) => c.codigo),
    };

    setEnviando(true);
    try {
      const { data } = await api.post("/Pedidos", corpo);
      registrarPedido(data);
      navigate("/checkout/confirmacao");
      if (data.status === "REPROVADA") {
        // RN0038: compra reprovada; os itens continuam no carrinho para nova tentativa
        enqueueSnackbar("Pagamento reprovado pela operadora", { variant: "error" });
      } else {
        limparCarrinho();
        recarregarLivros(); // RN0028: o estoque baixou na aprovação
        enqueueSnackbar("Pedido realizado com sucesso!", { variant: "success" });
      }

      // Atualiza o perfil (endereço/cartão incorporados durante a compra)
      buscarCliente(usuarioAtual.id)
        .then((atualizado) => entrar(atualizado))
        .catch(() => undefined);
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err), { variant: "error" });
    } finally {
      setEnviando(false);
    }
  }

  const resumoEndereco = novoEndereco
    ? `${novoEndereco.tag} — ${novoEndereco.logradouro}, ${novoEndereco.numero} — ${novoEndereco.cidade} (novo endereço)`
    : `${enderecoExistente!.tag} — ${enderecoExistente!.logradouro}, ${enderecoExistente!.numero} — ${enderecoExistente!.cidade}`;

  return (
    <Box sx={{ padding: 3, maxWidth: 1000 }}>
      <Typography variant="h4" sx={{ marginBottom: 3 }}>Pagamento</Typography>

      <Grid container spacing={3}>
        {/* Coluna esquerda */}
        <Grid size={{ xs: 12, md: 7 }}>
          <Paper elevation={0} sx={{ padding: 2, border: "1px solid", borderColor: "divider", marginBottom: 2.5, display: "flex", gap: 1.5, alignItems: "flex-start" }}>
            <LocalShippingIcon color="action" sx={{ marginTop: 0.3 }} />
            <Box>
              <Typography variant="body2" color="text.secondary">Entregar em</Typography>
              <Typography variant="body1" data-testid="pagamento-endereco">{resumoEndereco}</Typography>
            </Box>
          </Paper>

          {/* Cupons */}
          <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2.5 }}>
            <Typography variant="subtitle1" sx={{ marginBottom: 1.5 }}>Cupons</Typography>
            <Box sx={{ display: "flex", gap: 1, marginBottom: 1 }}>
              <TextField
                label="Código do cupom"
                size="small"
                fullWidth
                value={codigoCupom}
                onChange={(e) => setCodigoCupom(e.target.value)}
                slotProps={{ htmlInput: { "data-testid": "input-codigo-cupom" } }}
              />
              <Button variant="outlined" onClick={handleAplicarCupom} data-testid="botao-aplicar-cupom">Aplicar</Button>
            </Box>
            {cuponsAplicados.map((cupom) => (
              <Box key={cupom.codigo} sx={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginTop: 1 }} data-testid={`cupom-aplicado-${cupom.codigo}`}>
                <Typography variant="body2">
                  <strong>{cupom.codigo}</strong> — R$ {cupom.valor.toFixed(2)} ({cupom.tipo})
                </Typography>
                <IconButton size="small" onClick={() => removerCupom(cupom.codigo)}>
                  <DeleteIcon fontSize="small" />
                </IconButton>
              </Box>
            ))}
            {trocaPrevista > 0 && (
              <Typography variant="body2" sx={{ marginTop: 1.5, color: "info.main" }} data-testid="aviso-cupom-troca">
                Os cupons superam a compra: será gerado um cupom de troca de R$ {trocaPrevista.toFixed(2)}.
              </Typography>
            )}
          </Paper>

          {/* Cartões */}
          <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider" }}>
            <Typography variant="subtitle1" sx={{ marginBottom: 1.5 }}>Cartões de crédito</Typography>

            {restante === 0 && (
              <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 1 }}>
                Os cupons cobrem o valor da compra: nenhum cartão é necessário.
              </Typography>
            )}

            {opcoesCartao.map((opcao) => {
              const marcado = opcao.id in valores;
              return (
                <Box key={opcao.id} sx={{ display: "flex", alignItems: "center", gap: 2, marginBottom: 1 }}>
                  <FormControlLabel
                    sx={{ flexGrow: 1, marginRight: 0 }}
                    control={<Checkbox checked={marcado} onChange={() => alternarCartao(opcao.id)} data-testid={`checkbox-cartao-${opcao.id}`} />}
                    label={opcao.rotulo}
                  />
                  {marcado && multiplos && (
                    <TextField
                      size="small"
                      label="Valor (R$)"
                      value={valores[opcao.id]}
                      onChange={(e) => setValores((atual) => ({ ...atual, [opcao.id]: e.target.value }))}
                      sx={{ width: 130 }}
                      slotProps={{ htmlInput: { inputMode: "decimal", "data-testid": `input-valor-cartao-${opcao.id}` } }}
                    />
                  )}
                  {marcado && !multiplos && (
                    <Typography variant="body2" sx={{ minWidth: 90, textAlign: "right", fontWeight: 600 }} data-testid={`valor-cartao-${opcao.id}`}>
                      R$ {restante.toFixed(2)}
                    </Typography>
                  )}
                </Box>
              );
            })}

            {multiplos && restante > 0 && (
              <Typography
                variant="body2"
                sx={{ marginTop: 1.5, fontWeight: 600, color: Math.abs(faltaAlocar) < 0.01 ? "success.main" : "warning.main" }}
                data-testid="aviso-alocacao"
              >
                {Math.abs(faltaAlocar) < 0.01
                  ? "✓ Valores fecham certinho"
                  : faltaAlocar > 0
                  ? `Falta alocar R$ ${faltaAlocar.toFixed(2)}`
                  : `Excedeu em R$ ${Math.abs(faltaAlocar).toFixed(2)}`}
              </Typography>
            )}

            <Box sx={{ display: "flex", flexDirection: "column", gap: 1, marginTop: 2, paddingTop: 1.5, borderTop: "1px solid", borderColor: "divider" }}>
              <Typography variant="body2" color="text.secondary">Adicionar novo cartão</Typography>
              <Grid container spacing={1}>
                <Grid size={6}>
                  <TextField label="Número" size="small" fullWidth value={formCartao.numero}
                    onChange={(e) => setFormCartao({ ...formCartao, numero: e.target.value })}
                    slotProps={{ htmlInput: { "data-testid": "input-novo-cartao-numero" } }} />
                </Grid>
                <Grid size={6}>
                  <TextField label="Nome impresso" size="small" fullWidth value={formCartao.nomeImpresso}
                    onChange={(e) => setFormCartao({ ...formCartao, nomeImpresso: e.target.value })}
                    slotProps={{ htmlInput: { "data-testid": "input-novo-cartao-nome" } }} />
                </Grid>
                <Grid size={6}>
                  <TextField label="Bandeira (Visa, Mastercard, Elo)" size="small" fullWidth value={formCartao.bandeira}
                    onChange={(e) => setFormCartao({ ...formCartao, bandeira: e.target.value })}
                    slotProps={{ htmlInput: { "data-testid": "input-novo-cartao-bandeira" } }} />
                </Grid>
                <Grid size={6}>
                  <TextField label="Código de segurança" size="small" fullWidth value={formCartao.codigoSeguranca}
                    onChange={(e) => setFormCartao({ ...formCartao, codigoSeguranca: e.target.value })}
                    slotProps={{ htmlInput: { "data-testid": "input-novo-cartao-cvv" } }} />
                </Grid>
              </Grid>
              <FormControlLabel
                control={<Checkbox checked={incorporarCartao} onChange={(e) => setIncorporarCartao(e.target.checked)} data-testid="checkbox-incorporar-cartao" />}
                label="Incorporar este cartão ao meu perfil"
              />
              <Button variant="outlined" size="small" onClick={handleAdicionarCartaoNovo} data-testid="botao-adicionar-cartao-novo">
                Adicionar cartão
              </Button>
            </Box>
          </Paper>
        </Grid>

        {/* Coluna direita: resumo */}
        <Grid size={{ xs: 12, md: 5 }}>
          <Box sx={{ position: "sticky", top: 24 }}>
            <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2 }}>
              <Typography variant="subtitle1" sx={{ marginBottom: 1.5 }}>Resumo do pedido</Typography>
              {itens.map((item) => (
                <Box key={item.livro.id} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.75 }}>
                  <Typography variant="body2" color="text.secondary">
                    {item.livro.titulo} × {item.quantidade}
                  </Typography>
                  <Typography variant="body2">R$ {(item.livro.preco * item.quantidade).toFixed(2)}</Typography>
                </Box>
              ))}
              <Divider sx={{ marginY: 1 }} />
              <Box sx={{ display: "flex", justifyContent: "space-between" }}>
                <Typography variant="body2" color="text.secondary">Subtotal</Typography>
                <Typography variant="body2" data-testid="resumo-subtotal">R$ {subtotal.toFixed(2)}</Typography>
              </Box>
              <Box sx={{ display: "flex", justifyContent: "space-between" }}>
                <Typography variant="body2" color="text.secondary">Frete</Typography>
                <Typography variant="body2" data-testid="resumo-frete">
                  {frete === null ? "calculando..." : `R$ ${frete.toFixed(2)}`}
                </Typography>
              </Box>
            </Paper>

            <Paper elevation={0} sx={{ padding: 2.5, backgroundColor: "primary.main", color: "white", marginBottom: 2 }}>
              <Box sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }}>
                <Typography variant="body2">Total</Typography>
                <Typography variant="body2" data-testid="resumo-total">R$ {total.toFixed(2)}</Typography>
              </Box>
              <Box sx={{ display: "flex", justifyContent: "space-between", marginBottom: 1.5 }}>
                <Typography variant="body2">Coberto por cupons</Typography>
                <Typography variant="body2" data-testid="resumo-cupons">R$ {totalCupons.toFixed(2)}</Typography>
              </Box>
              <Divider sx={{ borderColor: "rgba(255,255,255,0.2)", marginBottom: 1.5 }} />
              <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                <Typography variant="subtitle1">A pagar no cartão</Typography>
                <Typography variant="h5" sx={{ color: "secondary.main", fontFamily: '"Lora", serif', fontWeight: 700 }} data-testid="resumo-cartao">
                  R$ {restante.toFixed(2)}
                </Typography>
              </Box>
            </Paper>

            <Button
              variant="contained"
              color="secondary"
              fullWidth
              size="large"
              sx={{ color: "primary.main", fontWeight: 700 }}
              onClick={handleFinalizar}
              disabled={enviando || frete === null}
              data-testid="botao-confirmar-pedido"
            >
              Confirmar Pedido
            </Button>
          </Box>
        </Grid>
      </Grid>
    </Box>
  );
}