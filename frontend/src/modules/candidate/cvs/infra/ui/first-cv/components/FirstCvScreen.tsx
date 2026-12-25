import type { ReactNode } from "react";

import { FocusScreen } from "@/components/focus-shell";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { FirstCvStage } from "../../../../models/firstCvFlow";
import { FirstCvMenu } from "./FirstCvMenu";
import { StepRail } from "./StepRail";

/**
 * L'écran de tout le premier CV (bienvenue, création, import, résultat) : ses
 * étapes en haut et la croix vers l'accueil. Pendant la bienvenue, l'identité
 * est obligatoire (UC-038 R1) : pas de croix, mais la langue et la déconnexion.
 */
export function FirstCvScreen({
  title,
  rail,
  isRequired = false,
  actions,
  children,
}: {
  title: string;
  rail?: { stages: readonly FirstCvStage[]; current: number };
  isRequired?: boolean;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <FocusScreen
      title={title}
      steps={rail && <StepRail {...rail} />}
      quit={
        isRequired
          ? undefined
          : {
              href: candidatePaths.home,
              label: formatMessage({ id: "firstCv.quit" }),
            }
      }
      menu={isRequired && <FirstCvMenu />}
      actions={actions}
    >
      {children}
    </FocusScreen>
  );
}
