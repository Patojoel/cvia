import type { FormEvent, ReactNode } from "react";

import { BlockLoader } from "@/components/feedback/Loaders";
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
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../components/WriteError";
import type { CountrySettings } from "../../../models/CountrySettings";
import { CountryPicker } from "../CountryPicker";
import { useAdminCountry } from "../useAdminCountry";
import { useCountrySettingsForms } from "./useCountrySettingsForms";
import type { SettingFormBehavior } from "./useSettingForm";

/** A06 : les réglages d'un pays. */
export function CountryView() {
  const { formatMessage } = useI18n();
  const admin = useAdminCountry();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <CountryPicker admin={admin} />
      {admin.isInitialLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.country" })} />
      ) : admin.isError ? (
        <QueryError error={admin.error} onRetry={admin.retry} />
      ) : admin.country ? (
        <Settings key={admin.country.code} country={admin.country} />
      ) : (
        <p className="surface p-3">
          {formatMessage({ id: "admin.country.empty" })}
        </p>
      )}
    </section>
  );
}

function Settings({ country }: { country: CountrySettings }) {
  const { formatMessage } = useI18n();
  const { bonus, language, rate } = useCountrySettingsForms(country);

  return (
    <>
      {country.welcomeBonusCredits !== null && (
        <SettingCard form={bonus}>
          <Field invalid={bonus.isInvalid}>
            <FieldLabel htmlFor="country-bonus">
              {formatMessage({ id: "admin.country.bonus" })}
            </FieldLabel>
            <Input
              id="country-bonus"
              inputMode="numeric"
              autoComplete="off"
              value={bonus.text}
              onChange={(event) => bonus.change(event.target.value)}
              aria-invalid={bonus.isInvalid || undefined}
              aria-describedby="country-bonus-help"
            />
            <FieldDescription id="country-bonus-help">
              {formatMessage({ id: "admin.country.bonusHelp" })}
            </FieldDescription>
            <FieldError>
              {bonus.isInvalid &&
                formatMessage({
                  id: "admin.errors.WELCOME_BONUS_OUT_OF_RANGE",
                })}
            </FieldError>
          </Field>
        </SettingCard>
      )}

      <SettingCard form={language}>
        <Field>
          <FieldLabel id="country-language">
            {formatMessage({ id: "admin.country.language" })}
          </FieldLabel>
          <Tabs value={language.text} onValueChange={language.change}>
            <TabsList
              aria-labelledby="country-language"
              aria-describedby="country-language-help"
            >
              <TabsTrigger value="fr" lang="fr">
                Français
              </TabsTrigger>
              <TabsTrigger value="en" lang="en">
                English
              </TabsTrigger>
            </TabsList>
          </Tabs>
          <FieldDescription id="country-language-help">
            {formatMessage({ id: "admin.country.languageHelp" })}
          </FieldDescription>
        </Field>
      </SettingCard>

      {country.currency && (
        <SettingCard form={rate}>
          <Field invalid={rate.isInvalid}>
            <FieldLabel htmlFor="country-rate">
              {formatMessage({
                id: "admin.country.rate",
                values: { currency: country.currency },
              })}
            </FieldLabel>
            <Input
              id="country-rate"
              inputMode="decimal"
              autoComplete="off"
              value={rate.text}
              onChange={(event) => rate.change(event.target.value)}
              aria-invalid={rate.isInvalid || undefined}
              aria-describedby="country-rate-help"
            />
            <FieldDescription id="country-rate-help">
              {formatMessage({ id: "admin.country.rateHelp" })}
            </FieldDescription>
            <FieldError>
              {rate.isInvalid &&
                formatMessage({ id: "admin.errors.USD_RATE_OUT_OF_RANGE" })}
            </FieldError>
          </Field>
        </SettingCard>
      )}
    </>
  );
}

/** Une carte par réglage, enregistré seul. */
function SettingCard({
  form,
  children,
}: {
  form: Pick<
    SettingFormBehavior,
    "submit" | "canSave" | "saved" | "isSubmitting" | "error"
  >;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  const submit = (event: FormEvent) => {
    event.preventDefault();
    void form.submit();
  };

  return (
    <form
      onSubmit={submit}
      noValidate
      className="surface flex flex-col gap-3 p-3"
    >
      {children}
      {form.saved && (
        <Alert role="status">
          <AlertDescription>
            {formatMessage({ id: "admin.saved" })}
          </AlertDescription>
        </Alert>
      )}
      <WriteError error={form.error} />
      <Button
        type="submit"
        variant="outline"
        className="self-end"
        disabled={!form.canSave}
        pendingLabel={
          form.isSubmitting && formatMessage({ id: "admin.loading.save" })
        }
      >
        {formatMessage({ id: "admin.save" })}
      </Button>
    </form>
  );
}
