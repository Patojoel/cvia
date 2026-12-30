import type { CSSProperties } from "react";

/** Apparaît quand on l'atteint ; `order` retarde un voisin après l'autre. */
export const reveal = (order = 0) => ({
  "data-reveal": "",
  style: { "--i": order } as CSSProperties,
});
