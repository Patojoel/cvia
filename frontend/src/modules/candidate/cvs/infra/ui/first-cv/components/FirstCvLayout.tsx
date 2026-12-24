import { XIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import {
  AppShellHeaderAction,
  AppShellHeaderTitle,
  AppShellHero,
  headerButtonClassName,
} from "@/components/app-shell";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type {
  CreationStage,
  WelcomeStage,
} from "../../../../models/firstCvFlow";
import { PaperStrip, type PaperStripProps } from "./PaperStrip";
import { StepRail } from "./StepRail";

/**
 * Variante A : les étapes dans le bandeau bleu, le CV qui se remplit, puis la
 * question. Ordinateur : la question à gauche, le CV entier à droite.
 */
export function FirstCvLayout({
  title,
  stages,
  stage,
  paper,
  isUnsaved,
  quitHref,
  actions,
  children,
}: {
  title: string;
  stages: readonly (WelcomeStage | CreationStage)[];
  stage: number;
  /** Sans aperçu quand l'écran montre déjà le CV (choix du modèle). */
  paper: PaperStripProps | null;
  isUnsaved: boolean;
  /** La croix de l'en-tête, distincte de « Question précédente » en bas. */
  quitHref?: string;
  /** Le bas de l'écran (`StepActions`). */
  actions: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <AppShellHeaderTitle>{title}</AppShellHeaderTitle>
      {quitHref && (
        <AppShellHeaderAction>
          <Link
            to={quitHref}
            aria-label={formatMessage({ id: "firstCv.quit" })}
            className={cn(headerButtonClassName, "md:hidden")}
          >
            <XIcon aria-hidden="true" />
          </Link>
        </AppShellHeaderAction>
      )}
      <AppShellHero>
        <StepRail stages={stages} current={stage} />
      </AppShellHero>
      <div
        className={
          paper
            ? "flex flex-1 flex-col gap-3 md:grid md:grid-cols-[minmax(0,1fr)_minmax(0,20rem)] md:items-start md:gap-6"
            : "flex flex-1 flex-col gap-3"
        }
      >
        {paper && (
          <div className="shrink-0 md:order-2">
            <PaperStrip {...paper} />
          </div>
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
      {actions}
    </section>
  );
}

export function FirstCvSkeleton() {
  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHero>
        <div className="h-13" />
      </AppShellHero>
      <Skeleton className="h-30 w-full rounded-2xl" />
      <Skeleton className="h-8 w-3/4" />
      <Skeleton className="h-12 w-full" />
      <Skeleton className="h-28 w-full" />
    </section>
  );
}
