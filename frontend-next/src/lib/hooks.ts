import { useSyncExternalStore } from "react";

const semAssinatura = () => () => {};

/**
 * true depois da hidratação no navegador, false na renderização do servidor.
 * Substitui o padrão useState(false) + useEffect(() => setMounted(true)).
 */
export function useHidratado(): boolean {
  return useSyncExternalStore(semAssinatura, () => true, () => false);
}

function assinarStorage(aoMudar: () => void) {
  window.addEventListener("storage", aoMudar);
  return () => window.removeEventListener("storage", aoMudar);
}

/** Lê uma chave do sessionStorage sem setState em efeito. No servidor, devolve null. */
export function useSessionStorage(chave: string): string | null {
  return useSyncExternalStore(
    assinarStorage,
    () => sessionStorage.getItem(chave),
    () => null
  );
}
