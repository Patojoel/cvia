import type { ReactNode } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { PaperStrip, type PaperStripProps } from "./PaperStrip";

/**
 * Variante A : le CV qui se remplit, puis la question. Ordinateur : la question
 * à gauche, le CV entier à droite, qui reste en vue.
 */
export function FirstCvLayout({
  paper,
  isUnsaved,
  children,
}: {
  /** Sans aperçu quand l'écran montre déjà le CV (choix du modèle). */
  paper: PaperStripProps | null;
  isUnsaved: boolean;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <div
      className={cn(
        "flex flex-1 flex-col gap-3",
        paper &&
          "md:grid md:grid-cols-[minmax(0,1fr)_minmax(0,21rem)] md:items-start md:gap-10",
      )}
    >
      {paper && (
        <aside className="shrink-0 md:sticky md:top-26 md:order-2 md:rounded-3xl md:bg-secondary md:p-5">
          <PaperStrip {...paper} />
        </aside>
      )}
      <div className="flex min-w-0 flex-col gap-3">
        {isUnsaved && (
          <p
            role="status"
            className="rounded-xl bg-highlight/25 px-3 py-2.5 text-sm"
          >
            {formatMessage({ id: "firstCv.notSaved" })}
          </p>
        )}
        {children}
      </div>
    </div>
  );
}
