import { useState } from "react";
import { useCupons } from "../contexts/CuponsContext";
import { useSnackbar } from "notistack";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import TextField from "@mui/material/TextField";
import Button from "@mui/material/Button";
import MenuItem from "@mui/material/MenuItem";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";

const cupomVazio = { codigo: "", tipo: "promocional" as const, valor: 0 };

export default function GerenciarCupons() {
  const { cupons, adicionarCupom } = useCupons();
  const { enqueueSnackbar } = useSnackbar();
  const [novoCupom, setNovoCupom] = useState(cupomVazio);

  function handleChange(e: React.ChangeEvent<HTMLInputElement>) {
    setNovoCupom({ ...novoCupom, [e.target.name]: e.target.value });
  }

  function handleCriar() {
    if (!novoCupom.codigo.trim() || novoCupom.valor <= 0) {
      enqueueSnackbar("Preencha código e valor válido", { variant: "warning" });
      return;
    }
    if (cupons.some((c) => c.codigo === novoCupom.codigo.toUpperCase())) {
      enqueueSnackbar("Já existe um cupom com esse código", { variant: "warning" });
      return;
    }

    adicionarCupom({ ...novoCupom, codigo: novoCupom.codigo.toUpperCase(), valor: Number(novoCupom.valor) });
    setNovoCupom(cupomVazio);
    enqueueSnackbar("Cupom criado!", { variant: "success" });
  }

  return (
    <Box sx={{ padding: 3, maxWidth: 500 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Gerenciar Cupons</Typography>

      <Box sx={{ display: "flex", flexDirection: "column", gap: 1, marginBottom: 3 }}>
        <TextField label="Código" name="codigo" value={novoCupom.codigo} onChange={handleChange} />
        <TextField select label="Tipo" name="tipo" value={novoCupom.tipo} onChange={handleChange}>
          <MenuItem value="promocional">Promocional</MenuItem>
          <MenuItem value="troca">Troca</MenuItem>
        </TextField>
        <TextField label="Valor (R$)" name="valor" type="number" value={novoCupom.valor} onChange={handleChange} />
        <Button variant="contained" onClick={handleCriar}>Criar cupom</Button>
      </Box>

      <Typography variant="subtitle1" sx={{ marginBottom: 1 }}>Cupons existentes</Typography>
      {cupons.map((cupom) => (
        <Card key={cupom.codigo} sx={{ marginBottom: 1 }}>
          <CardContent sx={{ paddingY: "8px !important" }}>
            <Typography variant="body2">
              <strong>{cupom.codigo}</strong> — R$ {cupom.valor.toFixed(2)} ({cupom.tipo})
            </Typography>
          </CardContent>
        </Card>
      ))}
    </Box>
  );
}