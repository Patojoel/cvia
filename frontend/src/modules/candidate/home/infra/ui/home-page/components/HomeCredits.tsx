import { GiftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type {
  CreditEntry,
  MyCredits,
} from "../../../../../credits/models/MyCredits";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { useHomeCredits } from "./useHomeCredits";
import { useWelcomeBonusAnnouncement } from "./useWelcomeBonusAnnouncement";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/** Accueil (PRD E04, UC-021 R10) : le solde dans l'en-tête, qui mène à l'onglet Crédits. */
export function HomeCreditsPill() {
  const { formatMessage } = useI18n();
  const home = useHomeCredits();

  return (
    <Link
      to={candidatePaths.credits}
      className="inline-flex min-h-11 items-center rounded-full outline-none focus-visible:ring-3 focus-visible:ring-ring"
    >
      <Pill tone="highlight" className="px-3 py-2" aria-live="polite">
        {home.balance !== undefined
          ? formatMessage({
              id: "pages.home.balance.value",
              values: { count: home.balance },
            })
          : formatMessage({ id: "nav.credits" })}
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
    <section
      aria-labelledby="welcome-bonus-title"
      className="surface flex gap-3 p-3"
    >
      <GiftIcon
        aria-hidden="true"
        className="size-7.5 shrink-0 text-tile-gold"
      />
      <div className="space-y-1">
        <h2 id="welcome-bonus-title" className="text-base font-semibold">
          {formatMessage({
            id: "pages.home.welcomeBonus.title",
            values: { count: entry.amount },
          })}
        </h2>
        {entry.expiresAt && (
          <p className="text-sm text-muted-foreground">
            {formatMessage({
              id: "pages.home.welcomeBonus.body",
              values: { date: formatDate(entry.expiresAt, DATE_FORMAT) },
            })}
          </p>
        )}
      </div>
    </section>
  );
}
