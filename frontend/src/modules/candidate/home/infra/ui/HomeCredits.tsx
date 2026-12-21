import { ChevronRightIcon, CoinsIcon, GiftIcon } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { useGetMyCreditsQuery } from "../../../credits/infra/api/creditsApi";
import { creditsLocalStorage } from "../../../credits/infra/storage/creditsLocalStorage";
import {
  shouldRecheckSoon,
  welcomeBonusToAnnounce,
  type CreditEntry,
  type MyCredits,
} from "../../../credits/models/MyCredits";
import { CANDIDATE_ROUTES } from "../../../routes/candidateRoutes";

/** UC-020 R7 : délai avant de relire le solde d'un numéro tout juste vérifié. */
const RECHECK_DELAY_MS = 3000;

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/**
 * Accueil (PRD E04, UC-021 R10) : le solde, qui mène à l'onglet Crédits, et
 * le message des crédits de bienvenue, une seule fois (R11).
 */
export function HomeCredits() {
  const { formatMessage } = useI18n();
  const { data: me } = useGetMeQuery();
  const { data: credits, refetch } = useGetMyCreditsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const rechecked = useRef(false);

  useEffect(() => {
    if (!credits || !me || rechecked.current) return;
    if (!shouldRecheckSoon(credits, me.phoneNumber)) return;
    rechecked.current = true;
    const timer = setTimeout(() => void refetch(), RECHECK_DELAY_MS);
    return () => clearTimeout(timer);
  }, [credits, me, refetch]);

  return (
    <div className="space-y-3">
      {credits && me && (
        <WelcomeBonusAnnouncer key={me.id} userId={me.id} credits={credits} />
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
          {credits
            ? formatMessage({
                id: "pages.home.balance.value",
                values: { count: credits.balance },
              })
            : formatMessage({ id: "pages.home.balance.loading" })}
        </span>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 text-muted-foreground"
        />
      </Link>
    </div>
  );
}

/**
 * R11 : « déjà vu » se lit une fois, à l'arrivée sur l'accueil. Le message reste
 * affiché pendant cette visite, puis ne revient plus.
 */
function WelcomeBonusAnnouncer({
  userId,
  credits,
}: {
  userId: string;
  credits: MyCredits;
}) {
  const [alreadySeen] = useState(() =>
    creditsLocalStorage.isWelcomeBonusSeen(userId),
  );
  const bonus = welcomeBonusToAnnounce(credits, alreadySeen);

  useEffect(() => {
    if (bonus) creditsLocalStorage.setWelcomeBonusSeen(userId);
  }, [bonus, userId]);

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
