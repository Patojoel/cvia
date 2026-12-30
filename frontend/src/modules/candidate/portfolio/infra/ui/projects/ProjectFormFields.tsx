import { PlusIcon, XIcon } from "lucide-react";
import { useId, useState } from "react";

import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PORTFOLIO_LIMITS, type ProjectDraft } from "../../../models/Portfolio";
import { DescriptionAssistant } from "./DescriptionAssistant";
import type { ProjectFormBehavior } from "./useProjectForm";

type Props = { project: ProjectFormBehavior };

export function ProjectFormFields({ project }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  const { draft } = project.form;
  const change = (patch: Partial<ProjectDraft>) =>
    project.update({ draft: { ...draft, ...patch } });

  return (
    <>
      <Field invalid={project.problems.title}>
        <FieldLabel htmlFor={`${id}-title`}>
          {formatMessage({ id: "portfolio.project.title" })}
        </FieldLabel>
        <Input
          id={`${id}-title`}
          value={draft.title}
          maxLength={PORTFOLIO_LIMITS.title}
          aria-invalid={project.problems.title}
          onChange={(event) => change({ title: event.target.value })}
        />
        {project.problems.title && (
          <FieldError>
            {formatMessage({ id: "portfolio.project.titleRequired" })}
          </FieldError>
        )}
      </Field>
      <Field>
        <FieldLabel htmlFor={`${id}-description`}>
          {formatMessage({ id: "portfolio.project.description" })}
        </FieldLabel>
        <Textarea
          id={`${id}-description`}
          value={draft.description}
          maxLength={PORTFOLIO_LIMITS.description}
          onChange={(event) => change({ description: event.target.value })}
        />
      </Field>
      <DescriptionAssistant form={project.form} update={project.update} />
      <MoreDetails project={project} change={change} />
    </>
  );
}

function MoreDetails({
  project,
  change,
}: Props & { change: (patch: Partial<ProjectDraft>) => void }) {
  const { formatMessage } = useI18n();
  const id = useId();
  const { draft } = project.form;
  const [open, setOpen] = useState<string[]>([]);
  // Un lien refusé se montre, même replié.
  const value = project.problems.links.length > 0 ? ["more"] : open;

  return (
    <Accordion
      value={value}
      onValueChange={(next) => setOpen(next as string[])}
      className="shrink-0"
    >
      <AccordionItem value="more">
        <AccordionTrigger>
          {formatMessage({ id: "portfolio.project.more" })}
        </AccordionTrigger>
        <AccordionContent className="flex flex-col gap-3 text-foreground">
          {(["role", "year", "place"] as const).map((field) => (
            <Field key={field}>
              <FieldLabel htmlFor={`${id}-${field}`}>
                {formatMessage({ id: `portfolio.project.${field}` })}
              </FieldLabel>
              <Input
                id={`${id}-${field}`}
                value={draft[field]}
                maxLength={PORTFOLIO_LIMITS[field]}
                onChange={(event) => change({ [field]: event.target.value })}
              />
            </Field>
          ))}
          <fieldset className="flex flex-col gap-2">
            <legend className="mb-1 font-medium">
              {formatMessage({ id: "portfolio.project.links" })}
            </legend>
            <p id={`${id}-links`} className="text-xs text-muted-foreground">
              {formatMessage({ id: "portfolio.project.linkHint" })}
            </p>
            {draft.links.map((link, index) => {
              const invalid = project.problems.links.includes(index);
              return (
                <Field key={index} invalid={invalid}>
                  <div className="flex gap-2">
                    <Input
                      type="url"
                      inputMode="url"
                      autoCapitalize="none"
                      value={link}
                      maxLength={PORTFOLIO_LIMITS.link}
                      aria-label={formatMessage({
                        id: "portfolio.project.link",
                        values: { number: index + 1 },
                      })}
                      aria-describedby={`${id}-links`}
                      aria-invalid={invalid}
                      onChange={(event) =>
                        change({
                          links: draft.links.map((item, i) =>
                            i === index ? event.target.value : item,
                          ),
                        })
                      }
                    />
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="size-12 shrink-0"
                      aria-label={formatMessage({
                        id: "portfolio.project.removeLink",
                        values: { number: index + 1 },
                      })}
                      onClick={() =>
                        change({
                          links: draft.links.filter((_, i) => i !== index),
                        })
                      }
                    >
                      <XIcon aria-hidden="true" />
                    </Button>
                  </div>
                  {invalid && (
                    <FieldError>
                      {formatMessage({ id: "portfolio.project.linkInvalid" })}
                    </FieldError>
                  )}
                </Field>
              );
            })}
            {project.canAddLink && (
              <Button
                type="button"
                variant="outline"
                onClick={() => change({ links: [...draft.links, ""] })}
              >
                <PlusIcon aria-hidden="true" />
                {formatMessage({ id: "portfolio.project.addLink" })}
              </Button>
            )}
          </fieldset>
        </AccordionContent>
      </AccordionItem>
    </Accordion>
  );
}
