import { createContext, useContext } from "react";

export interface HeaderSlots {
  title: HTMLElement | null;
  action: HTMLElement | null;
}

/** Emplacements de l'en-tête qu'une page peut remplir (voir `AppShellHeaderTitle`). */
export const HeaderSlotsContext = createContext<HeaderSlots>({
  title: null,
  action: null,
});

export const useHeaderSlots = () => useContext(HeaderSlotsContext);
