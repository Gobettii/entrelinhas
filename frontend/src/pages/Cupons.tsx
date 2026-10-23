import { useState, useEffect } from "react";
import { useSessao } from "../contexts/SessaoContext";
import { api } from "../services/api";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import { useSnackbar } from "notistack";

interface CupomDisponivel {
  id: number;
  codigo: string;
  tipo: "Troca" | "Promocional";
  valor: number;
  clienteId: number | null;
}

// RF0045: cupons de troca do cliente (e promocionais) disponíveis para futuras compras
export default function Cupons() {
  const { usuarioAtual } = useSessao();
  const { enqueueSnackbar } = useSnackbar();
  const [cupons, setCupons] = useState<CupomDisponivel[]>([]);
  const [carregando, setCarregando] = useState(true);
  const [copiado, setCopiado] = useState<string | null>(null);

  useEffect(() => {
    if (!usuarioAtual) return;
    api
      .get("/Cupons", { params: { clienteId: usuarioAtual.id } })
      .then(({ data }) => setCupons(data))
      .catch(() => enqueueSnackbar("Não foi possível carregar os cupons", { variant: "error" }))
      .finally(() => setCarregando(false));
  }, [usuarioAtual, enqueueSnackbar]);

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

  // Cupons de troca do próprio cliente primeiro
  const ordenados = [...cupons].sort((a, b) => Number(b.tipo === "Troca") - Number(a.tipo === "Troca"));

  return (
    <Box sx={{ padding: 3, maxWidth: 500 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Cupons Disponíveis</Typography>

      {!carregando && ordenados.length === 0 && (
        <Typography color="text.secondary">Você ainda não tem cupons disponíveis.</Typography>
      )}

      {ordenados.map((cupom) => (
        <Card key={cupom.codigo} sx={{ marginBottom: 2 }} data-testid={`cupom-${cupom.codigo}`}>
          <CardContent sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
            <Box>
              <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                <Typography variant="h6">{cupom.codigo}</Typography>
                {cupom.tipo === "Troca" && (
                  <Chip label="Seu cupom de troca" size="small" sx={{ backgroundColor: "secondary.main", color: "primary.main", fontWeight: 600 }} />
                )}
              </Box>
              <Typography variant="body2" color="text.secondary">
                R$ {cupom.valor.toFixed(2)} — cupom {cupom.tipo === "Troca" ? "de troca" : "promocional"}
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
