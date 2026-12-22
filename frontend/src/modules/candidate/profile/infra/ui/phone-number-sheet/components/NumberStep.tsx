import { RotateCwIcon } from "lucide-react";
import { useId } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Field,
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
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";

import { useNumberStep, type SentCode } from "./useNumberStep";

/** UC-012, 1re étape : le numéro à ajouter et le canal du code. */
export function NumberStep({ onSent }: { onSent: (sent: SentCode) => void }) {
  const { formatMessage } = useI18n();
  const step = useNumberStep(onSent);
  const ids = { country: useId(), phone: useId(), phoneError: useId() };

  if (step.countriesFailed) {
    return (
      <Alert variant="destructive">
        <AlertDescription className="flex flex-col items-start gap-2">
          {formatMessage({ id: "auth.phone.countriesError" })}
          <Button variant="outline" onClick={step.retryCountries}>
            <RotateCwIcon aria-hidden="true" />
            {formatMessage({ id: "auth.phone.retry" })}
          </Button>
        </AlertDescription>
      </Alert>
    );
  }

  const { country } = step;
  if (!country) {
    return (
      <div className="flex flex-col gap-4" aria-busy="true">
        <Skeleton className="h-12 w-full rounded-xl" />
        <Skeleton className="h-12 w-full rounded-xl" />
      </div>
    );
  }

  return (
    <form noValidate onSubmit={step.submit} className="flex flex-col gap-4">
      {step.error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(step.error, formatMessage)}
          </AlertDescription>
        </Alert>
      )}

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
              aria-describedby={step.phoneInvalid ? ids.phoneError : undefined}
              className="tabular-nums"
            />
          </InputGroup>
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
                    {formatMessage({
                      id:
                        c === "whatsapp"
                          ? "auth.phone.channelWhatsapp"
                          : "auth.phone.channelSms",
                    })}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          </FieldSet>
        )}
      </FieldGroup>

      <Button type="submit" size="lg" disabled={step.pending}>
        {step.pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: step.pending
            ? "pages.profile.phoneSheet.sending"
            : "pages.profile.phoneSheet.submit",
        })}
      </Button>
    </form>
  );
}
