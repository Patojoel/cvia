import { Button } from "@/components/ui/button";
import { Field, FieldHint, FieldLabel } from "@/components/ui/field";
import { ModalActions } from "@/components/ui/modal";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import type { CatalogPosting } from "../../../../models/CatalogPosting";
import { REASON_MAX } from "../../../../models/SourceControl";
import { useRemovePosting } from "./useRemovePosting";

export function RemovePostingForm({
  posting,
  onRemoved,
}: {
  posting: CatalogPosting;
  onRemoved: () => void;
}) {
  const { formatMessage } = useI18n();
  const form = useRemovePosting(posting.id, onRemoved);

  return (
    <form onSubmit={form.submit} noValidate className="flex flex-col gap-3">
      <p className="text-sm font-medium wrap-anywhere">{posting.title}</p>
      <FieldHint>
        {formatMessage({ id: "admin.postings.remove.help" })}
      </FieldHint>
      <Field>
        <FieldLabel htmlFor="remove-reason">
          {formatMessage({ id: "admin.postings.remove.reason" })}
        </FieldLabel>
        <Textarea
          id="remove-reason"
          maxLength={REASON_MAX}
          value={form.reason}
          onChange={(event) => form.write(event.target.value)}
        />
      </Field>
      <WriteError error={form.error} onRetry={form.retry} />
      <ModalActions>
        <Button
          type="submit"
          size="lg"
          variant="destructive"
          disabled={!form.canSend}
          pendingLabel={
            form.isSending && formatMessage({ id: "admin.loading.save" })
          }
        >
          {formatMessage({ id: "admin.postings.remove" })}
        </Button>
      </ModalActions>
    </form>
  );
}
