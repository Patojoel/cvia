import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldHint,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { ModalActions } from "@/components/ui/modal";
import { SelectOptions } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import {
  ACCESS_MAX,
  READING_MODES,
  type SourceControl,
} from "../../../../models/SourceControl";
import { useAccessForm } from "./useAccessForm";

export function AccessForm({
  source,
  onSaved,
}: {
  source: SourceControl;
  onSaved: () => void;
}) {
  const { formatMessage } = useI18n();
  const form = useAccessForm(source, onSaved);

  return (
    <form onSubmit={form.submit} noValidate className="flex flex-col gap-3">
      <Field>
        <FieldLabel htmlFor="source-list">
          {formatMessage({ id: "admin.source.listUrl" })}
        </FieldLabel>
        <Input
          id="source-list"
          type="url"
          inputMode="url"
          autoComplete="off"
          maxLength={ACCESS_MAX.listUrl}
          value={form.draft.listUrl}
          onChange={(event) => form.edit({ listUrl: event.target.value })}
          aria-describedby="source-list-help"
        />
        <FieldDescription id="source-list-help">
          {formatMessage({
            id: form.losesRobots
              ? "admin.source.listUrl.changed"
              : "admin.source.listUrl.help",
          })}
        </FieldDescription>
      </Field>

      <Field>
        <FieldLabel htmlFor="source-mode">
          {formatMessage({ id: "admin.source.mode" })}
        </FieldLabel>
        <SelectOptions
          id="source-mode"
          value={form.draft.mode}
          onChange={(mode) => form.edit({ mode })}
          options={(["", ...READING_MODES] as const).map((mode) => ({
            value: mode,
            label: formatMessage({ id: `admin.source.mode.${mode || "none"}` }),
          }))}
          aria-describedby="source-mode-help"
        />
        <FieldDescription id="source-mode-help">
          {formatMessage({
            id: form.isUnreadableMode
              ? "admin.source.mode.unreadable"
              : "admin.source.mode.help",
          })}
        </FieldDescription>
      </Field>

      <FieldHint>{formatMessage({ id: "admin.source.optional" })}</FieldHint>
      <Field>
        <FieldLabel htmlFor="source-platform">
          {formatMessage({ id: "admin.source.platform" })}
        </FieldLabel>
        <Input
          id="source-platform"
          autoComplete="off"
          maxLength={ACCESS_MAX.platform}
          value={form.draft.platform}
          onChange={(event) => form.edit({ platform: event.target.value })}
        />
      </Field>
      <Field>
        <FieldLabel htmlFor="source-filter">
          {formatMessage({ id: "admin.source.linkFilter" })}
        </FieldLabel>
        <Input
          id="source-filter"
          autoComplete="off"
          maxLength={ACCESS_MAX.linkFilter}
          value={form.draft.linkFilter}
          onChange={(event) => form.edit({ linkFilter: event.target.value })}
        />
      </Field>
      {(form.draft.mode === "api" || form.draft.requestBody !== "") && (
        <Field>
          <FieldLabel htmlFor="source-body">
            {formatMessage({ id: "admin.source.requestBody" })}
          </FieldLabel>
          <Textarea
            id="source-body"
            maxLength={ACCESS_MAX.requestBody}
            spellCheck={false}
            value={form.draft.requestBody}
            onChange={(event) => form.edit({ requestBody: event.target.value })}
          />
        </Field>
      )}

      {form.stopsReading && (
        <FieldHint role="status">
          {formatMessage({ id: "admin.source.access.stops" })}
        </FieldHint>
      )}
      <WriteError error={form.error} onRetry={form.retry} />
      <ModalActions>
        <Button
          type="submit"
          size="lg"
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
