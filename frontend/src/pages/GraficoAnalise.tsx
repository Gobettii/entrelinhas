import { useEffect, useState } from "react";
import {
  LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer,
} from "recharts";
import { api, mensagemDeErro } from "../services/api";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import TextField from "@mui/material/TextField";
import Button from "@mui/material/Button";
import Paper from "@mui/material/Paper";
import Alert from "@mui/material/Alert";
import FormControlLabel from "@mui/material/FormControlLabel";
import Checkbox from "@mui/material/Checkbox";
import Table from "@mui/material/Table";
import TableBody from "@mui/material/TableBody";
import TableCell from "@mui/material/TableCell";
import TableContainer from "@mui/material/TableContainer";
import TableHead from "@mui/material/TableHead";
import TableRow from "@mui/material/TableRow";

interface Analise {
  inicio: string; // yyyy-MM-dd
  fim: string;    // yyyy-MM-dd
  meses: string[]; // yyyy-MM
  series: { categoria: string; valores: number[] }[];
}

const MAXIMO_MESES = 24; // RN0072

// Paleta com contraste suficiente entre linhas vizinhas
const CORES = ["#111c3a", "#c0392b", "#1f7a4d", "#b5862c", "#6a3fa0", "#1f6fb2", "#8a5a00", "#c2185b"];

const NOMES_MESES = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

// RNF0044: valores em reais no formato brasileiro
const formatoReal = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
function formatarReal(valor: number) {
  return formatoReal.format(valor);
}

// "2026-01" -> "jan/2026"
function formatarMes(mes: string) {
  const [ano, numero] = mes.split("-");
  return `${NOMES_MESES[Number(numero) - 1]}/${ano}`;
}

// "2026-01-15" -> "15/01/2026"
function formatarData(data: string) {
  const [ano, mes, dia] = data.split("-");
  return `${dia}/${mes}/${ano}`;
}

