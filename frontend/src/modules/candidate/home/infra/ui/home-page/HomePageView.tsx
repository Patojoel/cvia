import { PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import {
  GuidedQuestionsIllustration,
  OfferLinkIllustration,
  TailorCvIllustration,
} from "@/components/illustrations";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ServiceStatusNotice } from "@/modules/system/status/infra/ui/service-status/ServiceStatusNotice";

import { CANDIDATE_ROUTES } from "../../../../routes/candidateRoutes";
import { HomeCredits } from "./components/HomeCredits";
import { PhoneReminder } from "./components/PhoneReminder";

const STEPS = [
  {
    value: "cv",
    titleId: "pages.home.step1.title",
    bodyId: "pages.home.step1.body",
    Illustration: GuidedQuestionsIllustration,
  },
  {
    value: "offer",
    titleId: "pages.home.step2.title",
    bodyId: "pages.home.step2.body",
    Illustration: OfferLinkIllustration,
  },
  {
    value: "tailored",
    titleId: "pages.home.step3.title",
    bodyId: "pages.home.step3.body",
    Illustration: TailorCvIllustration,
  },
] as const;

/** Accueil (PRD E04) : la promesse, les 3 étapes repliées, l'action principale en bas. */
export function HomePageView() {
  const { formatMessage } = useI18n();

  return (
    <section className="flex flex-1 flex-col gap-6">
      <ServiceStatusNotice />
      <PhoneReminder />
      <HomeCredits />

      <div className="flex items-center gap-3 rounded-2xl bg-primary/10 p-4">
        <TailorCvIllustration className="h-16 sm:h-24" />
        <div className="space-y-1">
          <h1 className="text-lg sm:text-2xl">
            {formatMessage({ id: "pages.home.heroTitle" })}
          </h1>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "pages.home.heroDescription" })}
          </p>
        </div>
      </div>

      <section className="space-y-3">
        <h2 className="text-lg">
          {formatMessage({ id: "pages.home.stepsTitle" })}
        </h2>
        <Accordion defaultValue={["cv"]}>
          {STEPS.map(({ value, titleId, bodyId, Illustration }, index) => (
            <AccordionItem key={value} value={value}>
              <AccordionTrigger>
                <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-primary/15 text-sm font-semibold text-primary">
                  {index + 1}
                </span>
                {formatMessage({ id: titleId })}
              </AccordionTrigger>
              <AccordionContent className="flex items-center gap-4">
                <Illustration className="h-20" />
                <p>{formatMessage({ id: bodyId })}</p>
              </AccordionContent>
            </AccordionItem>
          ))}
        </Accordion>
      </section>

      <AppShellActionBar>
        <Link
          to={`${CANDIDATE_ROUTES.base}/${CANDIDATE_ROUTES.newOffer}`}
          className={buttonVariants({
            size: "lg",
            className: "w-full md:w-auto md:px-8",
          })}
        >
          <PlusIcon aria-hidden="true" />
          {formatMessage({ id: "pages.home.cta" })}
        </Link>
      </AppShellActionBar>
    </section>
  );
}
