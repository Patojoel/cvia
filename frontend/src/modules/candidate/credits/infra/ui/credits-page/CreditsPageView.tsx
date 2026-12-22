import { WalletIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { TopUpIllustration } from "@/components/illustrations";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { buttonVariants } from "@/components/ui/button";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CreditPacksSection } from "./components/CreditPacksSection";
import { EntryRow } from "./components/EntryRow";
import { useCreditsPage } from "./useCreditsPage";

/** Règles du PRD : prix affiché avant clic, gratuités, réservation puis débit ou remboursement (R8), paiement. */
const FAQ = ["what", "free", "fail", "topUp"] as const;

/** Crédits (PRD E17) : le solde (UC-021), les packs du pays (UC-022), l'historique, puis les questions fréquentes. */
export function CreditsPageView() {
  const { formatMessage, formatDate } = useI18n();
  const page = useCreditsPage();
  const data = page.credits;

  return (
    <section className="flex flex-1 flex-col gap-6">
      {page.isError ? (
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-6">
          <div className="flex flex-col items-center gap-3 rounded-2xl border bg-card px-4 py-4 text-center">
            <TopUpIllustration />
            <p className="text-sm text-muted-foreground">
              {formatMessage({ id: "pages.credits.balanceLabel" })}
            </p>
            {page.isInitialLoading || !data ? (
              <Skeleton className="h-8 w-32" />
            ) : (
              <h1 className="text-3xl font-semibold" aria-live="polite">
                {formatMessage({
                  id: "pages.credits.balanceValue",
                  values: { count: data.balance },
                })}
              </h1>
            )}
            {page.offered && (
              <p className="text-sm text-muted-foreground">
                {formatMessage({
                  id: "pages.credits.offeredReminder",
                  values: {
                    count: page.offered.count,
                    date: formatDate(page.offered.expiresAt, {
                      day: "numeric",
                      month: "long",
                      year: "numeric",
                    }),
                  },
                })}
              </p>
            )}
          </div>

          <CreditPacksSection />

          {data && (
            <ListGroup
              title={formatMessage({ id: "pages.credits.historyTitle" })}
            >
              {page.isEmpty ? (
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
        </Busy>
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

      {page.topUpPath && (
        <AppShellActionBar>
          <Link
            to={page.topUpPath}
            className={buttonVariants({
              size: "lg",
              className: "w-full md:w-auto md:px-8",
            })}
          >
            <WalletIcon aria-hidden="true" />
            {formatMessage({ id: "pages.credits.cta" })}
          </Link>
        </AppShellActionBar>
      )}
    </section>
  );
}
