import { useState } from "react";
import { useSessao } from "../contexts/SessaoContext";
import { useCheckout, type NovoEnderecoCheckout } from "../contexts/CheckoutContext";
import { useNavigate } from "react-router-dom";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import RadioGroup from "@mui/material/RadioGroup";
import FormControlLabel from "@mui/material/FormControlLabel";
import Radio from "@mui/material/Radio";
import Checkbox from "@mui/material/Checkbox";
import Button from "@mui/material/Button";
import TextField from "@mui/material/TextField";
import Paper from "@mui/material/Paper";
import Chip from "@mui/material/Chip";
import Select from "@mui/material/Select";
import MenuItem from "@mui/material/MenuItem";
import FormControl from "@mui/material/FormControl";
import InputLabel from "@mui/material/InputLabel";
import AddIcon from "@mui/icons-material/Add";

const TIPOS_LOGRADOURO = ["Rua", "Avenida", "Travessa", "Alameda", "Praça", "Rodovia", "Estrada", "Viela", "Largo", "Parque", "Jardim", "Outros"];
const TIPOS_RESIDENCIA = ["Casa", "Apartamento", "Comercial", "Outros"];

const enderecoVazio: NovoEnderecoCheckout = {
  tag: "", tipoResidencia: "Casa", tipoLogradouro: "Rua", logradouro: "", numero: "",
  complemento: "", bairro: "", cep: "", cidade: "", estado: "", pais: "Brasil", observacao: "",
};

