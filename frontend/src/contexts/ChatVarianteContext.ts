import { createContext, useContext } from "react";

// Permite reusar os componentes do chat fora da página /assistente (RNF0044).
// Sem provider, vale o padrão da página: data-testid "chat-...".
export interface ChatVariante {
  prefixo: string;
}

export const ChatVarianteContext = createContext<ChatVariante>({ prefixo: "chat" });

export function useChatVariante(): ChatVariante {
  return useContext(ChatVarianteContext);
}
