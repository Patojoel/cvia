import { useSyncExternalStore } from "react";

/** Sous 768 px : onglets en bas et barre latérale en tiroir. Aligné sur le préfixe `md:` de Tailwind. */
const MOBILE_QUERY = "(max-width: 767px)";

const subscribe = (onChange: () => void) => {
  const query = window.matchMedia(MOBILE_QUERY);
  query.addEventListener("change", onChange);
  return () => query.removeEventListener("change", onChange);
};

/** Juste dès le premier rendu (pas de passage par `false` puis `true`). */
export function useIsMobile(): boolean {
  return useSyncExternalStore(
    subscribe,
    () => window.matchMedia(MOBILE_QUERY).matches,
  );
}
