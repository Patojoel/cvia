import { CoinsIcon, PenLineIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { BlockLoader } from "@/components/feedback/Loaders";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { NOTES_MAX } from "../../../../models/ProjectDescription";
import type { ProjectForm } from "../../../storage/portfolioLocalStorage";
import { useProjectDescription } from "../useProjectDescription";

/** UC-102 : sous la description, la faire écrire pour 1 crédit. */
export function DescriptionAssistant({
  form,
  update,
}: {
  form: ProjectForm;
  update: (patch: Partial<ProjectForm>) => void;
}) {
  const { formatMessage } = useI18n();
  const writing = useProjectDescription(form, update);
  const id = useId();

  return (
    <div className="flex flex-col gap-2">
      {writing.isWriting && (
        <BlockLoader
          mood="write"
          label={formatMessage({ id: "loading.projectDescription" })}
        />
      )}
      {writing.proposal && (
        <div className="surface flex flex-col gap-2 p-3">
          <h3 role="status" className="font-semibold">
            {formatMessage({ id: "portfolio.assistant.proposal" })}
          </h3>
          <p className="whitespace-pre-line">{writing.proposal}</p>
          <Button
            type="button"
            size="lg"
            onClick={() => writing.use(writing.proposal!)}
          >
            {formatMessage({ id: "portfolio.assistant.use" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            onClick={writing.dismiss}
          >
            {formatMessage({ id: "portfolio.assistant.keep" })}
          </Button>
        </div>
      )}
      {(writing.failureMessage || writing.errorMessage) && (
        <Alert variant="destructive">
          <AlertDescription className="flex flex-col items-start gap-2">
            {writing.failureMessage ?? writing.errorMessage}
            {writing.isUnreadable && (
              <>
                <Button variant="outline" onClick={writing.retryRead}>
                  {formatMessage({ id: "common.retry" })}
                </Button>
                <Button variant="ghost" onClick={writing.dismiss}>
                  {formatMessage({ id: "portfolio.assistant.keep" })}
                </Button>
              </>
            )}
          </AlertDescription>
        </Alert>
      )}
      <Accordion>
        <AccordionItem value="write">
          <AccordionTrigger>
            <PenLineIcon className="size-5 shrink-0" aria-hidden="true" />
            {formatMessage({ id: "portfolio.assistant.title" })}
          </AccordionTrigger>
          <AccordionContent className="flex flex-col gap-2">
            <label htmlFor={id} className="font-medium">
              {formatMessage({ id: "portfolio.assistant.notes" })}
            </label>
            <Textarea
              id={id}
              value={writing.notes}
              maxLength={NOTES_MAX}
              aria-describedby={`${id}-hint`}
              onChange={(event) => writing.changeNotes(event.target.value)}
            />
            <p id={`${id}-hint`} className="text-xs">
              {formatMessage({
                id: writing.hasTitle
                  ? "portfolio.assistant.notesHint"
                  : "portfolio.assistant.needTitle",
              })}
            </p>
            {writing.isShort ? (
              <Link
                to={writing.creditsHref}
                aria-describedby={`${id}-credit`}
                className={buttonVariants({
                  size: "lg",
                  variant: "outline",
                  className: "w-full",
                })}
              >
                <CoinsIcon aria-hidden="true" />
                {formatMessage({ id: "cvs.tailor.topUp" })}
              </Link>
            ) : (
              <Button
                type="button"
                size="lg"
                variant="outline"
                className="w-full"
                disabled={!writing.canWrite || writing.isWriting}
                pendingLabel={
                  writing.isSending &&
                  formatMessage({ id: "loading.projectDescriptionSend" })
                }
                aria-describedby={`${id}-hint ${id}-credit`}
                onClick={writing.write}
              >
                {formatMessage({ id: "portfolio.assistant.title" })}
                <Pill tone="highlight">
                  {formatMessage({
                    id: "cvs.cost",
                    values: { count: writing.cost },
                  })}
                </Pill>
              </Button>
            )}
            <p id={`${id}-credit`} className="text-center text-xs">
              {formatMessage({
                id: writing.isShort
                  ? "portfolio.assistant.notEnough"
                  : "portfolio.assistant.refund",
              })}
            </p>
          </AccordionContent>
        </AccordionItem>
      </Accordion>
    </div>
  );
}
