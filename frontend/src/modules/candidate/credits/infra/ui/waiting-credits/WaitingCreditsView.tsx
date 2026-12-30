import { SmartphoneIcon } from "lucide-react";

import { MascotFace } from "@/components/mascot";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { PhoneNumberSheet } from "@/modules/candidate/profile/infra/ui/phone-number-sheet/PhoneNumberSheet";

import { GiftCard } from "../components/GiftCard";
import {
  useWaitingCredits,
  type WaitingCreditsBehavior,
} from "./useWaitingCredits";

/** UC-021 R12 : « 5 crédits offerts vous attendent », avec le bouton pour les recevoir. */
export function WaitingCreditsView({ note }: { note?: string }) {
  return <WaitingCreditsCard waiting={useWaitingCredits()} note={note} />;
}

export function WaitingCreditsCard({
  waiting,
  note,
}: {
  waiting: WaitingCreditsBehavior;
  /** Une phrase de plus, propre à l'écran. */
  note?: string;
}) {
  const { formatMessage } = useI18n();

  if (waiting.arrival === "arriving")
    return (
      <p
        role="status"
        className="surface flex items-center gap-3 p-3 font-semibold"
      >
        <MascotFace className="size-9 shrink-0" />
        {formatMessage({ id: "loading.welcomeCredits" })}
      </p>
    );
  if (waiting.arrival === "missing")
    return (
      <p role="status" className="surface p-3 text-sm">
        {formatMessage({ id: "credits.waiting.missing" })}
      </p>
    );
  if (waiting.count === 0) return null;

  return (
    <GiftCard
      title={formatMessage({
        id: "credits.waiting.title",
        values: { count: waiting.count },
      })}
      body={formatMessage({
        id: "credits.waiting.body",
        values: { count: waiting.count },
      })}
      note={note}
    >
      <Button
        type="button"
        variant="outline"
        className="w-full sm:w-auto"
        onClick={waiting.verify}
      >
        <SmartphoneIcon aria-hidden="true" />
        {formatMessage({ id: "credits.waiting.action" })}
      </Button>
      <PhoneNumberSheet
        key={waiting.isSheetOpen ? "open" : "closed"}
        open={waiting.isSheetOpen}
        onOpenChange={waiting.setSheetOpen}
        note={formatMessage({ id: "credits.waiting.once" })}
      />
    </GiftCard>
  );
}
