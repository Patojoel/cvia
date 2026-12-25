import { CheckIcon } from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { QueryError } from "@/components/ui/query-error";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../components/WriteError";
import { COMMENT_MAX } from "../../../models/creditCorrection";
import {
  CORRECTION_REASONS,
  type CorrectionReason,
} from "../../../models/SupportAccount";
import { SourceField } from "./components/SourceField";
import { useCorrectionPage } from "./useCorrectionPage";

/** A03 : ajouter ou retirer des crédits, avec un motif et un commentaire. */
export function CorrectionView() {
  const { formatMessage } = useI18n();
  const page = useCorrectionPage();

  if (page.isInitialLoading)
    return (
      <PageLoader label={formatMessage({ id: "admin.loading.account" })} />
    );
  if (page.isError)
    return <QueryError error={page.error} onRetry={page.retry} />;
  if (page.blocker)
    return (
      <p role="alert" className="surface p-3">
        {formatMessage({ id: `admin.correction.${page.blocker}` })}
      </p>
    );

  const { draft, issues } = page;

  return (
    <form
      onSubmit={page.submit}
      noValidate
      className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3"
    >
      <div className="surface flex flex-col gap-3 p-3">
        {page.available !== undefined && (
          <p className="text-sm text-muted-foreground">
            {formatMessage({
              id: "admin.correction.current",
              values: { count: page.available },
            })}
          </p>
        )}

        <Tabs
          value={draft.direction}
          onValueChange={(direction) =>
            page.edit({ direction: direction === "remove" ? "remove" : "add" })
          }
        >
          <TabsList
            aria-label={formatMessage({ id: "admin.correction.direction" })}
          >
            <TabsTrigger value="add">
              {formatMessage({ id: "admin.correction.add" })}
            </TabsTrigger>
            <TabsTrigger value="remove">
              {formatMessage({ id: "admin.correction.remove" })}
            </TabsTrigger>
          </TabsList>
        </Tabs>

        <Field invalid={!!issues.amount}>
          <FieldLabel htmlFor="correction-amount">
            {formatMessage({ id: "admin.correction.amount" })}
          </FieldLabel>
          <Input
            id="correction-amount"
            inputMode="numeric"
            autoComplete="off"
            value={draft.amount}
            onChange={(event) => page.edit({ amount: event.target.value })}
            aria-invalid={!!issues.amount || undefined}
            aria-describedby="correction-amount-help"
          />
          <FieldDescription id="correction-amount-help">
            {formatMessage({ id: "admin.correction.amountHelp" })}
          </FieldDescription>
          <FieldError>
            {issues.amount &&
              formatMessage({
                id: `admin.correction.issue.${issues.amount}`,
              })}
          </FieldError>
        </Field>

        <Field invalid={!!issues.reason}>
          <FieldLabel htmlFor="correction-reason">
            {formatMessage({ id: "admin.correction.reasonLabel" })}
          </FieldLabel>
          <NativeSelect
            id="correction-reason"
            value={draft.reason}
            onChange={(event) =>
              page.edit({
                reason: event.target.value as CorrectionReason | "",
              })
            }
            aria-invalid={!!issues.reason || undefined}
          >
            <NativeSelectOption value="">
              {formatMessage({ id: "admin.correction.choose" })}
            </NativeSelectOption>
            {CORRECTION_REASONS.map((reason) => (
              <NativeSelectOption key={reason} value={reason}>
                {formatMessage({ id: `admin.correction.reason.${reason}` })}
              </NativeSelectOption>
            ))}
          </NativeSelect>
          <FieldError>
            {issues.reason &&
              formatMessage({ id: "admin.correction.issue.required" })}
          </FieldError>
        </Field>

        {page.sources && (
          <SourceField
            sources={page.sources}
            value={draft.sourceId}
            invalid={!!issues.source}
            onChange={(sourceId) => page.edit({ sourceId })}
          />
        )}

        <Field invalid={!!issues.comment}>
          <FieldLabel htmlFor="correction-comment">
            {formatMessage({ id: "admin.correction.comment" })}
          </FieldLabel>
          <Textarea
            id="correction-comment"
            maxLength={COMMENT_MAX}
            value={draft.comment}
            onChange={(event) => page.edit({ comment: event.target.value })}
            aria-invalid={!!issues.comment || undefined}
            aria-describedby="correction-comment-help"
          />
          <FieldDescription id="correction-comment-help">
            {formatMessage({ id: "admin.correction.commentHelp" })}
          </FieldDescription>
          <FieldError>
            {issues.comment &&
              formatMessage({
                id: `admin.correction.issue.${issues.comment}`,
              })}
          </FieldError>
        </Field>
      </div>

      <p aria-live="polite" className="surface flex justify-between p-3">
        <span>{formatMessage({ id: "admin.correction.after" })}</span>
        <strong className="tabular-nums">
          {page.after === null || page.after < 0
            ? formatMessage({ id: "admin.correction.unknown" })
            : formatMessage({
                id: "admin.credits",
                values: { count: page.after },
              })}
        </strong>
      </p>

      {page.refusal ? (
        <p role="alert" className="surface p-3 text-sm text-destructive">
          {formatMessage({ id: `admin.correction.${page.refusal}` })}
        </p>
      ) : (
        <WriteError error={page.submitError} />
      )}

      <AppShellActionBar>
        <Button
          type="submit"
          size="lg"
          className="w-full md:w-auto"
          pendingLabel={
            page.isSubmitting && formatMessage({ id: "admin.loading.save" })
          }
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({ id: "admin.correction.save" })}
        </Button>
      </AppShellActionBar>
    </form>
  );
}
