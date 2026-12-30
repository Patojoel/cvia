import { CheckIcon, MailIcon, PencilLineIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { CoverLetterIllustration } from "@/components/illustrations";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import type { ApplyFlowBehavior } from "../useApplyFlow";
import { ApplyScreen, quietAction, StepLayout } from "./ApplyScreen";
import { useLetterStep, type LetterStepBehavior } from "./useLetterStep";

export function LetterStepView({ flow }: { flow: ApplyFlowBehavior }) {
  const { formatMessage } = useI18n();
  const letter = useLetterStep(flow);
  const isRead = letter.view === "read";
  return (
    <ApplyScreen header={flow.header} actions={<Actions letter={letter} />}>
      <StepLayout
        title={formatMessage({
          id: isRead
            ? "applications.apply.letter.title"
            : "applications.apply.letter.noneTitle",
        })}
        hint={formatMessage({
          id: isRead
            ? "applications.apply.letter.hint"
            : "applications.apply.letter.none",
        })}
      >
        {letter.view === "loading" && (
          <BlockLoader label={formatMessage({ id: "loading.letterOpen" })} />
        )}
        {letter.view === "writing" && (
          <BlockLoader
            mood="write"
            label={formatMessage({ id: "cvs.letter.writing.title" })}
          />
        )}
        {letter.view === "error" && (
          <QueryError
            error={letter.error}
            onRetry={letter.retry}
            isRetrying={letter.isRetrying}
          />
        )}
        {letter.view === "read" && (
          <article className="surface p-4 leading-relaxed break-words whitespace-pre-line">
            {letter.body}
          </article>
        )}
        {letter.view === "none" && (
          <div className="surface flex flex-col items-center gap-3 p-4 text-center">
            <CoverLetterIllustration />
            {letter.hasFailed && (
              <ActionError
                message={formatMessage({
                  id: "applications.apply.letter.failed",
                })}
              />
            )}
            <p className="text-sm text-muted-foreground">
              {formatMessage({
                id: letter.letterHref
                  ? "applications.apply.letter.writeHint"
                  : "applications.apply.letter.globalCv",
              })}
            </p>
          </div>
        )}
      </StepLayout>
    </ApplyScreen>
  );
}

function Actions({ letter }: { letter: LetterStepBehavior }) {
  const { formatMessage } = useI18n();

  if (letter.view === "read" && letter.letterHref)
    return (
      <>
        <Button size="lg" className="w-full" onClick={letter.join}>
          <CheckIcon aria-hidden="true" />
          {formatMessage({ id: "applications.apply.letter.confirm" })}
        </Button>
        <div className="flex gap-2">
          <Link
            to={letter.letterHref}
            onClick={letter.leave}
            className={buttonVariants({
              variant: "ghost",
              className: quietAction,
            })}
          >
            <PencilLineIcon aria-hidden="true" />
            {formatMessage({ id: "applications.apply.letter.correct" })}
          </Link>
          <Button variant="ghost" className={quietAction} onClick={letter.skip}>
            {formatMessage({ id: "applications.apply.letter.skip" })}
          </Button>
        </div>
      </>
    );

  return (
    <>
      <Button size="lg" className="w-full" onClick={letter.skip}>
        {formatMessage({ id: "applications.apply.letter.without" })}
      </Button>
      {letter.view === "none" &&
        (letter.letterHref === null ? (
          <Link
            to={letter.adaptHref}
            className={buttonVariants({
              variant: "ghost",
              className: quietAction,
            })}
          >
            {formatMessage({ id: "applications.choice.adapt" })}
          </Link>
        ) : letter.isShort ? (
          <>
            <TopUpAction variant="outline" className="w-full" />
            <p className="text-center text-xs text-muted-foreground">
              {letter.shortage}
            </p>
          </>
        ) : (
          <Link
            to={letter.letterHref}
            onClick={letter.leave}
            className={buttonVariants({
              variant: "ghost",
              className: quietAction,
            })}
          >
            <MailIcon aria-hidden="true" />
            {formatMessage({ id: "applications.apply.letter.write" })}
            <CreditPrice cost={letter.cost} />
          </Link>
        ))}
    </>
  );
}
