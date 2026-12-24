import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { TailoredCvBadge } from "../../../models/TailoredCv";

/** L'étiquette d'un CV adapté : en préparation, échec, ou son score. */
export function TailoredCvPill({ badge }: { badge: TailoredCvBadge }) {
  const { formatMessage } = useI18n();
  return (
    <Pill tone={badge.tone}>
      {badge.kind === "score"
        ? formatMessage({ id: "cvs.score", values: { score: badge.score } })
        : formatMessage({ id: `cvs.tailored.badge.${badge.kind}` })}
    </Pill>
  );
}
