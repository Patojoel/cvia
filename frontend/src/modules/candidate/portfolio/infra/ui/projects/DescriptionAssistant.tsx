import { PenLineIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";
import { PaidRetry } from "@/modules/candidate/cvs/infra/ui/components/PaidRetry";

import type { ProjectForm } from "../../storage/portfolioLocalStorage";
import { useProjectDescription } from "./useProjectDescription";

/** UC-102 : sous le texte, le faire écrire pour 1 crédit. */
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
      <ActionError
        message={writing.failureMessage ?? writing.errorMessage}
        onRetry={writing.retry}
        isRetrying={writing.isRereading}
      />
      {writing.isUnreadable && (
        <Button variant="ghost" onClick={writing.dismiss}>
          {formatMessage({ id: "portfolio.assistant.keep" })}
        </Button>
      )}
      {writing.isShort ? (
        <TopUpAction
          variant="outline"
          className="w-full"
          aria-describedby={id}
        />
      ) : writing.paidRetry ? (
        <PaidRetry
          cost={writing.cost}
          sending={writing.isSending}
          onRetry={writing.paidRetry}
        />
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
          aria-describedby={id}
          onClick={writing.write}
        >
          <PenLineIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.assistant.title" })}
          <CreditPrice cost={writing.cost} />
        </Button>
      )}
      <p id={id} className="text-center text-xs text-muted-foreground">
        {formatMessage({
          id: writing.isShort
            ? "portfolio.assistant.notEnough"
            : writing.canWrite
              ? "portfolio.assistant.refund"
              : "portfolio.assistant.need",
        })}
      </p>
    </div>
  );
}
