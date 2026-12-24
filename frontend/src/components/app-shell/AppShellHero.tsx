import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Suite bleue de l'en-tête, en tête de page (mobile) : elle défile avec le
 * contenu. Avec `overlap`, la carte qui suit remonte à cheval sur le bleu ;
 * la page doit espacer ses blocs de 12 px (`gap-3`). Sur ordinateur, l'en-tête
 * est clair : il ne reste que le texte.
 */
export function AppShellHero({
  children,
  overlap = false,
  className,
}: {
  children?: ReactNode;
  overlap?: boolean;
  className?: string;
}) {
  return (
    <div
      data-slot="app-shell-hero"
      className={cn(
        "-mx-3 -mt-9 flex shrink-0 flex-col gap-2.5 rounded-b-3xl bg-header px-3 pt-7 text-header-foreground",
        "md:m-0 md:rounded-none md:bg-transparent md:p-0 md:text-foreground",
        overlap ? "-mb-15.5" : "pb-3.5",
        overlap && (children ? "pb-15.5" : "pb-12.5"),
        !children && "md:hidden",
        className,
      )}
    >
      {children}
    </div>
  );
}
