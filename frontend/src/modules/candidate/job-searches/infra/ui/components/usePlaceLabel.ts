import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** Le lieu au milieu d'une phrase : « à Douala », « dans tout le pays (Cameroun) ». */
export function usePlaceLabel() {
  const { formatMessage } = useI18n();
  const countryName = useCountryName();

  return ({ countryCode, town }: { countryCode: string; town: string }) => {
    if (countryCode === "")
      return formatMessage({ id: "jobSearches.place.worldwideIn" });
    return town
      ? formatMessage({ id: "jobSearches.place.town", values: { town } })
      : formatMessage({
          id: "jobSearches.place.country",
          values: { country: countryName(countryCode) },
        });
  };
}
