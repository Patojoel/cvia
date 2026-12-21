import { CoinsIcon, GiftIcon } from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import { TopUpIllustration } from "@/components/illustrations";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { CreditEntry } from "../../models/MyCredits";
import { useGetMyCreditsQuery } from "../api/creditsApi";

/** Règles du PRD : prix affiché avant clic, gratuités, réservation puis débit ou remboursement (R8), paiement. */
const FAQ = ["what", "free", "fail", "topUp"] as const;

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/** Crédits (PRD E17, UC-021) : le solde, l'historique, puis les questions fréquentes. Les packs viendront avec UC-022. */
export function CreditsPageView() {
  const { formatMessage } = useI18n();
  const { data, error, isLoading, isFetching, refetch } = useGetMyCreditsQuery(
    undefined,
    { refetchOnMountOrArgChange: true },
  );

  return (
    <section className="flex flex-1 flex-col gap-6">
      {error ? (
        <QueryError
          error={error}
          onRetry={() => void refetch()}
          isRetrying={isFetching}
        />
      ) : (
        <>
          <div className="flex flex-col items-center gap-3 rounded-2xl border bg-card px-5 py-6 text-center">
            <TopUpIllustration />
            <p className="text-sm text-muted-foreground">
              {formatMessage({ id: "pages.credits.balanceLabel" })}
            </p>
            {isLoading || !data ? (
              <Skeleton className="h-8 w-32" />
            ) : (
              <h1 className="text-3xl font-semibold" aria-live="polite">
                {formatMessage({
                  id: "pages.credits.balanceValue",
                  values: { count: data.balance },
                })}
              </h1>
            )}
          </div>

          {data && (
            <ListGroup
              title={formatMessage({ id: "pages.credits.historyTitle" })}
            >
              {data.entries.length === 0 ? (
                <li className="px-4 py-4 text-sm text-muted-foreground">
                  {formatMessage({ id: "pages.credits.historyEmpty" })}
                </li>
              ) : (
                data.entries.map((entry) => (
                  <EntryRow key={entry.id} entry={entry} />
                ))
              )}
            </ListGroup>
          )}
        </>
      )}

      <section className="space-y-3">
        <h2 className="text-lg">
          {formatMessage({ id: "pages.credits.faqTitle" })}
        </h2>
        <Accordion>
          {FAQ.map((key) => (
            <AccordionItem key={key} value={key}>
              <AccordionTrigger>
                {formatMessage({ id: `pages.credits.faq.${key}.q` })}
              </AccordionTrigger>
              <AccordionContent>
                {formatMessage({ id: `pages.credits.faq.${key}.a` })}
              </AccordionContent>
            </AccordionItem>
          ))}
        </Accordion>
      </section>

      <AppShellActionBar>
        <div className="space-y-1 md:text-right">
          <Button
            size="lg"
            className="w-full md:w-auto md:px-8"
            disabled
            aria-describedby="credits-cta-hint"
          >
            {formatMessage({ id: "pages.credits.cta" })}
          </Button>
          <p
            id="credits-cta-hint"
            className="text-center text-xs text-muted-foreground md:text-right"
          >
            {formatMessage({ id: "common.comingSoon" })}
          </p>
        </div>
      </AppShellActionBar>
    </section>
  );
}

/** UC-021 R9 : date, nature, montant signé et, pour les crédits offerts, leur échéance. */
function EntryRow({ entry }: { entry: CreditEntry }) {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const Icon = entry.kind === "welcome_bonus" ? GiftIcon : CoinsIcon;
  const date = formatDate(entry.createdAt, DATE_FORMAT);
  const description = entry.expiresAt
    ? `${date} · ${formatMessage({
        id: "pages.credits.expiresOn",
        values: { date: formatDate(entry.expiresAt, DATE_FORMAT) },
      })}`
    : date;

  return (
    <li className="flex min-h-14 items-center gap-3 px-4 py-3 not-last:border-b">
      <Icon
        aria-hidden="true"
        className="size-5 shrink-0 text-muted-foreground"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-sm font-medium">
          {formatMessage({ id: `pages.credits.kinds.${entry.kind}` })}
        </span>
        <span className="text-xs text-muted-foreground">{description}</span>
      </span>
      <span
        className={
          entry.amount > 0
            ? "shrink-0 text-sm font-semibold text-primary"
            : "shrink-0 text-sm font-semibold"
        }
      >
        {formatNumber(entry.amount, { signDisplay: "always" })}
      </span>
    </li>
  );
}
