import { GiftIcon } from "lucide-react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useOfferedCredits } from "./useOfferedCredits";

/** « Il vous reste 5 crédits offerts. », en une ligne, à côté d'un choix payant. */
export function OfferedCreditsLeft() {
  const { formatMessage } = useI18n();
  const offered = useOfferedCredits();

  return offered ? (
    <p className="flex items-center gap-2 text-[0.9375rem]">
      <GiftIcon aria-hidden="true" className="size-5 shrink-0 text-tile-gold" />
      {formatMessage({
        id: "credits.offered.left",
        values: { count: offered.count },
      })}
    </p>
  ) : null;
}
