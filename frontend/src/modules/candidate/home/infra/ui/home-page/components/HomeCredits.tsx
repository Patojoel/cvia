import { PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { GiftCard } from "../../../../../credits/infra/ui/components/GiftCard";
import { useTopUpMethods } from "../../../../../credits/infra/ui/top-up/useTopUpMethods";
import type {
  CreditEntry,
  MyCredits,
} from "../../../../../credits/models/MyCredits";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { useHomeCredits } from "./useHomeCredits";
import { useWelcomeBonusAnnouncement } from "./useWelcomeBonusAnnouncement";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/** Accueil (PRD E04, UC-021 R10) : le solde dans l'en-tête, qui mène à la recharge (onglet Crédits). */
export function HomeCreditsPill() {
  const { formatMessage } = useI18n();
  const home = useHomeCredits();
  const topUp = useTopUpMethods();

  return (
    <Link
      to={candidatePaths.credits}
      className="inline-flex min-h-11 items-center rounded-full outline-none focus-visible:ring-3 focus-visible:ring-ring"
    >
      <Pill tone="highlight" className="gap-2 px-3 py-2">
        <span aria-live="polite">
          {home.balance !== undefined
            ? formatMessage({
                id: "pages.home.balance.value",
                values: { count: home.balance },
              })
            : formatMessage({ id: "nav.credits" })}
        </span>
        {topUp.isOpen && (
          <span className="flex items-center gap-1 border-l border-current/30 pl-2">
            <PlusIcon className="size-3.5" strokeWidth={3} aria-hidden="true" />
            {formatMessage({ id: "credits.topUpShort" })}
          </span>
        )}
      </Pill>
    </Link>
  );
}

/** UC-021 R11 : le message des crédits de bienvenue, une seule fois. */
export function WelcomeBonus() {
  const home = useHomeCredits();
  return home.credits && home.userId ? (
    <WelcomeBonusAnnouncer
      key={home.userId}
      userId={home.userId}
      credits={home.credits}
    />
  ) : null;
}

function WelcomeBonusAnnouncer({
  userId,
  credits,
}: {
  userId: string;
  credits: MyCredits;
}) {
  const bonus = useWelcomeBonusAnnouncement(userId, credits);

  return bonus ? <WelcomeBonusNotice entry={bonus} /> : null;
}

function WelcomeBonusNotice({ entry }: { entry: CreditEntry }) {
  const { formatMessage, formatDate } = useI18n();

  return (
    <GiftCard
      title={formatMessage({
        id: "pages.home.welcomeBonus.title",
        values: { count: entry.amount },
      })}
      body={
        entry.expiresAt
          ? formatMessage({
              id: "pages.home.welcomeBonus.body",
              values: { date: formatDate(entry.expiresAt, DATE_FORMAT) },
            })
          : undefined
      }
    />
  );
}
