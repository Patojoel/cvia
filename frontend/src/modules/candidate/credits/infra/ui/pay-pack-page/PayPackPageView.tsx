import { ChevronLeftIcon, WalletIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { PageLoader } from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderTitle,
  AppShellHero,
} from "@/components/app-shell";
import { TopUpIllustration } from "@/components/illustrations";
import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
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
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { creditsErrorMessage } from "../creditsErrorMessage";
import { PaymentMethodLogo } from "../payment-method-logo/PaymentMethodLogo";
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
    return <PageLoader label={formatMessage({ id: "loading.payment" })} />;
  }

  const blocked = page.isPhoneRequired
    ? ({
        message: "pages.credits.payment.phoneRequired",
        to: candidatePaths.profile,
        action: "pages.credits.payment.addPhone",
      } as const)
    : page.isPackWithdrawn
      ? ({
          message: "credits.errors.CREDIT_PACK_UNAVAILABLE",
          to: candidatePaths.credits,
          action: "pages.credits.payment.backToPacks",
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
      <section className="surface flex flex-col items-start gap-3 p-4">
        <p className="text-sm">
          {formatMessage({
            id: blocked?.message ?? "pages.credits.payment.packNotFound",
          })}
        </p>
        {page.hasNoMethod && (
          <Button
            pendingLabel={
              page.isRetrying && formatMessage({ id: "loading.retry" })
            }
            onClick={page.retry}
          >
            {formatMessage({ id: "pages.credits.packs.recheck" })}
          </Button>
        )}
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
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({ id: "pages.credits.payment.title" })}
      </AppShellHeaderTitle>
      <AppShellHero overlap />

      <div className="surface flex min-h-27 items-center gap-3 p-3">
        <TopUpIllustration className="h-20" />
        <div className="flex flex-col gap-0.5">
          <span className="text-[0.8125rem] text-muted-foreground">
            {formatMessage({
              id: "pages.credits.payment.packName",
              values: { name: page.pack.name },
            })}
          </span>
          <span className="text-[1.375rem] leading-tight font-semibold">
            {formatMessage({
              id: "pages.credits.packs.credits",
              values: { count: page.pack.credits },
            })}
          </span>
          <span className="font-medium tabular-nums">{page.priceLabel}</span>
        </div>
      </div>

      <form
        id={FORM_ID}
        noValidate
        onSubmit={page.submit}
        className="flex flex-col gap-3"
      >
        <ActionError
          message={page.error && creditsErrorMessage(page.error, formatMessage)}
          onRetry={page.retryPayment}
        />

        <FieldGroup className="gap-3">
          <FieldSet>
            <FieldLegend>
              {formatMessage({ id: "pages.credits.payment.method" })}
            </FieldLegend>
            <ChoiceGroup
              aria-label={formatMessage({ id: "pages.credits.payment.method" })}
              value={page.method}
              onChange={page.selectMethod}
              className="grid grid-cols-2 gap-3"
            >
              {page.methods.map((method) => (
                <Choice
                  key={method}
                  value={method}
                  className="surface flex min-h-24 min-w-0 flex-col items-center justify-center gap-2 border-2 border-transparent p-2 text-sm font-semibold outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 data-pressed:border-primary data-pressed:bg-card"
                >
                  <PaymentMethodLogo method={method} className="h-11" />
                  {formatMessage({
                    id: `pages.credits.payment.methods.${method}`,
                  })}
                </Choice>
              ))}
            </ChoiceGroup>
          </FieldSet>

          <Field invalid={page.payerInvalid} className="surface p-3">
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
          pendingLabel={
            page.pending &&
            formatMessage({ id: "pages.credits.payment.sending" })
          }
        >
          <WalletIcon aria-hidden="true" />
          {formatMessage({
            id: "pages.credits.payment.submit",
            values: { price: page.priceLabel },
          })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
