import { useState, useEffect } from "react";
import { useCupons } from "../contexts/CuponsContext";
import { useSessao } from "../contexts/SessaoContext";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import Alert from "@mui/material/Alert";
import { useSnackbar } from "notistack";

export default function Cupons() {
  const { cupons, marcarComoVisualizado } = useCupons();
  const { usuarioAtual } = useSessao();
  const { enqueueSnackbar } = useSnackbar();
  const [copiado, setCopiado] = useState<string | null>(null);

  const cuponsVisiveis = cupons.filter((c) => !c.clienteId || c.clienteId === usuarioAtual?.id);
  const cuponsNovos = cuponsVisiveis.filter((c) => c.clienteId && c.visualizado === false);

  useEffect(() => {
    if (cuponsNovos.length === 0) return;
    const timer = setTimeout(() => {
      cuponsNovos.forEach((c) => marcarComoVisualizado(c.codigo));
    }, 4000);
    return () => clearTimeout(timer);
  }, [cuponsNovos.length]);

  async function handleCopiar(codigo: string) {
    try {
      await navigator.clipboard.writeText(codigo);
      setCopiado(codigo);
      enqueueSnackbar(`Código ${codigo} copiado!`, { variant: "success" });
      setTimeout(() => setCopiado(null), 2000);
    } catch {
      enqueueSnackbar("Não foi possível copiar o código", { variant: "error" });
    }
  }

  return (
    <Box sx={{ padding: 3, maxWidth: 500 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Cupons Disponíveis</Typography>

      {cuponsNovos.length > 0 && (
        <Alert severity="success" sx={{ marginBottom: 2 }}>
          {cuponsNovos.length === 1
            ? `Você recebeu um novo cupom de troca: ${cuponsNovos[0].codigo}!`
            : `Você recebeu ${cuponsNovos.length} novos cupons de troca!`}
        </Alert>
      )}

      {cuponsVisiveis.length === 0 && (
        <Typography color="text.secondary">Você ainda não tem cupons disponíveis.</Typography>
      )}

      {cuponsVisiveis.map((cupom) => (
        <Card key={cupom.codigo} sx={{ marginBottom: 2 }}>
          <CardContent sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
            <Box>
              <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                <Typography variant="h6">{cupom.codigo}</Typography>
                {cupom.clienteId && (
                  <Chip label="Seu cupom de troca" size="small" sx={{ backgroundColor: "secondary.main", color: "primary.main", fontWeight: 600 }} />
                )}
              </Box>
              <Typography variant="body2" color="text.secondary">
                R$ {cupom.valor.toFixed(2)} — cupom {cupom.tipo}
              </Typography>
            </Box>
            <Button variant={copiado === cupom.codigo ? "contained" : "outlined"} size="small" onClick={() => handleCopiar(cupom.codigo)}>
              {copiado === cupom.codigo ? "Copiado!" : "Copiar"}
            </Button>
          </CardContent>
        </Card>
      ))}
    </Box>
  );
}