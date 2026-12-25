import { CheckIcon } from "lucide-react";
import { useParams } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { QueryError } from "@/components/ui/query-error";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { ConfirmSheet } from "../../../../components/ConfirmSheet";
import { WriteError } from "../../../../components/WriteError";
import { PACK_NAME_MAX, type PackDraft } from "../../../models/AdminCreditPack";
import { usePackForm, type PackFormBehavior } from "./usePackForm";

/** A04 : un nouveau pack, ou la modification d'un pack. */
export function PackFormView() {
  const { packId = "new" } = useParams();
  // Un formulaire neuf par pack : rien de la saisie précédente ne reste.
  return <PackForm key={packId} />;
}

function PackForm() {
  const { formatMessage } = useI18n();
  const form = usePackForm();

  if (form.isLoading)
    return <PageLoader label={formatMessage({ id: "admin.loading.packs" })} />;
  if (form.isError)
    return <QueryError error={form.error} onRetry={form.retry} />;
  if (form.isMissing)
    return (
      <p role="alert" className="surface p-3">
        {formatMessage({ id: "admin.errors.CREDIT_PACK_NOT_FOUND" })}
      </p>
    );

  return (
    <form
      onSubmit={form.submit}
      noValidate
      className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3"
    >
      <div className="surface flex flex-col gap-3 p-3">
        <PackField form={form} name="nameFr" label="admin.pack.nameFr" />
        <PackField form={form} name="nameEn" label="admin.pack.nameEn" />
        <PackField form={form} name="credits" label="admin.pack.credits" />
        <PackField form={form} name="price" label="admin.pack.price" />
        {!form.isNew && (
          <PackField form={form} name="position" label="admin.pack.position" />
        )}
      </div>

      <Preview form={form} />

      {form.saved && (
        <Alert role="status">
          <AlertDescription>
            {formatMessage({ id: "admin.saved" })}
          </AlertDescription>
        </Alert>
      )}
      <WriteError error={form.saveError} />

      {form.isNew ? (
        <p className="px-1 text-[0.8125rem] text-muted-foreground">
          {formatMessage({ id: "admin.pack.startsWithdrawn" })}
        </p>
      ) : (
        <Availability form={form} />
      )}

      <AppShellActionBar>
        <Button
          type="submit"
          size="lg"
          className="w-full md:w-auto"
          pendingLabel={
            form.isSubmitting && formatMessage({ id: "admin.loading.save" })
          }
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({
            id: form.isNew ? "admin.pack.create" : "admin.save",
          })}
        </Button>
      </AppShellActionBar>

      <ConfirmSheet
        open={form.confirmingWithdrawal}
        title={formatMessage({ id: "admin.pack.lastTitle" })}
        description={formatMessage({
          id: "admin.pack.lastDescription",
          values: { country: form.admin.name },
        })}
        confirmLabel={formatMessage({ id: "admin.closeTopUp" })}
        cancelLabel={formatMessage({ id: "admin.pack.keep" })}
        pendingLabel={
          form.isChangingSale && formatMessage({ id: "admin.loading.save" })
        }
        onConfirm={form.confirmWithdrawal}
        onCancel={form.cancelWithdrawal}
      />
    </form>
  );
}

function PackField({
  form,
  name,
  label,
}: {
  form: PackFormBehavior;
  name: keyof PackDraft;
  label:
    | "admin.pack.nameFr"
    | "admin.pack.nameEn"
    | "admin.pack.credits"
    | "admin.pack.price"
    | "admin.pack.position";
}) {
  const { formatMessage } = useI18n();
  const id = `pack-${name}`;
  const isInvalid = !!form.issues[name];
  const isText = name === "nameFr" || name === "nameEn";
  const help =
    name === "credits" || name === "price" || name === "position"
      ? (`admin.pack.help.${name}` as const)
      : null;

  return (
    <Field invalid={isInvalid}>
      <FieldLabel htmlFor={id}>
        {formatMessage({ id: label })}
        {name === "price" && ` (${form.currency})`}
      </FieldLabel>
      <Input
        id={id}
        autoComplete="off"
        inputMode={isText ? "text" : name === "price" ? "decimal" : "numeric"}
        maxLength={isText ? PACK_NAME_MAX : undefined}
        value={form.draft[name]}
        onChange={(event) => form.edit({ [name]: event.target.value })}
        aria-invalid={isInvalid || undefined}
        aria-describedby={help ? `${id}-help` : undefined}
      />
      {help && (
        <FieldDescription id={`${id}-help`}>
          {formatMessage({ id: help })}
        </FieldDescription>
      )}
      <FieldError>
        {isInvalid && formatMessage({ id: `admin.pack.issue.${name}` })}
      </FieldError>
    </Field>
  );
}

/** UC-077 R3 : le pack comme le candidat le verra, avec le prix par crédit. */
function Preview({ form }: { form: PackFormBehavior }) {
  const { formatMessage, formatNumber, language } = useI18n();
  const { preview, currency, draft } = form;
  const money = (value: number) =>
    formatNumber(value, { style: "currency", currency });

  return (
    <div aria-live="polite" className="surface flex flex-col gap-1 p-3">
      <h2 className="text-sm text-muted-foreground">
        {formatMessage({ id: "admin.pack.preview" })}
      </h2>
      {preview ? (
        <>
          <p className="font-semibold break-words">
            {language === "En" ? draft.nameEn : draft.nameFr}
          </p>
          <p className="text-lg font-semibold tabular-nums">
            {formatMessage({
              id: "admin.credits",
              values: { count: preview.credits },
            })}
            {" · "}
            {money(preview.price)}
          </p>
          <p className="text-sm">
            {formatMessage({
              id: "admin.pack.perCredit",
              values: { price: money(preview.pricePerCredit) },
            })}
          </p>
        </>
      ) : (
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "admin.pack.previewEmpty" })}
        </p>
      )}
    </div>
  );
}

/** Mise en avant et mise en vente : chaque geste s'enregistre tout de suite. */
function Availability({ form }: { form: PackFormBehavior }) {
  const { formatMessage } = useI18n();
  if (!form.pack) return null;

  return (
    <div className="surface flex flex-col gap-3 p-3">
      <label className="flex min-h-11 items-center justify-between gap-3">
        <span className="flex flex-col">
          <span className="text-sm font-medium">
            {formatMessage({ id: "admin.pack.featured" })}
          </span>
          <span
            id="pack-featured-help"
            className="text-xs text-muted-foreground"
          >
            {formatMessage({ id: "admin.pack.featuredHelp" })}
          </span>
        </span>
        <Switch
          checked={form.isFeatured}
          disabled={form.isFeaturing || form.isStale}
          onCheckedChange={form.toggleFeatured}
          aria-describedby="pack-featured-help"
        />
      </label>
      <WriteError error={form.featureError} />

      <p className="text-[0.8125rem] text-muted-foreground">
        {formatMessage({ id: "admin.pack.priceNotice" })}
      </p>
      <Button
        type="button"
        size="lg"
        variant="outline"
        disabled={form.isStale}
        pendingLabel={
          form.isChangingSale &&
          !form.confirmingWithdrawal &&
          formatMessage({ id: "admin.loading.save" })
        }
        onClick={form.pack.isOnSale ? form.withdraw : form.putOnSale}
      >
        {formatMessage({
          id: form.pack.isOnSale ? "admin.pack.withdraw" : "admin.pack.sell",
        })}
      </Button>
      <WriteError error={form.saleError} />
    </div>
  );
}
