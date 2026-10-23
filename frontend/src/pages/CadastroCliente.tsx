import { type Cliente } from "../types/Cliente";
import type { Endereco } from "../types/Endereco";
import type { Cartao } from "../types/Cartao";
import { useState, useEffect } from "react";
import Box from "@mui/material/Box";
import Grid from "@mui/material/Grid";
import TextField from "@mui/material/TextField";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import Divider from "@mui/material/Divider";
import IconButton from "@mui/material/IconButton";
import Paper from "@mui/material/Paper";
import Select, { type SelectChangeEvent } from "@mui/material/Select";
import MenuItem from "@mui/material/MenuItem";
import FormControl from "@mui/material/FormControl";
import InputLabel from "@mui/material/InputLabel";
import Checkbox from "@mui/material/Checkbox";
import FormControlLabel from "@mui/material/FormControlLabel";
import DeleteIcon from "@mui/icons-material/Delete";
import AddIcon from "@mui/icons-material/Add";
import PersonAddIcon from "@mui/icons-material/PersonAdd";
import CreditCardIcon from "@mui/icons-material/CreditCard";
import { useSnackbar } from "notistack";
import { useParams, useNavigate } from "react-router-dom";
import { useClientes } from "../contexts/ClientesContext";
import { useSessao } from "../contexts/SessaoContext";

const clienteVazio: Cliente = {
  id: "", nome: "", email: "", telefone: "", cpf: "", senha: "", ativo: true, admin: false,
  genero: "Masculino", dataNascimento: "",
  enderecos: [], cartoes: [],
};

const enderecoVazio: Omit<Endereco, "id"> = {
  tag: "", logradouro: "", numero: "", bairro: "", cidade: "", estado: "", cep: "",
  tipoEndereco: "Cobranca", tipoLogradouro: "Rua", tipoResidencia: "Casa",
  complemento: "", observacao: "",
};

const cartaoVazio: Omit<Cartao, "id"> = {
  numero: "", nomeImpresso: "", bandeira: "", codigoSeguranca: "",
  dataValidade: "", preferencial: false,
};

