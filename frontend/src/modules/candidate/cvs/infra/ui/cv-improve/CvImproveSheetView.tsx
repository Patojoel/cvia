import { CheckIcon, PencilLineIcon, Repeat2Icon, XIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { TaskLoader } from "@/components/feedback/Loaders";
import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Switch } from "@/components/ui/switch";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { PaidRetry } from "../components/PaidRetry";
import { IMPROVEMENT_TONES } from "../../../models/cvImprovement";
import type { CvImproveBehavior } from "./useCvImprove";

/**
 * E13 : la feuille du bas d'une amélioration par l'IA. Demander (ton, consigne,
 * coût), attendre, puis comparer avant et après et garder ce qui plaît.
 */
export function CvImproveSheetView({
  improve,
}: {
  improve: CvImproveBehavior;
}) {
  const { formatMessage } = useI18n();
  const subject = formatMessage({
    id:
      improve.subject === "wholeCv"
        ? "cvs.improve.wholeCv"
        : `cvs.improve.sections.${improve.subject}`,
  });

  return (
    <Sheet
      open={improve.isOpen}
      onOpenChange={(open) => {
        if (!open) improve.close();
      }}
    >
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[90dvh] max-w-2xl overflow-y-auto rounded-t-2xl"
      >
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.improve.title", values: { subject } })}
          </SheetTitle>
          <SheetDescription>
            {improve.phase !== "closed" &&
              formatMessage({ id: `cvs.improve.text.${improve.phase}` })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-4 px-4 pb-6">
          {improve.phase === "configure" && <Configure improve={improve} />}
          {improve.phase === "waiting" && (
            <TaskLoader
              mood="write"
              label={formatMessage({ id: "loading.improve" })}
              hint={formatMessage({ id: "cvs.improve.waiting" })}
            />
          )}
          {improve.phase === "failed" && (
            <>
              {improve.failure === "read" ? (
                <ActionError
                  message={improve.failedMessage}
                  onRetry={improve.reread}
                  isRetrying={improve.isRereading}
                />
              ) : (
                <>
                  <ActionError message={improve.failedMessage} />
                  <PaidRetry
                    cost={improve.cost}
                    sending={improve.pending}
                    onRetry={improve.startAgain}
                  />
                </>
              )}
              <Button
                type="button"
                size="lg"
                variant="outline"
                onClick={improve.close}
              >
                <XIcon aria-hidden="true" />
                {formatMessage({ id: "common.close" })}
              </Button>
            </>
          )}
          {improve.phase === "result" && <Result improve={improve} />}
        </div>
      </SheetContent>
    </Sheet>
  );
}

function Configure({ improve }: { improve: CvImproveBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <>
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium">
          {formatMessage({ id: "cvs.improve.tone" })}
        </legend>
        <ChoiceGroup
          aria-label={formatMessage({ id: "cvs.improve.tone" })}
          value={improve.tone}
          onChange={improve.chooseTone}
          className="flex flex-wrap gap-2"
        >
          {IMPROVEMENT_TONES.map((tone) => (
            <Choice
              key={tone}
              value={tone}
              className="h-11 rounded-full border bg-card px-4 text-sm transition-colors outline-none focus-visible:ring-3 focus-visible:ring-ring/40 data-pressed:border-primary data-pressed:bg-primary data-pressed:text-primary-foreground"
            >
              {formatMessage({ id: `cvs.improve.tones.${tone}` })}
            </Choice>
          ))}
        </ChoiceGroup>
      </fieldset>

      <label className="flex flex-col gap-2">
        <span className="text-sm font-medium">
          {formatMessage({ id: "cvs.improve.instruction" })}
        </span>
        <Textarea
          value={improve.instruction}
          maxLength={improve.maxInstruction}
          rows={3}
          placeholder={formatMessage({
            id: "cvs.improve.instructionPlaceholder",
          })}
          onChange={(event) => improve.changeInstruction(event.target.value)}
        />
        <span className="text-right text-xs text-muted-foreground">
          {improve.instruction.length} / {improve.maxInstruction}
        </span>
      </label>

      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.improve.promise" })}
      </p>

      <ActionError
        message={improve.errorMessage}
        onRetry={improve.retryAction}
      />

      {improve.canAfford ? (
        <Button
          pendingLabel={
            improve.pending && formatMessage({ id: "loading.improve" })
          }
          type="button"
          size="lg"
          disabled={improve.pending}
          onClick={improve.start}
        >
          <PencilLineIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.improve.start" })}
          <CreditPrice cost={improve.cost} />
        </Button>
      ) : (
        <>
          <p className="text-sm">
            {formatMessage({
              id: "cvs.improve.notEnough",
              values: { credits: improve.cost },
            })}
          </p>
          <TopUpAction />
        </>
      )}
      {improve.balance !== null && (
        <p className="text-center text-xs text-muted-foreground">
          {formatMessage({
            id: "cvs.improve.balance",
            values: { balance: improve.balance },
          })}
        </p>
      )}
    </>
  );
}

function Result({ improve }: { improve: CvImproveBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <>
      <ul className="flex flex-col gap-4">
        {improve.rows.map((row) => (
          <li key={row.section} className="surface p-3">
            <div className="flex min-h-11 items-center justify-between gap-3">
              <span className="font-medium">
                {formatMessage({ id: `cvs.improve.rows.${row.section}` })}
              </span>
              <label className="flex items-center gap-2 text-sm">
                {formatMessage({ id: "cvs.improve.keepSection" })}
                <Switch
                  checked={row.kept}
                  onCheckedChange={() => improve.toggle(row.section)}
                />
              </label>
            </div>
            <p className="mt-2 text-xs font-medium text-muted-foreground">
              {formatMessage({ id: "cvs.improve.before" })}
            </p>
            <p className="text-sm whitespace-pre-line text-muted-foreground">
              {row.before}
            </p>
            <p className="mt-3 text-xs font-medium">
              {formatMessage({ id: "cvs.improve.after" })}
            </p>
            <p className="text-sm whitespace-pre-line">{row.after}</p>
          </li>
        ))}
      </ul>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.improve.keepNote" })}
      </p>
      <Button
        type="button"
        size="lg"
        disabled={improve.keptCount === 0}
        onClick={improve.keep}
      >
        <CheckIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.improve.keep" })}
      </Button>
      {improve.hasOtherProposal && (
        <Button
          type="button"
          size="lg"
          variant="outline"
          onClick={improve.showOtherProposal}
        >
          <Repeat2Icon aria-hidden="true" />
          {formatMessage({ id: "cvs.improve.other" })}
        </Button>
      )}
      <Button type="button" size="lg" variant="ghost" onClick={improve.close}>
        <XIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.improve.discard" })}
      </Button>
    </>
  );
}