export default function SelecionarEndereco() {
  const { usuarioAtual } = useSessao();
  const { enderecoSelecionadoId, novoEndereco, selecionarEndereco, definirNovoEndereco } = useCheckout();
  const navigate = useNavigate();
  const { enqueueSnackbar } = useSnackbar();

  const [formulario, setFormulario] = useState<NovoEnderecoCheckout>(enderecoVazio);
  const [incorporar, setIncorporar] = useState(false);
  const [mostrarFormulario, setMostrarFormulario] = useState(false);

  if (!usuarioAtual) return null;

  // RF0035 - apenas endereços de entrega previamente cadastrados no perfil
  const enderecosEntrega = usuarioAtual.enderecos.filter((e) => e.tipoEndereco === "Entrega");

  function handleChange(e: React.ChangeEvent<HTMLInputElement>) {
    setFormulario({ ...formulario, [e.target.name]: e.target.value });
  }

  function handleUsarNovoEndereco() {
    // RN0023 - todos os campos são obrigatórios, exceto observações (e complemento)
    const obrigatorios: (keyof NovoEnderecoCheckout)[] = [
      "tag", "tipoResidencia", "tipoLogradouro", "logradouro", "numero",
      "bairro", "cep", "cidade", "estado", "pais",
    ];
    if (obrigatorios.some((campo) => !formulario[campo].trim())) {
      enqueueSnackbar(
        "Preencha todos os campos do endereço (apenas complemento e observações são opcionais).",
        { variant: "warning" }
      );
      return;
    }

    definirNovoEndereco(formulario, incorporar);
    setFormulario(enderecoVazio);
    setIncorporar(false);
    setMostrarFormulario(false);
    enqueueSnackbar("Novo endereço selecionado para esta compra.", { variant: "success" });
  }

  function handleContinuar() {
    if (!enderecoSelecionadoId && !novoEndereco) {
      enqueueSnackbar("Selecione um endereço de entrega", { variant: "warning" });
      return;
    }
    navigate("/checkout/pagamento");
  }

  const valorRadio = novoEndereco ? "novo" : enderecoSelecionadoId ?? "";

  return (
    <Box sx={{ padding: 3, maxWidth: 560 }}>
      <Typography variant="h4" sx={{ marginBottom: 1 }}>Endereço de entrega</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 3 }}>
        Escolha onde você quer receber seu pedido
      </Typography>

      <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2 }}>
        <RadioGroup
          value={valorRadio}
          onChange={(e) => {
            if (e.target.value !== "novo") selecionarEndereco(e.target.value);
          }}
        >
          {enderecosEntrega.map((endereco) => (
            <Box key={endereco.id} sx={{ marginBottom: 1 }}>
              <FormControlLabel
                value={endereco.id}
                control={<Radio data-testid={`radio-endereco-${endereco.id}`} />}
                label={
                  <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                    <Chip label={endereco.tag} size="small" sx={{ backgroundColor: "secondary.main", color: "primary.main", fontWeight: 600 }} />
                    <Typography variant="body2">
                      {endereco.logradouro}, {endereco.numero} — {endereco.cidade} (CEP {endereco.cep})
                    </Typography>
                  </Box>
                }
              />
            </Box>
          ))}

          {novoEndereco && (
            <FormControlLabel
              value="novo"
              control={<Radio data-testid="radio-endereco-novo" />}
              label={
                <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                  <Chip label={novoEndereco.tag} size="small" color="primary" />
                  <Typography variant="body2">
                    {novoEndereco.logradouro}, {novoEndereco.numero} — {novoEndereco.cidade} (CEP {novoEndereco.cep}) · novo endereço
                  </Typography>
                </Box>
              }
            />
          )}
        </RadioGroup>
      </Paper>

      {mostrarFormulario ? (
        <Paper elevation={0} sx={{ padding: 2.5, border: "1px solid", borderColor: "divider", marginBottom: 2 }}>
          <Typography variant="subtitle1" sx={{ marginBottom: 1.5 }}>Novo endereço de entrega</Typography>
          <Box sx={{ display: "flex", flexDirection: "column", gap: 1.5 }}>
            <TextField label="Nome do endereço (ex: Casa, Trabalho)" name="tag" size="small" value={formulario.tag} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-tag" } }} />

            <FormControl size="small" fullWidth>
              <InputLabel id="tipo-residencia-checkout">Tipo de residência</InputLabel>
              <Select
                labelId="tipo-residencia-checkout"
                label="Tipo de residência"
                value={formulario.tipoResidencia}
                onChange={(e) => setFormulario({ ...formulario, tipoResidencia: e.target.value })}
                data-testid="select-novo-endereco-tipo-residencia"
              >
                {TIPOS_RESIDENCIA.map((t) => <MenuItem key={t} value={t}>{t}</MenuItem>)}
              </Select>
            </FormControl>

            <FormControl size="small" fullWidth>
              <InputLabel id="tipo-logradouro-checkout">Tipo de logradouro</InputLabel>
              <Select
                labelId="tipo-logradouro-checkout"
                label="Tipo de logradouro"
                value={formulario.tipoLogradouro}
                onChange={(e) => setFormulario({ ...formulario, tipoLogradouro: e.target.value })}
                data-testid="select-novo-endereco-tipo-logradouro"
              >
                {TIPOS_LOGRADOURO.map((t) => <MenuItem key={t} value={t}>{t}</MenuItem>)}
              </Select>
            </FormControl>

            <TextField label="Logradouro" name="logradouro" size="small" value={formulario.logradouro} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-logradouro" } }} />
            <TextField label="Número" name="numero" size="small" value={formulario.numero} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-numero" } }} />
            <TextField label="Complemento (opcional)" name="complemento" size="small" value={formulario.complemento} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-complemento" } }} />
            <TextField label="Bairro" name="bairro" size="small" value={formulario.bairro} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-bairro" } }} />
            <TextField label="CEP (8 dígitos)" name="cep" size="small" value={formulario.cep} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-cep" } }} />
            <TextField label="Cidade" name="cidade" size="small" value={formulario.cidade} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-cidade" } }} />
            <TextField label="Estado" name="estado" size="small" value={formulario.estado} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-estado" } }} />
            <TextField label="País" name="pais" size="small" value={formulario.pais} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-pais" } }} />
            <TextField label="Observações (opcional)" name="observacao" size="small" value={formulario.observacao} onChange={handleChange}
              slotProps={{ htmlInput: { "data-testid": "input-novo-endereco-observacao" } }} />

            <FormControlLabel
              control={<Checkbox checked={incorporar} onChange={(e) => setIncorporar(e.target.checked)} data-testid="checkbox-incorporar-endereco" />}
              label="Incorporar este endereço ao meu perfil"
            />

            <Box sx={{ display: "flex", gap: 1 }}>
              <Button variant="contained" size="small" onClick={handleUsarNovoEndereco} data-testid="botao-usar-novo-endereco">
                Usar este endereço
              </Button>
              <Button size="small" onClick={() => setMostrarFormulario(false)}>Cancelar</Button>
            </Box>
          </Box>
        </Paper>
      ) : (
        <Button
          variant="outlined"
          size="small"
          startIcon={<AddIcon />}
          sx={{ marginBottom: 3 }}
          onClick={() => setMostrarFormulario(true)}
          data-testid="botao-novo-endereco"
        >
          Cadastrar novo endereço
        </Button>
      )}

      <Button variant="contained" fullWidth size="large" onClick={handleContinuar} data-testid="botao-continuar-pagamento">
        Continuar para pagamento
      </Button>
    </Box>
  );
}