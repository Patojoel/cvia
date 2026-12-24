import type { ReactNode } from "react";
import { createPortal } from "react-dom";

import { useHeaderSlots } from "./headerSlots";

/** Titre propre à la page (ex. le poste d'une offre), à la place de celui de la route. */
export function AppShellHeaderTitle({ children }: { children: ReactNode }) {
  const { title } = useHeaderSlots();
  return title ? createPortal(children, title) : null;
}

/** Action à droite du titre : un bouton d'icône (`headerButtonClassName`) ou une pastille. */
export function AppShellHeaderAction({ children }: { children: ReactNode }) {
  const { action } = useHeaderSlots();
  return action ? createPortal(children, action) : null;
}