export default function CadastroCliente() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { enqueueSnackbar } = useSnackbar();
  const { clientes, cadastrarCliente, atualizarCliente } = useClientes();
  const { usuarioAtual, entrar } = useSessao();
  const editando = Boolean(id);

  const [cliente, setCliente] = useState<Cliente>(clienteVazio);
  const [enderecos, setEnderecos] = useState<Endereco[]>([]);
  const [cartoes, setCartoes] = useState<Cartao[]>([]);

  // Cadastro novo: começa vazio uma única vez (recarregar a lista de clientes não pode apagar o que já foi digitado)
  useEffect(() => {
    if (id) return;
    setCliente(clienteVazio);
    setEnderecos([]);
    setCartoes([]);
  }, [id]);

  // Edição: preenche com o cliente assim que a lista estiver carregada
  useEffect(() => {
    if (!id) return;
    const encontrado = clientes.find((c) => c.id === id);
    setCliente(encontrado || clienteVazio);
    setEnderecos(encontrado ? encontrado.enderecos : []);
    setCartoes(encontrado ? encontrado.cartoes : []);
  }, [id, clientes]);

  function handleChange(e: React.ChangeEvent<HTMLInputElement>) {
    setCliente({ ...cliente, [e.target.name]: e.target.value });
  }

  function handleChangeSelect(e: SelectChangeEvent) {
    setCliente({ ...cliente, [e.target.name]: e.target.value });
  }

  function handleChangeEndereco(index: number, campo: keyof Omit<Endereco, "id">, valor: string) {
    setEnderecos(enderecos.map((end, i) => (i === index ? { ...end, [campo]: valor } : end)));
  }

  function handleAdicionarEndereco() {
    setEnderecos([...enderecos, { id: `e${Date.now()}`, ...enderecoVazio }]);
  }

  function handleRemoverEndereco(index: number) {
    setEnderecos(enderecos.filter((_, i) => i !== index));
  }

  function handleChangeCartao(index: number, campo: keyof Omit<Cartao, "id">, valor: string | boolean) {
    setCartoes(cartoes.map((cart, i) => (i === index ? { ...cart, [campo]: valor } : cart)));
  }

  function handleAdicionarCartao() {
    setCartoes([...cartoes, { id: `c${Date.now()}`, ...cartaoVazio }]);
  }

  function handleRemoverCartao(index: number) {
    setCartoes(cartoes.filter((_, i) => i !== index));
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();

    if (enderecos.length === 0) {
      enqueueSnackbar("Cadastre ao menos um endereço para continuar", { variant: "warning" });
      return;
    }

    const enderecoIncompleto = enderecos.some(
      (end) => !end.tag.trim() || !end.logradouro.trim() || !end.cep.trim()
    );
    if (enderecoIncompleto) {
      enqueueSnackbar("Preencha tag, logradouro e CEP de todos os endereços", { variant: "warning" });
      return;
    }

    const temCobranca = enderecos.some((end) => end.tipoEndereco === "Cobranca");
    const temEntrega = enderecos.some((end) => end.tipoEndereco === "Entrega");
    if (!temCobranca || !temEntrega) {
      enqueueSnackbar("É necessário ao menos um endereço de Cobrança e um de Entrega", { variant: "warning" });
      return;
    }

    const cartaoIncompleto = cartoes.some(
      (cart) =>
        !cart.numero.trim() ||
        !cart.nomeImpresso.trim() ||
        !cart.bandeira.trim() ||
        !cart.codigoSeguranca.trim() ||
        !cart.dataValidade.trim()
    );
    if (cartaoIncompleto) {
      enqueueSnackbar("Preencha todos os dados dos cartões cadastrados", { variant: "warning" });
      return;
    }

    const cartoesPreferenciais = cartoes.filter((c) => c.preferencial).length;
    if (cartoesPreferenciais > 1) {
      enqueueSnackbar("Apenas um cartão pode ser marcado como preferencial", { variant: "warning" });
      return;
    }

    const clienteAtualizado: Cliente = { ...cliente, enderecos, cartoes };

    try {
      if (editando) {
        await atualizarCliente(clienteAtualizado);
        if (usuarioAtual?.id === clienteAtualizado.id) {
          entrar(clienteAtualizado);
        }
        enqueueSnackbar("Cliente alterado com sucesso!", { variant: "success" });
        navigate(usuarioAtual?.id === clienteAtualizado.id ? "/perfil" : "/clientes");
      } else {
        const novoCliente = await cadastrarCliente(clienteAtualizado);
        entrar(novoCliente);
        enqueueSnackbar("Cadastro realizado! Você já está logado.", { variant: "success" });
        navigate("/");
      }
    } catch (error) {
      const mensagem = error instanceof Error ? error.message : "Erro ao processar a solicitação.";
      enqueueSnackbar(mensagem, { variant: "error" });
    }
  }

  return (
    <Box sx={{ display: "flex", justifyContent: "center", padding: { xs: 2, md: 5 } }}>
      <Paper
        elevation={0}
        sx={{ width: "100%", maxWidth: 620, padding: { xs: 3, md: 5 }, border: "1px solid", borderColor: "divider" }}
      >
        <Box sx={{ display: "flex", alignItems: "center", gap: 1.5, marginBottom: 0.5 }}>
          <PersonAddIcon color="primary" />
          <Typography variant="h4">{editando ? "Editar Cliente" : "Criar Conta"}</Typography>
        </Box>
        <Typography variant="body2" color="text.secondary" sx={{ marginBottom: 3 }}>
          {editando ? "Atualize seus dados, endereços e cartões." : "Preencha seus dados para começar a comprar na Entrelinhas."}
        </Typography>

        <Box component="form" onSubmit={handleSubmit} sx={{ display: "flex", flexDirection: "column", gap: 2.5 }} data-testid="form-cadastro-cliente">
          <Grid container spacing={2}>
            <Grid size={12}>
              <TextField
                label="Nome" name="nome" fullWidth value={cliente.nome} onChange={handleChange}
                slotProps={{ htmlInput: { "data-testid": "input-nome" } }}
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="E-mail" name="email" fullWidth value={cliente.email} onChange={handleChange}
                slotProps={{ htmlInput: { "data-testid": "input-email" } }}
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="Telefone" name="telefone" fullWidth value={cliente.telefone} onChange={handleChange}
                slotProps={{ htmlInput: { "data-testid": "input-telefone" } }}
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="CPF" name="cpf" fullWidth value={cliente.cpf} onChange={handleChange}
                slotProps={{ htmlInput: { "data-testid": "input-cpf" } }}
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="Senha" name="senha" type="password" fullWidth value={cliente.senha} onChange={handleChange}
                slotProps={{ htmlInput: { "data-testid": "input-senha" } }}
              />
            </Grid>

            <Grid size={{ xs: 12, sm: 6 }}>
              <FormControl fullWidth>
                <InputLabel id="genero-label">Gênero</InputLabel>
                <Select
                  labelId="genero-label"
                  label="Gênero"
                  name="genero"
                  value={cliente.genero}
                  onChange={handleChangeSelect}
                  data-testid="select-genero"
                >
                  <MenuItem value="Masculino">Masculino</MenuItem>
                  <MenuItem value="Feminino">Feminino</MenuItem>
                  <MenuItem value="Outro">Outro</MenuItem>
                </Select>
              </FormControl>
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                label="Data de nascimento"
                name="dataNascimento"
                type="date"
                fullWidth
                slotProps={{ inputLabel: { shrink: true }, htmlInput: { "data-testid": "input-data-nascimento" } }}
                value={cliente.dataNascimento}
                onChange={handleChange}
              />
            </Grid>
          </Grid>

          <Divider />

          {/* Endereços */}
          <Box>
            <Typography variant="subtitle1">
              Endereços{" "}
              <Typography component="span" variant="body2" color="text.secondary">
                (ao menos um de Cobrança e um de Entrega)
              </Typography>
            </Typography>

            <Box sx={{ display: "flex", flexDirection: "column", gap: 2, marginTop: 2 }}>
              {enderecos.map((endereco, index) => (
                <Paper
                  key={endereco.id}
                  variant="outlined"
                  sx={{ padding: 2, borderRadius: 2, borderColor: "divider" }}
                  data-testid={`card-endereco-${index}`}
                >
                  <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 1.5 }}>
                    <Typography variant="body2" sx={{ fontWeight: 600, color: "primary.main" }}>
                      Endereço {index + 1}
                    </Typography>
                    <IconButton
                      size="small" type="button" onClick={() => handleRemoverEndereco(index)}
                      data-testid={`botao-remover-endereco-${index}`}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </Box>

                  <Grid container spacing={1.5}>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <TextField
                        label="Tag (ex: Casa, Trabalho)" size="small" fullWidth value={endereco.tag}
                        onChange={(e) => handleChangeEndereco(index, "tag", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-tag-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <FormControl fullWidth size="small">
                        <InputLabel id={`tipo-endereco-label-${index}`}>Tipo de endereço</InputLabel>
                        <Select
                          labelId={`tipo-endereco-label-${index}`}
                          label="Tipo de endereço"
                          value={endereco.tipoEndereco}
                          onChange={(e) => handleChangeEndereco(index, "tipoEndereco", e.target.value)}
                          data-testid={`select-endereco-tipo-${index}`}
                        >
                          <MenuItem value="Cobranca">Cobrança</MenuItem>
                          <MenuItem value="Entrega">Entrega</MenuItem>
                        </Select>
                      </FormControl>
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <TextField
                        label="CEP" size="small" fullWidth value={endereco.cep}
                        onChange={(e) => handleChangeEndereco(index, "cep", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-cep-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <FormControl fullWidth size="small">
                        <InputLabel id={`tipo-logradouro-label-${index}`}>Tipo de logradouro</InputLabel>
                        <Select
                          labelId={`tipo-logradouro-label-${index}`}
                          label="Tipo de logradouro"
                          value={endereco.tipoLogradouro}
                          onChange={(e) => handleChangeEndereco(index, "tipoLogradouro", e.target.value)}
                          data-testid={`select-endereco-tipo-logradouro-${index}`}
                        >
                          <MenuItem value="Rua">Rua</MenuItem>
                          <MenuItem value="Avenida">Avenida</MenuItem>
                          <MenuItem value="Travessa">Travessa</MenuItem>
                          <MenuItem value="Alameda">Alameda</MenuItem>
                          <MenuItem value="Praça">Praça</MenuItem>
                          <MenuItem value="Rodovia">Rodovia</MenuItem>
                          <MenuItem value="Estrada">Estrada</MenuItem>
                          <MenuItem value="Viela">Viela</MenuItem>
                          <MenuItem value="Largo">Largo</MenuItem>
                          <MenuItem value="Parque">Parque</MenuItem>
                          <MenuItem value="Jardim">Jardim</MenuItem>
                          <MenuItem value="Outros">Outros</MenuItem>
                        </Select>
                      </FormControl>
                    </Grid>
                    <Grid size={{ xs: 12, sm: 8 }}>
                      <TextField
                        label="Logradouro" size="small" fullWidth value={endereco.logradouro}
                        onChange={(e) => handleChangeEndereco(index, "logradouro", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-logradouro-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 4 }}>
                      <TextField
                        label="Número" size="small" fullWidth value={endereco.numero}
                        onChange={(e) => handleChangeEndereco(index, "numero", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-numero-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <TextField
                        label="Complemento" size="small" fullWidth value={endereco.complemento}
                        onChange={(e) => handleChangeEndereco(index, "complemento", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-complemento-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <FormControl fullWidth size="small">
                        <InputLabel id={`tipo-residencia-label-${index}`}>Tipo de residência</InputLabel>
                        <Select
                          labelId={`tipo-residencia-label-${index}`}
                          label="Tipo de residência"
                          value={endereco.tipoResidencia}
                          onChange={(e) => handleChangeEndereco(index, "tipoResidencia", e.target.value)}
                          data-testid={`select-endereco-tipo-residencia-${index}`}
                        >
                          <MenuItem value="Casa">Casa</MenuItem>
                          <MenuItem value="Apartamento">Apartamento</MenuItem>
                          <MenuItem value="Comercial">Comercial</MenuItem>
                          <MenuItem value="Outros">Outros</MenuItem>
                        </Select>
                      </FormControl>
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <TextField
                        label="Bairro" size="small" fullWidth value={endereco.bairro}
                        onChange={(e) => handleChangeEndereco(index, "bairro", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-bairro-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 4 }}>
                      <TextField
                        label="Cidade" size="small" fullWidth value={endereco.cidade}
                        onChange={(e) => handleChangeEndereco(index, "cidade", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-cidade-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 2 }}>
                      <TextField
                        label="UF" size="small" fullWidth value={endereco.estado}
                        onChange={(e) => handleChangeEndereco(index, "estado", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-estado-${index}` } }}
                      />
                    </Grid>
                    <Grid size={12}>
                      <TextField
                        label="Observação (opcional)" size="small" fullWidth value={endereco.observacao}
                        onChange={(e) => handleChangeEndereco(index, "observacao", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-endereco-observacao-${index}` } }}
                      />
                    </Grid>
                  </Grid>
                </Paper>
              ))}
            </Box>

            <Button
              variant="outlined"
              size="small"
              type="button"
              startIcon={<AddIcon />}
              sx={{ marginTop: 2 }}
              onClick={handleAdicionarEndereco}
              data-testid="botao-adicionar-endereco"
            >
              {enderecos.length === 0 ? "Adicionar endereço" : "Adicionar outro endereço"}
            </Button>
          </Box>

          <Divider />

          {/* Cartões */}
          <Box>
            <Typography variant="subtitle1">
              Cartões de crédito{" "}
              <Typography component="span" variant="body2" color="text.secondary">
                (no máximo um preferencial)
              </Typography>
            </Typography>

            <Box sx={{ display: "flex", flexDirection: "column", gap: 2, marginTop: 2 }}>
              {cartoes.map((cartao, index) => (
                <Paper
                  key={cartao.id}
                  variant="outlined"
                  sx={{ padding: 2, borderRadius: 2, borderColor: "divider" }}
                  data-testid={`card-cartao-${index}`}
                >
                  <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 1.5 }}>
                    <Box sx={{ display: "flex", alignItems: "center", gap: 0.75 }}>
                      <CreditCardIcon fontSize="small" sx={{ color: "primary.main" }} />
                      <Typography variant="body2" sx={{ fontWeight: 600, color: "primary.main" }}>
                        Cartão {index + 1}
                      </Typography>
                    </Box>
                    <IconButton
                      size="small" type="button" onClick={() => handleRemoverCartao(index)}
                      data-testid={`botao-remover-cartao-${index}`}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </Box>

                  <Grid container spacing={1.5}>
                    <Grid size={{ xs: 12, sm: 8 }}>
                      <TextField
                        label="Número" size="small" fullWidth value={cartao.numero}
                        onChange={(e) => handleChangeCartao(index, "numero", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-cartao-numero-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 4 }}>
                      <TextField
                        label="Código de segurança" size="small" fullWidth value={cartao.codigoSeguranca}
                        onChange={(e) => handleChangeCartao(index, "codigoSeguranca", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-cartao-cvv-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 7 }}>
                      <TextField
                        label="Nome impresso" size="small" fullWidth value={cartao.nomeImpresso}
                        onChange={(e) => handleChangeCartao(index, "nomeImpresso", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-cartao-nome-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 5 }}>
                      <TextField
                        label="Bandeira (ex: Visa, Mastercard, Elo)"
                        size="small"
                        fullWidth
                        value={cartao.bandeira}
                        onChange={(e) => handleChangeCartao(index, "bandeira", e.target.value)}
                        slotProps={{ htmlInput: { "data-testid": `input-cartao-bandeira-${index}` } }}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }}>
                      <TextField
                        label="Validade"
                        type="date"
                        size="small"
                        fullWidth
                        slotProps={{ inputLabel: { shrink: true }, htmlInput: { "data-testid": `input-cartao-validade-${index}` } }}
                        value={cartao.dataValidade}
                        onChange={(e) => handleChangeCartao(index, "dataValidade", e.target.value)}
                      />
                    </Grid>
                    <Grid size={{ xs: 12, sm: 6 }} sx={{ display: "flex", alignItems: "center" }}>
                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={cartao.preferencial}
                            onChange={(e) => handleChangeCartao(index, "preferencial", e.target.checked)}
                            data-testid={`checkbox-cartao-preferencial-${index}`}
                          />
                        }
                        label="Cartão preferencial"
                      />
                    </Grid>
                  </Grid>
                </Paper>
              ))}
            </Box>

            <Button
              variant="outlined"
              size="small"
              type="button"
              startIcon={<AddIcon />}
              sx={{ marginTop: 2 }}
              onClick={handleAdicionarCartao}
              data-testid="botao-adicionar-cartao"
            >
              {cartoes.length === 0 ? "Adicionar cartão" : "Adicionar outro cartão"}
            </Button>
          </Box>

          <Button type="submit" variant="contained" size="large" sx={{ marginTop: 1 }} data-testid="botao-submit-cliente">
            {editando ? "Salvar alterações" : "Criar minha conta"}
          </Button>
        </Box>
      </Paper>
    </Box>
  );
}