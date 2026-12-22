import { ChevronDownIcon, RotateCwIcon } from "lucide-react";
import { useId } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@/components/ui/collapsible";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
  FieldLegend,
  FieldSeparator,
  FieldSet,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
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
import { cn } from "@/shared/lib/utils";

import { authErrorMessage } from "../../authErrorMessage";
import { GoogleButton } from "./GoogleButton";
import type { AuthFlowBehavior } from "../useAuthFlow";
import { usePhoneForm } from "./usePhoneForm";

interface PhoneFormProps {
  flow: AuthFlowBehavior;
  className?: string;
}

/**
 * E02 : pays, numéro, canal (si le pays en ouvre plusieurs), acceptation des
 * conditions, code parrain facultatif, puis Google en solution de rechange.
 */
export function PhoneForm({ flow, className }: PhoneFormProps) {
  const { formatMessage } = useI18n();
  const form = usePhoneForm(flow);
  const ids = {
    country: useId(),
    phone: useId(),
    phoneError: useId(),
    consent: useId(),
    consentError: useId(),
    referral: useId(),
    referralError: useId(),
  };

  if (form.countriesFailed) {
    return (
      <Alert variant="destructive" className={className}>
        <AlertDescription className="flex flex-col items-start gap-2">
          {formatMessage({ id: "auth.phone.countriesError" })}
          <Button variant="outline" onClick={form.retryCountries}>
            <RotateCwIcon aria-hidden="true" />
            {formatMessage({ id: "auth.phone.retry" })}
          </Button>
        </AlertDescription>
      </Alert>
    );
  }

  const { country } = form;
  if (!country) {
    return (
      <div className={cn("flex flex-col gap-5", className)} aria-busy="true">
        <Skeleton className="h-12 w-full rounded-xl" />
        <Skeleton className="h-12 w-full rounded-xl" />
        <Skeleton className="h-12 w-full rounded-xl" />
      </div>
    );
  }

  return (
    <form
      noValidate
      onSubmit={(event) => void form.submit(event)}
      className={cn("flex flex-col gap-5", className)}
    >
      {form.serverError && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(form.serverError, formatMessage)}
          </AlertDescription>
        </Alert>
      )}

      <FieldGroup>
        <Field>
          <FieldLabel htmlFor={ids.country}>
            {formatMessage({ id: "auth.phone.country" })}
          </FieldLabel>
          <Select value={country.code} onValueChange={form.selectCountry}>
            <SelectTrigger id={ids.country}>
              <SelectValue>
                {(value: string) => form.countryName(value)}
              </SelectValue>
            </SelectTrigger>
            <SelectContent>
              {form.countries.map((c) => (
                <SelectItem key={c.code} value={c.code}>
                  <span className="flex-1">{form.countryName(c.code)}</span>
                  <span className="text-sm text-muted-foreground tabular-nums">
                    {c.dialCode}
                  </span>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </Field>

        <Field invalid={form.shown.phone}>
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
              value={form.phone}
              onValueChange={form.setPhone}
              aria-invalid={form.shown.phone}
              aria-describedby={form.shown.phone ? ids.phoneError : undefined}
              className="tabular-nums"
            />
          </InputGroup>
          <FieldError id={ids.phoneError}>
            {form.shown.phone
              ? formatMessage({ id: "auth.phone.invalid" })
              : null}
          </FieldError>
        </Field>

        {form.channels.length > 1 && (
          <FieldSet>
            <FieldLegend>
              {formatMessage({ id: "auth.phone.channel" })}
            </FieldLegend>
            <Tabs value={form.activeChannel} onValueChange={form.selectChannel}>
              <TabsList>
                {form.channels.map((c) => (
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

        <Collapsible defaultOpen={form.referralCode !== ""}>
          <CollapsibleTrigger className="-mx-1 inline-flex min-h-11 items-center gap-1 px-1 text-sm font-medium text-primary outline-none focus-visible:ring-2 focus-visible:ring-ring [&[data-panel-open]>svg]:rotate-180">
            {formatMessage({ id: "auth.phone.referralToggle" })}
            <ChevronDownIcon
              aria-hidden="true"
              className="size-5 transition-transform"
            />
          </CollapsibleTrigger>
          <CollapsibleContent>
            <Field invalid={form.shown.referralCode} className="pt-2">
              <FieldLabel htmlFor={ids.referral}>
                {formatMessage({ id: "auth.phone.referralLabel" })}
              </FieldLabel>
              <Input
                id={ids.referral}
                autoCapitalize="characters"
                autoComplete="off"
                maxLength={32}
                value={form.referralCode}
                onValueChange={form.setReferralCode}
                aria-invalid={form.shown.referralCode}
                aria-describedby={
                  form.shown.referralCode ? ids.referralError : undefined
                }
              />
              <FieldError id={ids.referralError}>
                {form.shown.referralCode
                  ? formatMessage({ id: "auth.phone.referralInvalid" })
                  : null}
              </FieldError>
            </Field>
          </CollapsibleContent>
        </Collapsible>

        <Field orientation="horizontal" invalid={form.shown.consent}>
          <Checkbox
            id={ids.consent}
            checked={form.consent}
            onCheckedChange={(checked) => form.setConsent(checked === true)}
            aria-invalid={form.shown.consent}
            aria-describedby={form.shown.consent ? ids.consentError : undefined}
            className="mt-0.5"
          />
          <div className="flex flex-col gap-1">
            <FieldLabel
              htmlFor={ids.consent}
              className="font-normal leading-snug"
            >
              {formatMessage({ id: "auth.phone.consentLabel" })}
            </FieldLabel>
            <FieldError id={ids.consentError}>
              {form.shown.consent
                ? formatMessage({ id: "auth.phone.consentRequired" })
                : null}
            </FieldError>
          </div>
        </Field>
      </FieldGroup>

      <Button
        type="submit"
        size="lg"
        className="w-full"
        disabled={form.pending}
      >
        {form.pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: form.pending ? "auth.phone.sending" : "auth.phone.submit",
        })}
      </Button>

      <FieldSeparator>{formatMessage({ id: "auth.phone.or" })}</FieldSeparator>

      <GoogleButton onClick={form.startGoogle} disabled={form.pending} />
    </form>
  );
}
