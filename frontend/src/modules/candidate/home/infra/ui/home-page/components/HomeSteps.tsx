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
import { useI18n } from "@/lib/i18n/hooks/useI18n";

const STEPS = [
  { key: "step1", Illustration: GuidedQuestionsIllustration },
  { key: "step2", Illustration: OfferLinkIllustration },
  { key: "step3", Illustration: TailorCvIllustration },
] as const;

/** « Comment ça marche » : replié, ouvert seulement pour qui commence. */
export function HomeSteps({ defaultOpen }: { defaultOpen: boolean }) {
  const { formatMessage } = useI18n();
  return (
    <Accordion defaultValue={defaultOpen ? ["steps"] : []}>
      <AccordionItem value="steps">
        <AccordionTrigger className="text-[0.9375rem]">
          {formatMessage({ id: "pages.home.stepsTitle" })}
        </AccordionTrigger>
        <AccordionContent>
          <ol className="grid gap-3 md:grid-cols-3">
            {STEPS.map(({ key, Illustration }, index) => (
              <li key={key} className="flex items-center gap-3 md:items-start">
                <Illustration className="h-16" />
                <div className="flex flex-col gap-0.5">
                  <h3 className="text-sm font-semibold text-foreground">
                    {index + 1}.{" "}
                    {formatMessage({ id: `pages.home.${key}.title` })}
                  </h3>
                  <p className="text-[0.8125rem]">
                    {formatMessage({ id: `pages.home.${key}.body` })}
                  </p>
                </div>
              </li>
            ))}
          </ol>
        </AccordionContent>
      </AccordionItem>
    </Accordion>
  );
}
