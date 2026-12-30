import { PencilLineIcon } from "lucide-react";
import type { ComponentType } from "react";

import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import {
  CV_SECTIONS,
  extrasCount,
  sectionCount,
  type CvSection,
} from "../../../models/CvSections";
import {
  improvableOf,
  improvementCost,
  isImprovableFilled,
  type ImprovableSection,
} from "../../../models/cvImprovement";
import {
  EducationsEditor,
  ExperiencesEditor,
  ExtrasEditor,
  IdentityEditor,
  InterestsEditor,
  LanguagesEditor,
  ProjectsEditor,
  SkillsEditor,
  SummaryField,
  VolunteeringEditor,
  type SectionProps,
} from "./sections";

const EDITORS: Record<CvSection, ComponentType<SectionProps>> = {
  identity: IdentityEditor,
  summary: SummaryField,
  experiences: ExperiencesEditor,
  educations: EducationsEditor,
  skills: SkillsEditor,
  languages: LanguagesEditor,
  projects: ProjectsEditor,
  volunteering: VolunteeringEditor,
  interests: InterestsEditor,
};

/** Vert : rempli ; orange : à compléter ou à vérifier. */
const statusTone = (isFlagged: boolean, count: number) =>
  isFlagged || count === 0 ? "warning" : "success";

/**
 * Le CV complet, section par section, repliées (E07, E08). Chaque section dit
 * combien elle a d'entrées, ou « À compléter » ; `flagged` marque celles à vérifier.
 */
export function CvDocumentEditor({
  document,
  onChange,
  flagged = [],
  defaultOpen = [],
  onImprove,
}: SectionProps & {
  flagged?: CvSection[];
  defaultOpen?: CvSection[];
  /** UC-047 : « Améliorer » sur les sections de texte (sans expériences ni diplômes). */
  onImprove?: (section: ImprovableSection) => void;
}) {
  const { formatMessage } = useI18n();
  return (
    <Accordion
      defaultValue={defaultOpen}
      multiple
      className="gap-3 overflow-visible rounded-none bg-transparent shadow-none"
    >
      {CV_SECTIONS.map((section) => {
        const Editor = EDITORS[section];
        const count = sectionCount(document, section);
        const improvable = onImprove ? improvableOf(section) : null;
        return (
          <AccordionItem
            key={section}
            value={section}
            className="surface overflow-hidden not-last:border-b-0"
          >
            <AccordionTrigger>
              <span className="flex flex-1 items-center justify-between gap-3 pr-2">
                <span>{formatMessage({ id: `cvs.sections.${section}` })}</span>
                <Pill tone={statusTone(flagged.includes(section), count)}>
                  {flagged.includes(section)
                    ? formatMessage({ id: "cvs.editor.toCheck" })
                    : count === 0
                      ? formatMessage({ id: "cvs.editor.toComplete" })
                      : section === "identity" || section === "summary"
                        ? formatMessage({ id: "cvs.editor.filled" })
                        : count}
                </Pill>
              </span>
            </AccordionTrigger>
            <AccordionContent>
              <div className="flex flex-col gap-3 pt-1 pb-1">
                {improvable && onImprove && (
                  <ImproveButton
                    section={improvable}
                    filled={isImprovableFilled(document, improvable)}
                    onImprove={onImprove}
                  />
                )}
                <Editor document={document} onChange={onChange} />
              </div>
            </AccordionContent>
          </AccordionItem>
        );
      })}
      <AccordionItem value="extras" className="surface overflow-hidden">
        <AccordionTrigger>
          <span className="flex flex-1 items-center justify-between gap-3 pr-2">
            <span>{formatMessage({ id: "cvs.sections.extras" })}</span>
            <Pill>
              {extrasCount(document) === 0
                ? formatMessage({ id: "cvs.editor.optional" })
                : extrasCount(document)}
            </Pill>
          </span>
        </AccordionTrigger>
        <AccordionContent>
          <div className="pt-1 pb-1">
            <ExtrasEditor document={document} onChange={onChange} />
          </div>
        </AccordionContent>
      </AccordionItem>
    </Accordion>
  );
}

function ImproveButton({
  section,
  filled,
  onImprove,
}: {
  section: ImprovableSection;
  filled: boolean;
  onImprove: (section: ImprovableSection) => void;
}) {
  const { formatMessage } = useI18n();
  if (!filled)
    return (
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "cvs.improve.fillFirst" })}
      </p>
    );
  return (
    <div className="flex flex-col gap-1">
      <Button
        type="button"
        variant="outline"
        className="h-11 self-start"
        onClick={() => onImprove(section)}
      >
        <PencilLineIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.improve.sectionButton" })}
        <CreditPrice cost={improvementCost([section])} />
      </Button>
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "cvs.improve.sectionHint" })}
      </p>
    </div>
  );
}
