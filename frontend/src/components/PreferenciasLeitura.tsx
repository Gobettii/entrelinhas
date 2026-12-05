import { useEffect, useState } from "react";
import { useSnackbar } from "notistack";
import Alert from "@mui/material/Alert";
import Autocomplete from "@mui/material/Autocomplete";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import Paper from "@mui/material/Paper";
import TextField from "@mui/material/TextField";
import Typography from "@mui/material/Typography";
import AddIcon from "@mui/icons-material/Add";
import CancelIcon from "@mui/icons-material/Cancel";
import {
  adicionarPreferencia,
  erroDePreferencia,
  listarOpcoesPreferencia,
  listarPreferencias,
  removerPreferencia,
} from "../services/preferencias";
import { LIMITE_PREFERENCIAS_POR_TIPO, type OpcoesPreferencia, type Preferencia, type TipoPreferencia } from "../types/Preferencia";

// RNF0044 (IA), critério (e): preferências de leitura marcadas no perfil (origem Perfil)
export default function PreferenciasLeitura({ clienteId }: { clienteId: number }) {
  const { enqueueSnackbar } = useSnackbar();
  const [preferencias, setPreferencias] = useState<Preferencia[]>([]);
  const [opcoes, setOpcoes] = useState<OpcoesPreferencia>({ categorias: [], autores: [] });
  const [carregando, setCarregando] = useState(true);
  const [ocupado, setOcupado] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [autorEscolhido, setAutorEscolhido] = useState<string | null>(null);

  useEffect(() => {
    let ativo = true;
    Promise.all([listarPreferencias(clienteId), listarOpcoesPreferencia()])
      .then(([salvas, disponiveis]) => {
        if (!ativo) return;
        setPreferencias(salvas);
        setOpcoes(disponiveis);
      })
      .catch((err) => { if (ativo) setErro(erroDePreferencia(err, "Não foi possível carregar suas preferências.")); })
      .finally(() => { if (ativo) setCarregando(false); });
    return () => { ativo = false; };
  }, [clienteId]);

  const categorias = preferencias.filter((p) => p.tipo === "Categoria");
  const autores = preferencias.filter((p) => p.tipo === "Autor");
  const limiteCategorias = categorias.length >= LIMITE_PREFERENCIAS_POR_TIPO;
  const limiteAutores = autores.length >= LIMITE_PREFERENCIAS_POR_TIPO;
  const autoresDisponiveis = opcoes.autores.filter((a) => !autores.some((p) => p.valor === a));

  async function adicionar(tipo: TipoPreferencia, valor: string): Promise<boolean> {
    setOcupado(true);
    setErro(null);
    try {
      const salva = await adicionarPreferencia(clienteId, { tipo, valor, origem: "Perfil" });
      setPreferencias((atuais) => (atuais.some((p) => p.id === salva.id) ? atuais : [...atuais, salva]));
      enqueueSnackbar(`"${salva.valor}" salvo nas suas preferências.`, { variant: "success" });
      return true;
    } catch (err) {
      setErro(erroDePreferencia(err, "Não foi possível salvar a preferência."));
      return false;
    } finally {
      setOcupado(false);
    }
  }

  async function remover(preferencia: Preferencia) {
    setOcupado(true);
    setErro(null);
    try {
      await removerPreferencia(clienteId, preferencia.id);
      setPreferencias((atuais) => atuais.filter((p) => p.id !== preferencia.id));
      enqueueSnackbar(`"${preferencia.valor}" removido das suas preferências.`, { variant: "success" });
    } catch (err) {
      setErro(erroDePreferencia(err, "Não foi possível remover a preferência."));
    } finally {
      setOcupado(false);
    }
  }

  function alternarCategoria(categoria: string) {
    const salva = categorias.find((p) => p.valor === categoria);
    if (salva) remover(salva);
    else adicionar("Categoria", categoria);
  }

  async function adicionarAutor() {
    if (!autorEscolhido) return;
    if (await adicionar("Autor", autorEscolhido)) setAutorEscolhido(null);
  }

  return (
    <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginTop: 3 }} data-testid="preferencias-secao">
      <Typography variant="h6" sx={{ marginBottom: 0.5 }}>Minhas preferências de leitura</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 2 }}>
        O assistente de leitura usa essas preferências para indicar livros para você.
      </Typography>

      {erro && (
        <Alert severity="error" onClose={() => setErro(null)} sx={{ marginBottom: 2 }} data-testid="preferencia-erro">
          {erro}
        </Alert>
      )}

      {carregando ? (
        <Typography variant="body2" color="text.secondary">Carregando preferências...</Typography>
      ) : (
        <>
          <Box sx={{ display: "flex", alignItems: "baseline", gap: 1, marginBottom: 1 }}>
            <Typography variant="subtitle1">Categorias</Typography>
            <Typography variant="body2" color="text.secondary" data-testid="preferencia-contagem-categorias">
              {categorias.length}/{LIMITE_PREFERENCIAS_POR_TIPO}
            </Typography>
          </Box>
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 1 }}>
            {opcoes.categorias.map((categoria) => {
              const marcada = categorias.some((p) => p.valor === categoria);
              return (
                <Chip
                  key={categoria}
                  label={categoria}
                  color={marcada ? "primary" : "default"}
                  variant={marcada ? "filled" : "outlined"}
                  onClick={() => alternarCategoria(categoria)}
                  disabled={ocupado || (!marcada && limiteCategorias)}
                  aria-pressed={marcada}
                  aria-label={marcada ? `Remover ${categoria} das preferências` : `Adicionar ${categoria} às preferências`}
                  data-testid="preferencia-categoria-chip"
                />
              );
            })}
          </Box>
          {limiteCategorias && (
            <Typography variant="caption" color="text.secondary" sx={{ display: "block", marginTop: 1 }}>
              Você atingiu o limite de {LIMITE_PREFERENCIAS_POR_TIPO} categorias. Desmarque uma para escolher outra.
            </Typography>
          )}

          <Box sx={{ display: "flex", alignItems: "baseline", gap: 1, marginTop: 3, marginBottom: 1 }}>
            <Typography variant="subtitle1">Autores</Typography>
            <Typography variant="body2" color="text.secondary" data-testid="preferencia-contagem-autores">
              {autores.length}/{LIMITE_PREFERENCIAS_POR_TIPO}
            </Typography>
          </Box>
          <Box sx={{ display: "flex", gap: 1, alignItems: "center", maxWidth: 520 }}>
            <Autocomplete
              fullWidth
              size="small"
              options={autoresDisponiveis}
              value={autorEscolhido}
              onChange={(_, valor) => setAutorEscolhido(valor)}
              disabled={ocupado || limiteAutores}
              noOptionsText="Nenhum autor encontrado no catálogo"
              renderInput={(params) => (
                <TextField
                  {...params}
                  label="Buscar autor"
                  slotProps={{
                    ...params.slotProps,
                    htmlInput: { ...params.slotProps.htmlInput, "data-testid": "preferencia-autor-input" },
                  }}
                />
              )}
            />
            <Button
              variant="outlined"
              startIcon={<AddIcon />}
              onClick={adicionarAutor}
              disabled={!autorEscolhido || ocupado || limiteAutores}
              aria-label="Adicionar autor às preferências"
              data-testid="preferencia-autor-adicionar"
            >
              Adicionar
            </Button>
          </Box>
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 1, marginTop: 1.5 }}>
            {autores.map((p) => (
              <Chip
                key={p.id}
                label={p.valor}
                onDelete={ocupado ? undefined : () => remover(p)}
                deleteIcon={<CancelIcon aria-label={`Remover ${p.valor} das preferências`} data-testid="preferencia-remover" />}
                data-testid="preferencia-autor-chip"
              />
            ))}
          </Box>
          {limiteAutores && (
            <Typography variant="caption" color="text.secondary" sx={{ display: "block", marginTop: 1 }}>
              Você atingiu o limite de {LIMITE_PREFERENCIAS_POR_TIPO} autores. Remova um para adicionar outro.
            </Typography>
          )}
        </>
      )}
    </Paper>
  );
}
