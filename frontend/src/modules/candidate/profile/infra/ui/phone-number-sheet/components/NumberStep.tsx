import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { PageLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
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
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import { OTP_CHANNEL_LABELS } from "@/modules/auth/models/OtpChannel";

import { useNumberStep, type SentCode } from "./useNumberStep";

/** UC-012, 1re étape : le numéro à ajouter et le canal du code. */
export function NumberStep({ onSent }: { onSent: (sent: SentCode) => void }) {
  const { formatMessage } = useI18n();
  const step = useNumberStep(onSent);
  const ids = {
    country: useId(),
    phone: useId(),
    phoneHint: useId(),
    phoneError: useId(),
  };

  if (step.countriesFailed) {
    return (
      <ActionError
        message={formatMessage({ id: "auth.phone.countriesError" })}
        onRetry={step.retryCountries}
        isRetrying={step.isRetryingCountries}
      />
    );
  }

  const { country } = step;
  if (!country) {
    return <PageLoader label={formatMessage({ id: "loading.countries" })} />;
  }

  return (
    <form noValidate onSubmit={step.submit} className="flex flex-col gap-4">
      <ActionError
        message={step.error && authErrorMessage(step.error, formatMessage)}
        onRetry={step.retry}
      />

      <FieldGroup>
        <Field>
          <FieldLabel htmlFor={ids.country}>
            {formatMessage({ id: "auth.phone.country" })}
          </FieldLabel>
          <Select value={country.code} onValueChange={step.selectCountry}>
            <SelectTrigger id={ids.country}>
              <SelectValue>
                {(value: string) => step.countryName(value)}
              </SelectValue>
            </SelectTrigger>
            <SelectContent>
              {step.countries.map((c) => (
                <SelectItem key={c.code} value={c.code}>
                  <span className="flex-1">{step.countryName(c.code)}</span>
                  <span className="text-sm text-muted-foreground tabular-nums">
                    {c.dialCode}
                  </span>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </Field>

        <Field invalid={step.phoneInvalid}>
          <FieldLabel htmlFor={ids.phone}>
            {formatMessage({ id: "auth.phone.number" })}
          </FieldLabel>
          <InputGroup>
            <InputGroupAddon variant="muted">
              {country.dialCode}
            </InputGroupAddon>
            <InputGroupInput
              id={ids.phone}
              type="tel"
              inputMode="tel"
              autoComplete="tel-national"
              placeholder={formatMessage({ id: "auth.phone.placeholder" })}
              value={step.phone}
              onValueChange={step.setPhone}
              aria-invalid={step.phoneInvalid}
              aria-describedby={
                step.phoneInvalid
                  ? ids.phoneError
                  : step.whatsappOnly
                    ? ids.phoneHint
                    : undefined
              }
              className="tabular-nums"
            />
          </InputGroup>
          {step.whatsappOnly && (
            <FieldDescription id={ids.phoneHint}>
              {formatMessage({ id: "auth.phone.whatsappHint" })}
            </FieldDescription>
          )}
          <FieldError id={ids.phoneError}>
            {step.phoneInvalid
              ? formatMessage({ id: "auth.phone.invalid" })
              : null}
          </FieldError>
        </Field>

        {step.channels.length > 1 && (
          <FieldSet>
            <FieldLegend>
              {formatMessage({ id: "auth.phone.channel" })}
            </FieldLegend>
            <Tabs value={step.activeChannel} onValueChange={step.selectChannel}>
              <TabsList>
                {step.channels.map((c) => (
                  <TabsTrigger key={c} value={c}>
                    {formatMessage({ id: OTP_CHANNEL_LABELS[c] })}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          </FieldSet>
        )}
      </FieldGroup>

      <Button
        type="submit"
        size="lg"
        pendingLabel={
          step.pending &&
          formatMessage({ id: "pages.profile.phoneSheet.sending" })
        }
      >
        {formatMessage({ id: "pages.profile.phoneSheet.submit" })}
      </Button>
    </form>
  );
}
