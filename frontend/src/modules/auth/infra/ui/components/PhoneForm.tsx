import { ChevronDownIcon } from "lucide-react";
import { useId, useMemo, useState, type FormEvent } from "react";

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
import type { ErrorState } from "@/shared/errors/getErrorState";
import { cn } from "@/shared/lib/utils";

import type { OtpChannel } from "../../../models/OtpChannel";
import { isValidNationalNumber } from "../../../models/phoneNumber";
import { isValidReferralCode } from "../../../models/referralCode";
import { toUiLanguage } from "../../../models/UiLanguage";
import { authLocalStorage } from "../../storage/authLocalStorage";
import { authErrorMessage, isKnownAuthCode } from "../authErrorMessage";
import { GoogleButton } from "./GoogleButton";
import type { AuthFlow } from "./useAuthFlow";

interface PhoneFormProps {
  flow: AuthFlow;
  className?: string;
}

/** Nom du pays dans la langue de l'interface : aucun nom en base ni en dur. */
function useCountryName() {
  const { language } = useI18n();
  return useMemo(() => {
    const names = new Intl.DisplayNames([toUiLanguage(language)], {
      type: "region",
    });
    return (code: string) => names.of(code) ?? code;
  }, [language]);
}

/**
 * E02 : pays, numéro, canal (si le pays en ouvre plusieurs), acceptation des
 * conditions, code parrain facultatif, puis Google en solution de rechange.
 */
