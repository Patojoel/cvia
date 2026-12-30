import type { ReactNode } from "react";

import { FocusActions, FocusScreen } from "@/components/focus-shell";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ApplyStep } from "../../../../models/applyFlow";
import { ApplySteps } from "./ApplySteps";

/** Ce que tous les écrans du parcours ont en commun : l'offre, l'étape, le retour. */
export interface ApplyHeader {
  title: string;
  employer: string;
  step: ApplyStep;
  back: () => void;
}

export function ApplyScreen({
  header,
  actions,
  children,
}: {
  header: ApplyHeader;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <FocusScreen
      title={header.title}
      subtitle={header.employer}
      back={{
        label: formatMessage({ id: "applications.apply.back" }),
        onClick: header.back,
      }}
      steps={<ApplySteps current={header.step} />}
      actions={
        actions && (
          <FocusActions>
            <div className="flex w-full flex-col gap-1 md:max-w-sm">
              {actions}
            </div>
          </FocusActions>
        )
      }
    >
      {children}
    </FocusScreen>
  );
}

/** Le titre de l'étape et ce qu'il faut faire ; ordinateur : à gauche du contenu. */
export function StepLayout({
  title,
  hint,
  aside,
  children,
}: {
  title: string;
  hint: string;
  /** Sous le titre : ce qui accompagne le contenu. */
  aside?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className="flex flex-col gap-3 md:grid md:grid-cols-[minmax(0,19rem)_minmax(0,1fr)] md:items-start md:gap-8">
      <div className="flex flex-col gap-3 md:sticky md:top-24">
        <div className="px-1">
          <h2 className="text-[1.625rem] leading-tight font-bold">{title}</h2>
          <p className="pt-1 text-muted-foreground">{hint}</p>
        </div>
        {aside}
      </div>
      <div className="flex min-w-0 flex-col gap-3">{children}</div>
    </div>
  );
}

/** Les actions secondaires, sous le bouton principal. */
export const quietAction = "min-h-11 flex-1 px-2 text-primary";
