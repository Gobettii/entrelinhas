import { createContext, useContext } from "react";

// Permite reusar os componentes do chat fora da página /assistente (RNF0044).
// Sem provider, vale o padrão da página: data-testid "chat-..." e layout normal.
export interface ChatVariante {
  prefixo: string;
  // Cards e balões mais estreitos, para caber no painel do widget
  compacto: boolean;
}

export const ChatVarianteContext = createContext<ChatVariante>({ prefixo: "chat", compacto: false });

export function useChatVariante(): ChatVariante {
  return useContext(ChatVarianteContext);
}
