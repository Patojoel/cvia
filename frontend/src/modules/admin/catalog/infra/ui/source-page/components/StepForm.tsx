import { Button } from "@/components/ui/button";
import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { Field, FieldHint, FieldLabel } from "@/components/ui/field";
import { ModalActions } from "@/components/ui/modal";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import { REASON_MAX } from "../../../../models/SourceControl";
import { useStepForm, type StepChange } from "./useStepForm";

const REASONS = ["robots", "terms", "link", "old"] as const;

export function StepForm({
  sourceId,
  step,
  onSaved,
}: {
  sourceId: string;
  step: StepChange;
  onSaved: () => void;
}) {
  const { formatMessage } = useI18n();
  const form = useStepForm(sourceId, step, onSaved);
  const reasons = REASONS.map((reason) =>
    formatMessage({ id: `admin.source.discard.reason.${reason}` }),
  );

  return (
    <form onSubmit={form.submit} noValidate className="flex flex-col gap-3">
      <FieldHint>
        {formatMessage({ id: `admin.source.${step}.help` })}
      </FieldHint>
      {step === "discard" && (
        <ChoiceGroup
          aria-label={formatMessage({ id: "admin.source.discard.reasons" })}
          value={form.text}
          onChange={form.write}
          className="flex flex-wrap gap-2"
        >
          {reasons.map((reason) => (
            <Choice
              key={reason}
              value={reason}
              className="min-h-11 rounded-full border bg-card px-3.5 text-sm font-medium outline-none focus-visible:ring-3 focus-visible:ring-ring/50 data-pressed:bg-primary data-pressed:text-primary-foreground"
            >
              {reason}
            </Choice>
          ))}
        </ChoiceGroup>
      )}
      <Field>
        <FieldLabel htmlFor="step-text">
          {formatMessage({ id: `admin.source.${step}.text` })}
        </FieldLabel>
        <Textarea
          id="step-text"
          maxLength={REASON_MAX}
          value={form.text}
          onChange={(event) => form.write(event.target.value)}
        />
      </Field>

      <WriteError error={form.error} onRetry={form.retry} />
      <ModalActions>
        <Button
          type="submit"
          size="lg"
          variant={step === "discard" ? "destructive" : "default"}
          disabled={!form.canSend}
          pendingLabel={
            form.isSending && formatMessage({ id: "admin.loading.save" })
          }
        >
          {formatMessage({ id: `admin.source.${step}` })}
        </Button>
      </ModalActions>
    </form>
  );
}
