import { useState } from "react";
import { useSnackbar } from "notistack";
import type { Pedido } from "../types/Pedido";
import type { Troca } from "../types/Troca";
import { solicitarTroca } from "../services/trocas";
import { mensagemDeErro } from "../services/api";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Button from "@mui/material/Button";
import TextField from "@mui/material/TextField";
import RadioGroup from "@mui/material/RadioGroup";
import Radio from "@mui/material/Radio";
import FormControlLabel from "@mui/material/FormControlLabel";

interface FormularioTrocaProps {
  pedido: Pedido;
  trocas: Troca[]; // trocas já solicitadas para este pedido
  onSolicitada: (troca: Troca) => void;
  onCancelar: () => void;
}

// RF0041 / RN0041: troca de itens ou da compra inteira
export default function FormularioTroca({ pedido, trocas, onSolicitada, onCancelar }: FormularioTrocaProps) {
  const { enqueueSnackbar } = useSnackbar();
  const [tipo, setTipo] = useState<"Item" | "Compra">("Item");
  const [quantidades, setQuantidades] = useState<Record<number, string>>({}); // texto digitado por livro
  const [motivo, setMotivo] = useState("");
  const [enviando, setEnviando] = useState(false);

  // Quantidade ainda disponível para troca de cada livro
  function disponivel(livroId: number, comprada: number) {
    const jaSolicitada = trocas
      .flatMap((t) => t.itens)
      .filter((i) => i.livroId === livroId)
      .reduce((soma, i) => soma + i.quantidade, 0);
    return comprada - jaSolicitada;
  }

  const podeTrocarCompra = trocas.length === 0;

  async function handleEnviar() {
    const itens: { livroId: number; quantidade: number }[] = [];
    if (tipo === "Item") {
      for (const item of pedido.itens) {
        const texto = (quantidades[item.livroId] ?? "").trim();
        if (texto === "") continue;
        const quantidade = Number(texto);
        const maximo = disponivel(item.livroId, item.quantidade);
        if (!Number.isInteger(quantidade) || quantidade < 0 || quantidade > maximo) {
          enqueueSnackbar(`A quantidade de "${item.titulo}" deve ser de 0 a ${maximo}`, { variant: "warning" });
          return;
        }
        if (quantidade > 0) itens.push({ livroId: item.livroId, quantidade });
      }
      if (itens.length === 0) {
        enqueueSnackbar("Informe a quantidade de ao menos um item", { variant: "warning" });
        return;
      }
    }

    setEnviando(true);
    try {
      const troca = await solicitarTroca({
        pedidoId: pedido.id,
        clienteId: pedido.clienteId,
        tipo,
        itens,
        motivo,
      });
      enqueueSnackbar(`Troca #${troca.id} solicitada`, { variant: "success" });
      onSolicitada(troca);
    } catch (err) {
      enqueueSnackbar(mensagemDeErro(err), { variant: "error" });
    } finally {
      setEnviando(false);
    }
  }

  return (
    <Box sx={{ marginTop: 2 }} data-testid={`formulario-troca-${pedido.id}`}>
      <RadioGroup row value={tipo} onChange={(e) => setTipo(e.target.value as "Item" | "Compra")}>
        <FormControlLabel value="Item" control={<Radio size="small" />} label="Trocar itens" data-testid="radio-tipo-troca-item" />
        <FormControlLabel
          value="Compra"
          control={<Radio size="small" />}
          label="Trocar a compra inteira"
          disabled={!podeTrocarCompra}
          data-testid="radio-tipo-troca-compra"
        />
      </RadioGroup>

      {tipo === "Item" &&
        pedido.itens.map((item) => {
          const maximo = disponivel(item.livroId, item.quantidade);
          return (
            <Box key={item.livroId} sx={{ display: "flex", alignItems: "center", gap: 2, marginTop: 1 }}>
              <Typography variant="body2" sx={{ flexGrow: 1 }}>
                {item.titulo} (disponível para troca: {maximo})
              </Typography>
              <TextField
                type="number"
                size="small"
                label="Quantidade"
                sx={{ width: 120 }}
                disabled={maximo <= 0}
                placeholder="0"
                value={quantidades[item.livroId] ?? ""}
                onChange={(e) => setQuantidades({ ...quantidades, [item.livroId]: e.target.value })}
                slotProps={{ htmlInput: { min: 0, max: maximo, "data-testid": `input-quantidade-troca-${item.livroId}` } }}
              />
            </Box>
          );
        })}

      {tipo === "Compra" && (
        <Typography variant="body2" sx={{ marginTop: 1 }}>
          Todos os itens do pedido serão trocados e o pedido ficará EM TROCA.
        </Typography>
      )}

      <Box sx={{ display: "flex", gap: 1, marginTop: 1.5 }}>
        <TextField
          label="Motivo da troca"
          size="small"
          fullWidth
          value={motivo}
          onChange={(e) => setMotivo(e.target.value)}
          slotProps={{ htmlInput: { "data-testid": "input-motivo-troca" } }}
        />
        <Button variant="contained" size="small" disabled={enviando} onClick={handleEnviar} data-testid="botao-enviar-troca">
          Enviar
        </Button>
        <Button size="small" onClick={onCancelar}>Cancelar</Button>
      </Box>
    </Box>
  );
}