export function PhoneForm({ flow, className }: PhoneFormProps) {
  const { formatMessage } = useI18n();
  const countryName = useCountryName();
  const ids = {
    country: useId(),
    phone: useId(),
    phoneError: useId(),
    consent: useId(),
    consentError: useId(),
    referral: useId(),
    referralError: useId(),
  };

  const [countryCode, setCountryCode] = useState(flow.country?.code ?? "");
  const [phone, setPhone] = useState(flow.phone);
  const [channel, setChannel] = useState<OtpChannel>(flow.channel);
  const [consent, setConsent] = useState(false);
  const [referralCode, setReferralCode] = useState(
    authLocalStorage.getReferralCode() ?? "",
  );
  const [showErrors, setShowErrors] = useState(false);
  const [pending, setPending] = useState(false);
  const [serverError, setServerError] = useState<ErrorState | null>(
    isKnownAuthCode(flow.redirectError)
      ? { kind: "business", code: flow.redirectError }
      : null,
  );

  const country =
    flow.countries.find((c) => c.code === countryCode) ?? flow.country;
  const channels = country?.otpChannels ?? [];
  const activeChannel = channels.includes(channel)
    ? channel
    : (channels[0] ?? "sms");
  const phoneInvalid =
    showErrors && (!country || !isValidNationalNumber(country, phone));
  const consentMissing = showErrors && !consent;
  const referralInvalid =
    referralCode !== "" && !isValidReferralCode(referralCode);

  /** Le code parrain saisi à la main est retenu comme celui d'un lien (UC-001 R8). */
  const keepReferralCode = () => {
    if (referralCode && isValidReferralCode(referralCode)) {
      authLocalStorage.rememberReferralCode(referralCode);
    }
  };

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    setServerError(null);
    if (
      !country ||
      !isValidNationalNumber(country, phone) ||
      !consent ||
      referralInvalid
    )
      return;

    keepReferralCode();
    setPending(true);
    const error = await flow.sendCode({
      countryCode: country.code,
      nationalNumber: phone,
      channel: activeChannel,
    });
    setPending(false);
    setServerError(error);
  };

  const onGoogle = () => {
    setShowErrors(true);
    if (!country || !consent || referralInvalid) return;
    keepReferralCode();
    flow.startGoogle(country.code);
  };

  if (flow.countriesQuery.isError) {
    return (
      <Alert variant="destructive" className={className}>
        <AlertDescription className="flex flex-col items-start gap-2">
          {formatMessage({ id: "auth.phone.countriesError" })}
          <Button
            variant="outline"
            onClick={() => void flow.countriesQuery.refetch()}
          >
            {formatMessage({ id: "auth.phone.retry" })}
          </Button>
        </AlertDescription>
      </Alert>
    );
  }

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
      onSubmit={onSubmit}
      className={cn("flex flex-col gap-5", className)}
    >
      {serverError && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(serverError, formatMessage)}
          </AlertDescription>
        </Alert>
      )}

      <FieldGroup>
        <Field>
          <FieldLabel htmlFor={ids.country}>
            {formatMessage({ id: "auth.phone.country" })}
          </FieldLabel>
          <Select
            value={country.code}
            onValueChange={(value) =>
              typeof value === "string" && setCountryCode(value)
            }
          >
            <SelectTrigger id={ids.country}>
              <SelectValue>{(value: string) => countryName(value)}</SelectValue>
            </SelectTrigger>
            <SelectContent>
              {flow.countries.map((c) => (
                <SelectItem key={c.code} value={c.code}>
                  <span className="flex-1">{countryName(c.code)}</span>
                  <span className="text-sm text-muted-foreground tabular-nums">
                    {c.dialCode}
                  </span>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </Field>

        <Field invalid={phoneInvalid}>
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
              value={phone}
              onValueChange={setPhone}
              aria-invalid={phoneInvalid}
              aria-describedby={phoneInvalid ? ids.phoneError : undefined}
              className="tabular-nums"
            />
          </InputGroup>
          <FieldError id={ids.phoneError}>
            {phoneInvalid ? formatMessage({ id: "auth.phone.invalid" }) : null}
          </FieldError>
        </Field>

        {channels.length > 1 && (
          <FieldSet>
            <FieldLegend>
              {formatMessage({ id: "auth.phone.channel" })}
            </FieldLegend>
            <Tabs
              value={activeChannel}
              onValueChange={(value) =>
                setChannel(value === "whatsapp" ? "whatsapp" : "sms")
              }
            >
              <TabsList>
                {channels.map((c) => (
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

        <Collapsible defaultOpen={referralCode !== ""}>
          <CollapsibleTrigger className="-mx-1 inline-flex min-h-11 items-center gap-1 px-1 text-sm font-medium text-primary outline-none focus-visible:ring-2 focus-visible:ring-ring [&[data-panel-open]>svg]:rotate-180">
            {formatMessage({ id: "auth.phone.referralToggle" })}
            <ChevronDownIcon
              aria-hidden="true"
              className="size-5 transition-transform"
            />
          </CollapsibleTrigger>
          <CollapsibleContent>
            <Field invalid={referralInvalid} className="pt-2">
              <FieldLabel htmlFor={ids.referral}>
                {formatMessage({ id: "auth.phone.referralLabel" })}
              </FieldLabel>
              <Input
                id={ids.referral}
                autoCapitalize="characters"
                autoComplete="off"
                maxLength={32}
                value={referralCode}
                onValueChange={(value) => setReferralCode(value.trim())}
                aria-invalid={referralInvalid}
                aria-describedby={
                  referralInvalid ? ids.referralError : undefined
                }
              />
              <FieldError id={ids.referralError}>
                {referralInvalid
                  ? formatMessage({ id: "auth.phone.referralInvalid" })
                  : null}
              </FieldError>
            </Field>
          </CollapsibleContent>
        </Collapsible>

        <Field orientation="horizontal" invalid={consentMissing}>
          <Checkbox
            id={ids.consent}
            checked={consent}
            onCheckedChange={(checked) => setConsent(checked === true)}
            aria-invalid={consentMissing}
            aria-describedby={consentMissing ? ids.consentError : undefined}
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
              {consentMissing
                ? formatMessage({ id: "auth.phone.consentRequired" })
                : null}
            </FieldError>
          </div>
        </Field>
      </FieldGroup>

      <Button type="submit" size="lg" className="w-full" disabled={pending}>
        {pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: pending ? "auth.phone.sending" : "auth.phone.submit",
        })}
      </Button>

      <FieldSeparator>{formatMessage({ id: "auth.phone.or" })}</FieldSeparator>

      <GoogleButton onClick={onGoogle} disabled={pending} />
    </form>
  );
}
