import { AppShellActionBar } from "@/components/app-shell";
import { TopUpIllustration } from "@/components/illustrations";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** Règles du PRD : prix affiché avant clic, gratuités, réservation puis débit ou remboursement (R8), paiement. */
const FAQ = ["what", "free", "fail", "topUp"] as const;

/** Crédits (PRD E17). Solde, packs et historique arriveront avec le module Billing. */
export function CreditsPageView() {
  const { formatMessage } = useI18n();

  return (
    <section className="flex flex-1 flex-col gap-6">
      <div className="flex flex-col items-center gap-3 rounded-2xl border bg-card px-5 py-6 text-center">
        <TopUpIllustration />
        <h1 className="text-xl">
          {formatMessage({ id: "pages.credits.emptyTitle" })}
        </h1>
        <p className="max-w-sm text-sm text-muted-foreground">
          {formatMessage({ id: "pages.credits.emptyBody" })}
        </p>
      </div>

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
            {formatMessage({ id: "common.afterSignIn" })}
          </p>
        </div>
      </AppShellActionBar>
    </section>
  );
}
