import { useMemo } from "react";

import { useLanguage } from "./useLanguage";

/**
 * Nom d'un pays (code ISO 3166) dans la langue de l'interface, par
 * `Intl.DisplayNames` : aucun nom en base ni en dur.
 */
export function useCountryName(): (countryCode: string) => string {
  const { locale } = useLanguage();
  return useMemo(() => {
    const names = new Intl.DisplayNames([locale], { type: "region" });
    return (countryCode: string) => names.of(countryCode) ?? countryCode;
  }, [locale]);
}
