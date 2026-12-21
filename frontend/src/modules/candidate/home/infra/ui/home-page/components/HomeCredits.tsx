import { ChevronRightIcon, CoinsIcon, GiftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type {
  CreditEntry,
  MyCredits,
} from "../../../../../credits/models/MyCredits";
import { CANDIDATE_ROUTES } from "../../../../../routes/candidateRoutes";
import { useHomeCredits } from "./useHomeCredits";
import { useWelcomeBonusAnnouncement } from "./useWelcomeBonusAnnouncement";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/**
 * Accueil (PRD E04, UC-021 R10) : le solde, qui mène à l'onglet Crédits, et
 * le message des crédits de bienvenue, une seule fois (R11).
 */
export function HomeCredits() {
  const { formatMessage } = useI18n();
  const home = useHomeCredits();

  return (
    <div className="space-y-3">
      {home.credits && home.userId && (
        <WelcomeBonusAnnouncer
          key={home.userId}
          userId={home.userId}
          credits={home.credits}
        />
      )}

      <Link
        to={`${CANDIDATE_ROUTES.base}/${CANDIDATE_ROUTES.credits}`}
        className="flex min-h-14 items-center gap-3 rounded-xl border bg-card px-4 py-3 hover:bg-muted/60 focus-visible:bg-muted"
      >
        <CoinsIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-primary"
        />
        <span className="flex-1 text-sm font-medium">
          {formatMessage({ id: "pages.home.balance.label" })}
        </span>
        <span className="text-sm text-muted-foreground" aria-live="polite">
          {home.balance !== undefined
            ? formatMessage({
                id: "pages.home.balance.value",
                values: { count: home.balance },
              })
            : formatMessage({
                id: home.isUnavailable
                  ? "pages.home.balance.unavailable"
                  : "pages.home.balance.loading",
              })}
        </span>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 text-muted-foreground"
        />
      </Link>
    </div>
  );
}

/** R11 : le message des crédits de bienvenue, une seule fois. */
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
      className="flex gap-3 rounded-2xl border border-primary/30 bg-primary/10 p-4"
    >
      <GiftIcon aria-hidden="true" className="size-5 shrink-0 text-primary" />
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
