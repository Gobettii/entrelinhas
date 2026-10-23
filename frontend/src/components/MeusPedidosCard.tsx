import { useState } from "react";
import { corDoStatus, formatarData, type Pedido } from "../types/Pedido";
import { corDoStatusTroca, type Troca } from "../types/Troca";
import FormularioTroca from "./FormularioTroca";
import Card from "@mui/material/Card";
import CardContent from "@mui/material/CardContent";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import Chip from "@mui/material/Chip";
import Button from "@mui/material/Button";

interface MeuPedidoCardProps {
  pedido: Pedido;
  trocas?: Troca[];             // trocas solicitadas para este pedido
  podeSolicitarTroca?: boolean; // só na consulta do próprio cliente
  onTrocaSolicitada?: () => void;
}

// Pedido do cliente com seus status (consulta do cliente e do administrador)
export default function MeuPedidoCard({ pedido, trocas = [], podeSolicitarTroca = false, onTrocaSolicitada }: MeuPedidoCardProps) {
  const [mostrarFormularioTroca, setMostrarFormularioTroca] = useState(false);

  return (
    <Card sx={{ marginBottom: 2 }} data-testid={`card-pedido-${pedido.id}`}>
      <CardContent>
        <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <Typography variant="subtitle1">Pedido #{pedido.id} — {formatarData(pedido.dataCriacao)}</Typography>
          <Chip
            label={pedido.status}
            color={corDoStatus(pedido.status)}
            size="small"
            data-testid={`status-card-pedido-${pedido.id}`}
          />
        </Box>

        <Box sx={{ marginTop: 1.5, paddingTop: 1.5, borderTop: "1px solid", borderColor: "divider" }}>
          {pedido.itens.map((item) => (
            <Box key={item.livroId} sx={{ display: "flex", justifyContent: "space-between", marginBottom: 0.5 }}>
              <Typography variant="body2" color="text.secondary">
                {item.titulo} × {item.quantidade}
              </Typography>
              <Typography variant="body2">R$ {(item.precoUnitario * item.quantidade).toFixed(2)}</Typography>
            </Box>
          ))}
        </Box>

        <Typography variant="body2" sx={{ marginTop: 1 }}>
          Total: R$ {pedido.total.toFixed(2)} (frete R$ {pedido.frete.toFixed(2)})
        </Typography>
        <Typography variant="body2" color="text.secondary">
          Pagamento: {pedido.pagamentos.map((p) => `${p.descricao} (R$ ${p.valor.toFixed(2)})`).join(", ")}
        </Typography>
        <Typography variant="body2" color="text.secondary">Entrega: {pedido.enderecoEntrega}</Typography>
        {pedido.cupomTrocaGerado && (
          <Typography variant="body2" color="info.main">
            Cupom de troca gerado: {pedido.cupomTrocaGerado.codigo} — R$ {pedido.cupomTrocaGerado.valor.toFixed(2)}
          </Typography>
        )}

        <Box sx={{ marginTop: 1.5 }} data-testid={`historico-pedido-${pedido.id}`}>
          <Typography variant="body2" sx={{ fontWeight: 600 }}>Histórico</Typography>
          {pedido.historico.map((h, i) => (
            <Typography key={i} variant="caption" component="div" color="text.secondary">
              {formatarData(h.dataHora)} — {h.status}{h.observacao ? `: ${h.observacao}` : ""}
            </Typography>
          ))}
        </Box>

        {trocas.length > 0 && (
          <Box sx={{ marginTop: 1.5 }}>
            <Typography variant="body2" sx={{ fontWeight: 600 }}>Trocas</Typography>
            {trocas.map((t) => (
              <Box
                key={t.id}
                sx={{ display: "flex", alignItems: "center", gap: 1, flexWrap: "wrap", marginTop: 0.5 }}
                data-testid={`troca-do-pedido-${t.id}`}
              >
                <Typography variant="body2">
                  Troca #{t.id} — {t.tipo === "Compra" ? "compra inteira" : t.itens.map((i) => `${i.quantidade}× ${i.titulo}`).join(", ")}
                </Typography>
                <Chip label={t.status} color={corDoStatusTroca(t.status)} size="small" />
                {t.cupomGerado && (
                  <Typography variant="body2" color="info.main">
                    Cupom {t.cupomGerado.codigo} — R$ {t.cupomGerado.valor.toFixed(2)}
                  </Typography>
                )}
              </Box>
            ))}
          </Box>
        )}

        {/* RN0043: somente pedidos ENTREGUE podem ter troca solicitada */}
        {podeSolicitarTroca && pedido.status === "ENTREGUE" && !mostrarFormularioTroca && (
          <Button
            size="small"
            sx={{ marginTop: 1.5 }}
            onClick={() => setMostrarFormularioTroca(true)}
            data-testid={`botao-solicitar-troca-${pedido.id}`}
          >
            Solicitar troca
          </Button>
        )}
        {mostrarFormularioTroca && (
          <FormularioTroca
            pedido={pedido}
            trocas={trocas}
            onSolicitada={() => {
              setMostrarFormularioTroca(false);
              onTrocaSolicitada?.();
            }}
            onCancelar={() => setMostrarFormularioTroca(false)}
          />
        )}
      </CardContent>
    </Card>
  );
}
