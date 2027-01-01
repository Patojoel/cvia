import { AppShellHero } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { MascotFace } from "@/components/mascot";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ReferralRow } from "@/modules/candidate/referral/infra/ui/referral-entry/ReferralRow";

import { WaitingCreditsView } from "../waiting-credits/WaitingCreditsView";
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
    <section className="flex flex-col gap-3 md:gap-4">
      {page.isError ? (
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3 md:gap-4">
          <AppShellHero className="items-center gap-0.5 text-center text-sm md:rounded-[1.125rem] md:bg-card md:p-4 md:shadow-(--surface-shadow)">
            <p>{formatMessage({ id: "pages.credits.balanceLabel" })}</p>
            {page.isInitialLoading || !data ? (
              <p
                role="status"
                className="flex h-12 items-center gap-2 text-base font-semibold"
              >
                <MascotFace className="size-9" />
                {formatMessage({ id: "loading.credits" })}
              </p>
            ) : (
              <p
                className="text-[2rem] leading-tight font-semibold"
                aria-live="polite"
              >
                {formatMessage({
                  id: "pages.credits.balanceValue",
                  values: { count: data.balance },
                })}
              </p>
            )}
            {page.offered && (
              <p>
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
          </AppShellHero>

          <WaitingCreditsView />

          <CreditPacksSection />

          <ListGroup>
            <ReferralRow />
          </ListGroup>

          {data && (
            <ListGroup
              title={formatMessage({ id: "pages.credits.historyTitle" })}
            >
              {page.isEmpty ? (
                <li className="p-3 text-sm text-muted-foreground">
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

      <Accordion>
        <AccordionItem value="faq">
          <AccordionTrigger className="text-[0.9375rem]">
            {formatMessage({ id: "pages.credits.faqTitle" })}
          </AccordionTrigger>
          <AccordionContent className="px-0 pb-0">
            <Accordion className="rounded-none border-t shadow-none">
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
          </AccordionContent>
        </AccordionItem>
      </Accordion>
    </section>
  );
}
