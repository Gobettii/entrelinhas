import { useState } from "react";
import { vendasMock, categoriasDisponiveis } from "../services/VendasMock";
import {
  LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer,
} from "recharts";
import Box from "@mui/material/Box";
import Typography from "@mui/material/Typography";
import FormControlLabel from "@mui/material/FormControlLabel";
import Checkbox from "@mui/material/Checkbox";

const cores: Record<string, string> = {
  "Ficção": "#1976d2",
  "Ficção Científica": "#d32f2f",
};

function formatarReal(valor: number) {
  return `R$ ${valor.toLocaleString("pt-BR")}`;
}

export default function GraficoAnalise() {
  const [categoriasSelecionadas, setCategoriasSelecionadas] = useState<string[]>([...categoriasDisponiveis]);

  function alternarCategoria(categoria: string) {
    setCategoriasSelecionadas((atual) =>
      atual.includes(categoria) ? atual.filter((c) => c !== categoria) : [...atual, categoria]
    );
  }

  return (
    <Box sx={{ padding: 3 }}>
      <Typography variant="h5" sx={{ marginBottom: 2 }}>Gráfico de Análise de Vendas</Typography>

      <Typography variant="subtitle2" sx={{ marginBottom: 1 }}>Categorias</Typography>
      <Box sx={{ marginBottom: 3 }}>
        {categoriasDisponiveis.map((categoria) => (
          <FormControlLabel
            key={categoria}
            control={
              <Checkbox
                checked={categoriasSelecionadas.includes(categoria)}
                onChange={() => alternarCategoria(categoria)}
                sx={{ color: cores[categoria], "&.Mui-checked": { color: cores[categoria] } }}
              />
            }
            label={categoria}
          />
        ))}
      </Box>

      <Box sx={{ width: "100%", height: 400 }}>
        <ResponsiveContainer>
          <LineChart data={vendasMock}>
            <CartesianGrid strokeDasharray="3 3" />
            <XAxis dataKey="mes" />
            <YAxis tickFormatter={formatarReal} />
            <Tooltip formatter={(valor) => formatarReal(Number(valor ?? 0))} />
            <Legend />
            {categoriasSelecionadas.map((categoria) => (
              <Line
                key={categoria}
                type="monotone"
                dataKey={categoria}
                stroke={cores[categoria]}
                strokeWidth={2}
              />
            ))}
          </LineChart>
        </ResponsiveContainer>
      </Box>
    </Box>
  );
}