// Do dia 1 de 11 meses atrás até hoje (12 meses), no formato yyyy-MM-dd
function periodoPadrao() {
  const hoje = new Date();
  const inicio = new Date(hoje.getFullYear(), hoje.getMonth() - 11, 1);
  const paraTexto = (d: Date) =>
    `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
  return { inicio: paraTexto(inicio), fim: paraTexto(hoje) };
}

// Categorias criadas pelos testes Cypress: não aparecem na tela (a API continua aceitando)
// "Cypress Análise": cenários 5 e 6 da análise | "Teste": livros dos testes do ciclo de venda
const CATEGORIAS_TESTE_CYPRESS = ["Cypress Análise", "Teste"];

// Meses do calendário que o período toca (RN0072); datas em yyyy-MM-dd
function mesesEntre(inicio: string, fim: string) {
  const [ai, mi] = inicio.split("-").map(Number);
  const [af, mf] = fim.split("-").map(Number);
  return af * 12 + mf - (ai * 12 + mi) + 1;
}

// RF0056 / RN0072 / RF0057: as mesmas regras da API, conferidas antes de consultar
function validar(inicio: string, fim: string, categorias: string[]): string | null {
  if (!inicio) return "Informe a data de início.";
  if (!fim) return "Informe a data de fim.";
  if (fim < inicio) return "A data de fim não pode ser anterior à data de início.";
  const meses = mesesEntre(inicio, fim);
  if (meses > MAXIMO_MESES) {
    return `O período deve ter de 1 a ${MAXIMO_MESES} meses. O período informado tem ${meses} meses.`;
  }
  if (categorias.length === 0) return "Selecione ao menos uma categoria.";
  return null;
}

// RF0055 / RF0057 / RNF0043: histórico de vendas por categoria, só compras ENTREGUE
export default function GraficoAnalise() {
  const padrao = periodoPadrao();
  const [inicio, setInicio] = useState(padrao.inicio);
  const [fim, setFim] = useState(padrao.fim);
  const [categorias, setCategorias] = useState<string[]>([]);
  const [selecionadas, setSelecionadas] = useState<string[]>([]);
  const [analise, setAnalise] = useState<Analise | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [consultando, setConsultando] = useState(false);
  const [tempoMs, setTempoMs] = useState<number | null>(null);

  useEffect(() => {
    api.get("/categorias")
      .then(({ data }) => setCategorias((data as string[]).filter((c) => !CATEGORIAS_TESTE_CYPRESS.includes(c))))
      .catch((err) => setErro(mensagemDeErro(err, "Não foi possível carregar as categorias.")));
  }, []);

  function alternarCategoria(categoria: string) {
    setSelecionadas((atual) =>
      atual.includes(categoria) ? atual.filter((c) => c !== categoria) : [...atual, categoria]
    );
  }

  async function handleConsultar() {
    const problema = validar(inicio, fim, selecionadas);
    if (problema) {
      setErro(problema);
      setAnalise(null);
      return;
    }

    setErro(null);
    setConsultando(true);
    const parametros = new URLSearchParams({ inicio, fim });
    selecionadas.forEach((c) => parametros.append("categorias", c));
    const comeco = performance.now();
    try {
      const { data } = await api.get(`/analise/vendas?${parametros.toString()}`);
      setTempoMs(Math.round(performance.now() - comeco)); // RNF0011: tempo visto pelo usuário
      setAnalise(data);
    } catch (err) {
      setErro(mensagemDeErro(err));
      setAnalise(null);
    } finally {
      setConsultando(false);
    }
  }

  // Formato do Recharts: um objeto por mês com uma chave por categoria
  const dadosGrafico = analise
    ? analise.meses.map((mes, i) => {
        const ponto: Record<string, string | number> = { mes: formatarMes(mes) };
        analise.series.forEach((s) => { ponto[s.categoria] = s.valores[i]; });
        return ponto;
      })
    : [];

  return (
    <Box sx={{ padding: 3, maxWidth: 1100 }}>
      <Typography variant="h4" sx={{ marginBottom: 0.5 }}>Análise de vendas por categoria</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 3 }}>
        Valor total vendido por mês (itens de compras ENTREGUE, sem frete), pela data da compra.
      </Typography>

      <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 3 }}>
        <Box sx={{ display: "flex", gap: 2, flexWrap: "wrap", marginBottom: 2 }}>
          <TextField
            label="Início"
            type="date"
            size="small"
            value={inicio}
            onChange={(e) => setInicio(e.target.value)}
            slotProps={{ inputLabel: { shrink: true }, htmlInput: { "data-testid": "input-analise-inicio" } }}
          />
          <TextField
            label="Fim"
            type="date"
            size="small"
            value={fim}
            onChange={(e) => setFim(e.target.value)}
            slotProps={{ inputLabel: { shrink: true }, htmlInput: { "data-testid": "input-analise-fim" } }}
          />
        </Box>

        <Typography variant="subtitle2" sx={{ marginBottom: 0.5 }}>Categorias</Typography>
        <Box sx={{ display: "flex", flexWrap: "wrap", columnGap: 1, marginBottom: 2 }} data-testid="lista-categorias">
          {categorias.map((categoria) => (
            <FormControlLabel
              key={categoria}
              label={categoria}
              control={
                <Checkbox
                  size="small"
                  checked={selecionadas.includes(categoria)}
                  onChange={() => alternarCategoria(categoria)}
                  slotProps={{ input: { "data-testid": `checkbox-categoria-${categoria}` } as object }}
                />
              }
            />
          ))}
        </Box>

        <Button variant="contained" onClick={handleConsultar} disabled={consultando} data-testid="botao-consultar-analise">
          Consultar
        </Button>
      </Paper>

      {erro && (
        <Alert severity="warning" sx={{ marginBottom: 3 }} data-testid="erro-analise">{erro}</Alert>
      )}

      {analise && (
        <>
          <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", flexWrap: "wrap", gap: 1 }}>
            <Typography variant="subtitle1">
              {formatarData(analise.inicio)} a {formatarData(analise.fim)}
            </Typography>
            {tempoMs !== null && (
              <Typography variant="caption" color="text.secondary" data-testid="tempo-consulta" data-ms={tempoMs}>
                Consulta em {tempoMs} ms
              </Typography>
            )}
          </Box>

          {/* RNF0043 a RNF0046: linhas por categoria, eixo em R$, legenda e tooltip */}
          <Paper elevation={0} sx={{ padding: 2, border: "1px solid", borderColor: "divider", marginY: 2 }} data-testid="grafico-analise">
            <Box sx={{ width: "100%", height: 380 }}>
              <ResponsiveContainer>
                <LineChart data={dadosGrafico} margin={{ top: 10, right: 24, left: 24, bottom: 0 }}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="mes" interval="preserveStartEnd" />
                  <YAxis tickFormatter={(v) => formatarReal(Number(v))} width={100} />
                  <Tooltip formatter={(valor) => formatarReal(Number(valor ?? 0))} />
                  <Legend verticalAlign="bottom" />
                  {analise.series.map((s, i) => (
                    <Line
                      key={s.categoria}
                      type="linear"
                      dataKey={s.categoria}
                      stroke={CORES[i % CORES.length]}
                      strokeWidth={2}
                      dot={{ r: 3 }}
                      isAnimationActive={false}
                    />
                  ))}
                </LineChart>
              </ResponsiveContainer>
            </Box>
          </Paper>

          {/* Os mesmos valores do gráfico, em tabela */}
          <TableContainer component={Paper} elevation={0} sx={{ border: "1px solid", borderColor: "divider" }}>
            <Table size="small" data-testid="tabela-analise">
              <TableHead>
                <TableRow sx={{ backgroundColor: "grey.100" }}>
                  <TableCell>Mês</TableCell>
                  {analise.series.map((s) => (
                    <TableCell key={s.categoria} align="right" data-testid={`coluna-${s.categoria}`}>{s.categoria}</TableCell>
                  ))}
                </TableRow>
              </TableHead>
              <TableBody>
                {analise.meses.map((mes, i) => (
                  <TableRow key={mes} data-testid={`linha-mes-${mes}`}>
                    <TableCell>{formatarMes(mes)}</TableCell>
                    {analise.series.map((s) => (
                      <TableCell
                        key={s.categoria}
                        align="right"
                        sx={{ fontVariantNumeric: "tabular-nums" }}
                        data-testid={`valor-${s.categoria}-${mes}`}
                        data-valor={s.valores[i]}
                      >
                        {formatarReal(s.valores[i])}
                      </TableCell>
                    ))}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </>
      )}
    </Box>
  );
}
