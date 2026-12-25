import { Field, FieldLabel } from "@/components/ui/field";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AdminCountryBehavior } from "./useAdminCountry";

/** Le pays affiché ; une liste seulement s'il y en a plusieurs. */
export function CountryPicker({
  admin,
}: {
  admin: Pick<AdminCountryBehavior, "country" | "name" | "options" | "select">;
}) {
  const { formatMessage } = useI18n();
  const { country, name, options, select } = admin;
  if (!country) return null;
  const currency = country.currency ? ` (${country.currency})` : "";

  if (options.length < 2)
    return (
      <p className="px-1 text-sm text-muted-foreground">
        {name}
        {currency}
      </p>
    );

  return (
    <Field>
      <FieldLabel htmlFor="admin-country">
        {formatMessage({ id: "admin.country.label" })}
      </FieldLabel>
      <NativeSelect
        id="admin-country"
        value={country.code}
        onChange={(event) => select(event.target.value)}
      >
        {options.map((option) => (
          <NativeSelectOption key={option.code} value={option.code}>
            {option.label}
          </NativeSelectOption>
        ))}
      </NativeSelect>
    </Field>
  );
}
