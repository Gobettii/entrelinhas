import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import axios from "axios";
import type { Livro } from "../types/Livro";

const api = axios.create({
  baseURL: "http://localhost:5128/api",
});

function capaPadrao(titulo: string): string {
  const limpo = titulo.replace(/[<>&"']/g, "").slice(0, 24);
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" width="300" height="420">` +
    `<rect width="300" height="420" fill="#00163D"/>` +
    `<rect x="18" y="18" width="264" height="384" fill="none" stroke="#F39B17" stroke-width="3"/>` +
    `<text x="150" y="215" font-family="Georgia, serif" font-size="22" fill="#FFFFFF" text-anchor="middle">${limpo}</text>` +
    `</svg>`;
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
}

const CAPAS_POR_TITULO: Record<string, string> = {
  "Dom Casmurro": "https://m.media-amazon.com/images/I/61x1ZHomWUL.jpg",
  "1984": "https://covers.openlibrary.org/b/id/8579186-L.jpg",
  "Sapiens": "https://m.media-amazon.com/images/I/71-ghLb8qML._AC_UF1000,1000_QL80_.jpg",
  "O Pequeno Príncipe": "https://m.media-amazon.com/images/I/81TmOZIXvzL.jpg",
  // URLs copiadas de services/LivrosMock.ts (testadas: 200 image/jpeg)
  "O Hobbit": "https://covers.openlibrary.org/b/id/14849956-L.jpg",
  "O Iluminado": "https://m.media-amazon.com/images/I/8147kKLLvOL._AC_UF1000,1000_QL80_AIweblab1381794,T1_.jpg",
  "Orgulho e Preconceito": "https://covers.openlibrary.org/b/id/8094235-L.jpg",
  "O Poder do Hábito": "https://covers.openlibrary.org/b/isbn/9788539004119-L.jpg",
  "Duna": "https://covers.openlibrary.org/b/isbn/9788576573135-L.jpg",
};

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function paraLivroFrontend(dto: any): Livro {
  return {
    id: dto.id,
    titulo: dto.titulo,
    autor: dto.autor,
    anoPublicacao: dto.ano,
    categoria: dto.categoria,
    preco: dto.precoVenda,
    capa: CAPAS_POR_TITULO[dto.titulo] ?? capaPadrao(dto.titulo),
    sinopse: dto.sinopse,
    estoque: dto.quantidadeDisponivel, // descontados os itens bloqueados em carrinhos (RN0044)
  };
}

interface LivrosContextType {
  livros: Livro[];
  carregando: boolean;
  recarregarLivros: () => Promise<void>;
  capaPadrao: (titulo: string) => string; // placeholder, também usado quando a capa externa não carrega
}

const LivrosContext = createContext<LivrosContextType | null>(null);

export function LivrosProvider({ children }: { children: ReactNode }) {
  const [livros, setLivros] = useState<Livro[]>([]);
  const [carregando, setCarregando] = useState(true);

  async function recarregarLivros() {
    try {
      const { data } = await api.get("/Livros");
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      setLivros(data.map((dto: any) => paraLivroFrontend(dto)));
    } catch (err) {
      console.error("Erro ao carregar livros:", err);
    } finally {
      setCarregando(false);
    }
  }

  useEffect(() => {
    recarregarLivros();
  }, []);

  return (
    <LivrosContext.Provider value={{ livros, carregando, recarregarLivros, capaPadrao }}>
      {children}
    </LivrosContext.Provider>
  );
}

export function useLivros() {
  const context = useContext(LivrosContext);
  if (!context) {
    throw new Error("useLivros precisa ser usado dentro de um LivrosProvider");
  }
  return context;
}