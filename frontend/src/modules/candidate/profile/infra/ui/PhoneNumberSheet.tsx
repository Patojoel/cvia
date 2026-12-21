import { useEffect, useId, useMemo, useRef, useState, type FormEvent } from "react";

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
import { InputOTP, InputOTPSlot } from "@/components/ui/input-otp";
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
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListCountriesQuery } from "@/modules/auth/infra/api/authApi";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import type { Country } from "@/modules/auth/models/Country";
import type { OtpChannel } from "@/modules/auth/models/OtpChannel";
import {
  isValidNationalNumber,
  nationalDigits,
  toE164,
} from "@/modules/auth/models/phoneNumber";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { addPhoneNumberAsync } from "@/modules/auth/usecases/add-phone-number/AddPhoneNumberAsync";
import { requestPhoneNumberCodeAsync } from "@/modules/auth/usecases/request-phone-number-code/RequestPhoneNumberCodeAsync";
import type { ErrorState } from "@/shared/errors/getErrorState";

const CODE_LENGTH = 6;

interface PhoneNumberSheetProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

interface SentCode {
  country: Country;
  nationalNumber: string;
  channel: OtpChannel;
  resendAfterSeconds: number;
}

function useCountdown(seconds: number) {
  const [remaining, setRemaining] = useState(seconds);

  useEffect(() => {
    if (remaining <= 0) return;
    const timer = window.setTimeout(() => setRemaining((r) => r - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [remaining]);

  return { remaining, restart: setRemaining };
}

/**
 * UC-012 (E20, et rappel de l'accueil) : un compte sans numéro saisit son
 * numéro, reçoit un code dans la langue du compte, puis le saisit. Le numéro
 * devient celui du compte et la feuille se ferme.
 */
export function PhoneNumberSheet({ open, onOpenChange }: PhoneNumberSheetProps) {
  const { formatMessage } = useI18n();
  const [sent, setSent] = useState<SentCode | null>(null);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({
              id: sent ? "auth.otp.title" : "pages.profile.phoneSheet.title",
            })}
          </SheetTitle>
          {!sent && (
            <SheetDescription>
              {formatMessage({ id: "pages.profile.phoneSheet.description" })}
            </SheetDescription>
          )}
        </SheetHeader>

        <div className="px-4 pb-6">
          {sent ? (
            <CodeStep
              sent={sent}
              onChangeNumber={() => setSent(null)}
              onAdded={() => onOpenChange(false)}
            />
          ) : (
            <NumberStep onSent={setSent} />
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}

function NumberStep({ onSent }: { onSent: (sent: SentCode) => void }) {
  const { formatMessage, language } = useI18n();
  const dispatch = useAppDispatch();
  const countriesQuery = useListCountriesQuery();
  const countries = countriesQuery.data ?? [];
  const ids = { country: useId(), phone: useId(), phoneError: useId() };
  const [countryCode, setCountryCode] = useState("");
  const [phone, setPhone] = useState("");
  const [channel, setChannel] = useState<OtpChannel>("sms");
  const [showErrors, setShowErrors] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const countryName = useMemo(() => {
    const names = new Intl.DisplayNames([toUiLanguage(language)], {
      type: "region",
    });
    return (code: string) => names.of(code) ?? code;
  }, [language]);

  const country = countries.find((c) => c.code === countryCode) ?? countries[0];
  const channels = country?.otpChannels ?? [];
  const activeChannel = channels.includes(channel)
    ? channel
    : (channels[0] ?? "sms");
  const phoneInvalid =
    showErrors && (!country || !isValidNationalNumber(country, phone));

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    setError(null);
    if (!country || !isValidNationalNumber(country, phone)) return;

    setPending(true);
    const result = await dispatch(
      requestPhoneNumberCodeAsync({
        countryCode: country.code,
        nationalNumber: phone,
        channel: activeChannel,
      }),
    );
    setPending(false);
    if (requestPhoneNumberCodeAsync.fulfilled.match(result)) {
      onSent({
        country,
        nationalNumber: nationalDigits(phone),
        channel: result.payload.channel,
        resendAfterSeconds: result.payload.resendAfterSeconds,
      });
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  if (countriesQuery.isError) {
    return (
      <Alert variant="destructive">
        <AlertDescription className="flex flex-col items-start gap-2">
          {formatMessage({ id: "auth.phone.countriesError" })}
          <Button variant="outline" onClick={() => void countriesQuery.refetch()}>
            {formatMessage({ id: "auth.phone.retry" })}
          </Button>
        </AlertDescription>
      </Alert>
    );
  }

  if (!country) {
    return (
      <div className="flex flex-col gap-4" aria-busy="true">
        <Skeleton className="h-12 w-full rounded-xl" />
        <Skeleton className="h-12 w-full rounded-xl" />
      </div>
    );
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
      {error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(error, formatMessage)}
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
              {countries.map((c) => (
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
            <InputGroupAddon variant="muted">{country.dialCode}</InputGroupAddon>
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
            <FieldLegend>{formatMessage({ id: "auth.phone.channel" })}</FieldLegend>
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
      </FieldGroup>

      <Button type="submit" size="lg" disabled={pending}>
        {pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: pending
            ? "pages.profile.phoneSheet.sending"
            : "pages.profile.phoneSheet.submit",
        })}
      </Button>
    </form>
  );
}

interface CodeStepProps {
  sent: SentCode;
  onChangeNumber: () => void;
  onAdded: () => void;
}

function CodeStep({ sent, onChangeNumber, onAdded }: CodeStepProps) {
  const { formatMessage } = useI18n();
  const dispatch = useAppDispatch();
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const [resent, setResent] = useState(false);
  const { remaining, restart } = useCountdown(sent.resendAfterSeconds);
  const slotsRef = useRef<HTMLDivElement>(null);
  const phoneNumber = toE164(sent.country, sent.nationalNumber);

  const focusFirstSlot = () =>
    slotsRef.current?.querySelector("input")?.focus();

  const verify = async (value: string) => {
    if (pending || value.length !== CODE_LENGTH) return;
    setPending(true);
    setError(null);
    setResent(false);
    const result = await dispatch(addPhoneNumberAsync({ phoneNumber, code: value }));
    setPending(false);
    if (addPhoneNumberAsync.fulfilled.match(result)) {
      onAdded();
      return;
    }

    setError(result.payload ?? { kind: "unknown" });
    setCode("");
    requestAnimationFrame(focusFirstSlot);
  };

  const resend = async () => {
    setError(null);
    setResent(false);
    const result = await dispatch(
      requestPhoneNumberCodeAsync({
        countryCode: sent.country.code,
        nationalNumber: sent.nationalNumber,
        channel: sent.channel,
      }),
    );
    if (requestPhoneNumberCodeAsync.fulfilled.match(result)) {
      setResent(true);
      setCode("");
      restart(result.payload.resendAfterSeconds);
      requestAnimationFrame(focusFirstSlot);
    } else {
      const refusal = result.payload ?? { kind: "unknown" };
      setError(refusal);
      if (refusal.retryAfterSeconds) restart(refusal.retryAfterSeconds);
    }
  };

  const onSubmit = (event: FormEvent) => {
    event.preventDefault();
    void verify(code);
  };

  const channel = formatMessage({
    id:
      sent.channel === "whatsapp"
        ? "auth.phone.channelWhatsapp"
        : "auth.phone.channelSms",
  });

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-5">
      <div className="flex flex-col items-start gap-1">
        <p className="text-sm leading-relaxed text-muted-foreground">
          {formatMessage({
            id: "auth.otp.subtitle",
            values: {
              channel,
              phone: `${sent.country.dialCode}\u00a0${sent.nationalNumber}`,
            },
          })}
        </p>
        <button
          type="button"
          onClick={onChangeNumber}
          className="-mx-1 inline-flex min-h-11 items-center px-1 text-sm font-medium text-primary underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
        >
          {formatMessage({ id: "auth.otp.changeNumber" })}
        </button>
      </div>

      {error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(error, formatMessage)}
          </AlertDescription>
        </Alert>
      )}
      {resent && !error && (
        <p role="status" className="text-sm text-muted-foreground">
          {formatMessage({ id: "auth.otp.resent" })}
        </p>
      )}

      <div ref={slotsRef}>
        <InputOTP
          length={CODE_LENGTH}
          value={code}
          onValueChange={setCode}
          onValueComplete={(value: string) => void verify(value)}
          aria-label={formatMessage({ id: "auth.otp.title" })}
        >
          {Array.from({ length: CODE_LENGTH }, (_, i) => (
            <InputOTPSlot
              key={i}
              autoFocus={i === 0}
              aria-invalid={!!error}
              aria-label={formatMessage({
                id: "auth.otp.digit",
                values: { index: i + 1 },
              })}
            />
          ))}
        </InputOTP>
      </div>

      <div className="flex flex-col items-center gap-1 text-sm">
        {remaining > 0 ? (
          <span
            className="flex min-h-11 items-center text-muted-foreground tabular-nums"
            aria-live="polite"
          >
            {formatMessage({
              id: "auth.otp.resendIn",
              values: { seconds: remaining },
            })}
          </span>
        ) : (
          <Button
            type="button"
            variant="ghost"
            onClick={() => void resend()}
            disabled={pending}
          >
            {formatMessage({ id: "auth.otp.resend" })}
          </Button>
        )}
        <span className="text-xs text-muted-foreground">
          {formatMessage({ id: "auth.otp.validity" })}
        </span>
      </div>

      <Button
        type="submit"
        size="lg"
        disabled={code.length !== CODE_LENGTH || pending}
      >
        {pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: pending ? "auth.otp.verifying" : "auth.otp.submit",
        })}
      </Button>
    </form>
  );
}
