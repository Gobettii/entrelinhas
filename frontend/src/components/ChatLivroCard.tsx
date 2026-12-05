import { Link } from "react-router-dom";
import Card from "@mui/material/Card";
import CardActionArea from "@mui/material/CardActionArea";
import CardContent from "@mui/material/CardContent";
import Typography from "@mui/material/Typography";
import type { LivroChat } from "../types/Chat";
import { useChatVariante } from "../contexts/ChatVarianteContext";

const formatoReal = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

// Título, autor, páginas e preço vêm do banco (LivroChatDto), nunca do texto do modelo
export default function ChatLivroCard({ livro }: { livro: LivroChat }) {
  const { prefixo, compacto } = useChatVariante();

  return (
    <Card variant="outlined" sx={{ width: compacto ? 148 : 220 }} data-testid={`${prefixo}-livro-card`}>
      <CardActionArea component={Link} to={`/livro/${livro.id}`} aria-label={`Ver detalhes de ${livro.titulo}`}>
        <CardContent sx={{ padding: compacto ? 1 : 1.5 }}>
          <Typography variant="subtitle2" sx={{ fontWeight: 600, lineHeight: 1.3 }}>
            {livro.titulo}
          </Typography>
          <Typography variant="body2" sx={{ color: "text.secondary" }}>
            {livro.autor}
          </Typography>
          <Typography variant="caption" component="p" sx={{ color: "text.secondary", marginTop: 0.5 }}>
            {livro.categoria} · {livro.numeroPaginas} páginas
          </Typography>
          <Typography variant="body2" sx={{ fontWeight: 600, marginTop: 0.5 }}>
            {formatoReal.format(livro.precoVenda)}
          </Typography>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}
