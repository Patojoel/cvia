import { Field, FieldLabel } from "@/components/ui/field";
import { SelectOptions } from "@/components/ui/select";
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
      <SelectOptions
        id="admin-country"
        value={country.code}
        onChange={select}
        options={options.map((option) => ({
          value: option.code,
          label: option.label,
        }))}
      />
    </Field>
  );
}
