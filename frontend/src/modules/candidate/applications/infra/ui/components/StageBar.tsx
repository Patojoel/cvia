import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import {
  STAGE_STEPS,
  stageStep,
  type ApplicationStage,
} from "../../../models/Application";

const barClassName: Record<ApplicationStage, string> = {
  sent: "bg-primary",
  interview: "bg-highlight",
  refused: "bg-muted-foreground",
  accepted: "bg-success",
};

/** L'avancée d'une candidature : envoyée, entretien, réponse. */
export function StageBar({ stage }: { stage: ApplicationStage }) {
  const { formatMessage } = useI18n();
  const step = stageStep(stage);
  return (
    <span
      role="img"
      aria-label={formatMessage({
        id: "applications.stageStep",
        values: {
          step,
          total: STAGE_STEPS,
          stage: formatMessage({ id: `applications.stage.${stage}` }),
        },
      })}
      className="grid grid-cols-3 gap-1"
    >
      {Array.from({ length: STAGE_STEPS }, (_, index) => (
        <span
          key={index}
          className={cn(
            "h-2.5 rounded-full",
            index < step ? barClassName[stage] : "bg-muted",
          )}
        />
      ))}
    </span>
  );
}
