import { ChevronLeftIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
  FieldLegend,
  FieldSet,
} from "@/components/ui/field";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { creditsErrorMessage } from "../creditsErrorMessage";
import { usePayPackPage } from "./usePayPackPage";

const FORM_ID = "pay-pack-form";

/** UC-023 (E18) : le pack choisi, l'opérateur, le numéro qui paie, puis « Payer ». */
export function PayPackPageView() {
  const { formatMessage } = useI18n();
  const page = usePayPackPage();
  const ids = { payer: useId(), payerHint: useId(), payerError: useId() };

  if (page.isError) {
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  if (page.isInitialLoading) {
    return (
      <section className="flex flex-col gap-4" aria-busy="true">
        <Skeleton className="h-24 rounded-2xl" />
        <Skeleton className="h-12 rounded-xl" />
        <Skeleton className="h-12 rounded-xl" />
      </section>
    );
  }

  const blocked = page.isPhoneRequired
    ? ({
        message: "pages.credits.payment.phoneRequired",
        to: candidatePaths.profile,
        action: "pages.credits.payment.addPhone",
      } as const)
    : page.isPackMissing
      ? ({
          message: "pages.credits.payment.packNotFound",
          to: candidatePaths.credits,
          action: "pages.credits.payment.backToPacks",
        } as const)
      : page.hasNoMethod
        ? ({
            message: "pages.credits.payment.noMethod",
            to: candidatePaths.credits,
            action: "pages.credits.payment.backToPacks",
          } as const)
        : null;

  if (blocked || !page.pack) {
    return (
      <section className="flex flex-col items-start gap-3 rounded-2xl border px-4 py-5">
        <p className="text-sm">
          {formatMessage({
            id: blocked?.message ?? "pages.credits.payment.packNotFound",
          })}
        </p>
        <Link
          to={blocked?.to ?? candidatePaths.credits}
          className={buttonVariants({ variant: "outline" })}
        >
          <ChevronLeftIcon aria-hidden="true" />
          {formatMessage({
            id: blocked?.action ?? "pages.credits.payment.backToPacks",
          })}
        </Link>
      </section>
    );
  }

  return (
    <section className="flex flex-1 flex-col gap-6">
      <h1 className="text-xl">
        {formatMessage({ id: "pages.credits.payment.title" })}
      </h1>

      <div className="flex items-center justify-between gap-3 rounded-2xl border border-primary bg-card p-4">
        <span className="flex flex-col">
          {page.pack.code !== "other" && (
            <span className="text-sm text-muted-foreground">
              {formatMessage({
                id: `pages.credits.packs.names.${page.pack.code}`,
              })}
            </span>
          )}
          <span className="text-xl font-semibold">
            {formatMessage({
              id: "pages.credits.packs.credits",
              values: { count: page.pack.credits },
            })}
          </span>
        </span>
        <span className="text-lg font-semibold tabular-nums">
          {page.priceLabel}
        </span>
      </div>

      <form
        id={FORM_ID}
        noValidate
        onSubmit={page.submit}
        className="flex flex-col gap-4"
      >
        {page.error && (
          <Alert variant="destructive">
            <AlertDescription>
              {creditsErrorMessage(page.error, formatMessage)}
            </AlertDescription>
          </Alert>
        )}

        <FieldGroup>
          <FieldSet>
            <FieldLegend>
              {formatMessage({ id: "pages.credits.payment.method" })}
            </FieldLegend>
            <Tabs value={page.method} onValueChange={page.selectMethod}>
              <TabsList>
                {page.methods.map((method) => (
                  <TabsTrigger key={method} value={method}>
                    {formatMessage({
                      id: `pages.credits.payment.methods.${method}`,
                    })}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          </FieldSet>

          <Field invalid={page.payerInvalid}>
            <FieldLabel htmlFor={ids.payer}>
              {formatMessage({ id: "pages.credits.payment.payer" })}
            </FieldLabel>
            <InputGroup>
              <InputGroupAddon variant="muted">{page.dialCode}</InputGroupAddon>
              <InputGroupInput
                id={ids.payer}
                type="tel"
                inputMode="tel"
                autoComplete="tel-national"
                value={page.payer}
                onValueChange={page.setPayer}
                aria-invalid={page.payerInvalid}
                aria-describedby={
                  page.payerInvalid ? ids.payerError : ids.payerHint
                }
                className="tabular-nums"
              />
            </InputGroup>
            <FieldDescription id={ids.payerHint}>
              {formatMessage({ id: "pages.credits.payment.payerHint" })}
            </FieldDescription>
            <FieldError id={ids.payerError}>
              {page.payerInvalid
                ? formatMessage({
                    id: "pages.credits.payment.payerInvalid",
                    values: { length: page.nationalNumberLength },
                  })
                : null}
            </FieldError>
          </Field>
        </FieldGroup>
      </form>

      <AppShellActionBar>
        <Button
          type="submit"
          form={FORM_ID}
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={page.pending}
        >
          {page.pending && <Spinner aria-hidden="true" />}
          {page.pending
            ? formatMessage({ id: "pages.credits.payment.sending" })
            : formatMessage({
                id: "pages.credits.payment.submit",
                values: { price: page.priceLabel },
              })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
