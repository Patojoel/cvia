import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Cadre commun des illustrations : 160 × 120, décoratives (le texte voisin dit
 * l'essentiel). Couleurs du thème, donc lisibles en clair comme en sombre.
 * Classes utiles : fill-card, fill-muted, fill-primary, fill-primary/15,
 * fill-highlight, stroke-border.
 */
export function Illustration({
  children,
  className,
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <svg
      viewBox="0 0 160 120"
      aria-hidden="true"
      focusable="false"
      className={cn("h-28 w-auto shrink-0", className)}
    >
      {children}
    </svg>
  );
}

/** Lignes de texte grises dans un document (x, y de départ, largeurs). */
export function TextLines({
  x,
  y,
  widths,
  gap = 10,
}: {
  x: number;
  y: number;
  widths: number[];
  gap?: number;
}) {
  return widths.map((width, index) => (
    <rect
      key={index}
      x={x}
      y={y + index * gap}
      width={width}
      height="4"
      rx="2"
      className="fill-muted-foreground/25"
    />
  ));
}
