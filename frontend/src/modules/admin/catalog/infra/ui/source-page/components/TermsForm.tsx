import { Button } from "@/components/ui/button";
import { Field, FieldHint, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { ModalActions } from "@/components/ui/modal";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import {
  NOTE_MAX,
  REVIEWER_MAX,
  TERMS_VERDICTS,
  type SourceControl,
  type TermsVerdict,
} from "../../../../models/SourceControl";
import { useTermsForm } from "./useTermsForm";

export function TermsForm({
  source,
  onSaved,
}: {
  source: SourceControl;
  onSaved: () => void;
}) {
  const { formatMessage } = useI18n();
  const form = useTermsForm(source, onSaved);

  return (
    <form onSubmit={form.submit} noValidate className="flex flex-col gap-3">
      <RadioGroup
        value={form.draft.verdict}
        onValueChange={(verdict) =>
          form.edit({ verdict: verdict as TermsVerdict })
        }
        aria-label={formatMessage({ id: "admin.source.terms.question" })}
        className="surface gap-0 overflow-hidden"
      >
        {TERMS_VERDICTS.map((verdict) => (
          <label
            key={verdict}
            className="flex min-h-13 items-center gap-3 px-3 py-2 text-sm not-last:border-b"
          >
            <RadioGroupItem value={verdict} />
            <span className="flex flex-col">
              <span className="font-medium">
                {formatMessage({ id: `admin.source.terms.${verdict}` })}
              </span>
              <span className="text-xs text-muted-foreground">
                {formatMessage({ id: `admin.source.terms.${verdict}.effect` })}
              </span>
            </span>
          </label>
        ))}
      </RadioGroup>

      <Field>
        <FieldLabel htmlFor="terms-reviewer">
          {formatMessage({ id: "admin.source.terms.reviewer" })}
        </FieldLabel>
        <Input
          id="terms-reviewer"
          autoComplete="name"
          maxLength={REVIEWER_MAX}
          value={form.draft.reviewerName}
          onChange={(event) => form.edit({ reviewerName: event.target.value })}
        />
      </Field>
      <Field>
        <FieldLabel htmlFor="terms-day">
          {formatMessage({ id: "admin.source.terms.day" })}
        </FieldLabel>
        <Input
          id="terms-day"
          type="date"
          max={form.today}
          value={form.draft.reviewedOn}
          onChange={(event) => form.edit({ reviewedOn: event.target.value })}
        />
      </Field>
      <Field>
        <FieldLabel htmlFor="terms-note">
          {formatMessage({ id: "admin.source.terms.note" })}
        </FieldLabel>
        <Textarea
          id="terms-note"
          maxLength={NOTE_MAX}
          value={form.draft.note}
          onChange={(event) => form.edit({ note: event.target.value })}
        />
      </Field>

      <WriteError error={form.error} onRetry={form.retry} />
      <ModalActions>
        {!form.canSend && (
          <FieldHint>
            {formatMessage({
              id: form.needsNote
                ? "admin.source.terms.needsNote"
                : "admin.source.terms.incomplete",
            })}
          </FieldHint>
        )}
        <Button
          type="submit"
          size="lg"
          disabled={!form.canSend}
          pendingLabel={
            form.isSending && formatMessage({ id: "admin.loading.save" })
          }
        >
          {formatMessage({ id: "admin.save" })}
        </Button>
      </ModalActions>
    </form>
  );
}
