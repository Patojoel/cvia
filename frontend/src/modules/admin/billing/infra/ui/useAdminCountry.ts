import { useSearchParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { selectCountry } from "../../models/CountrySettings";
import { useListCountrySettingsQuery } from "../api/billingApi";

/** Le pays réglé par l'écran, gardé dans l'adresse (`?country=CM`). */
export function useAdminCountry() {
  const countryName = useCountryName();
  const [params, setParams] = useSearchParams();
  const { data: me } = useGetMeQuery();
  const query = useListCountrySettingsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const countries = query.isError ? undefined : query.data;
  const country = selectCountry(
    countries ?? [],
    params.get("country"),
    me?.countryCode,
  );

  return {
    country,
    name: country ? countryName(country.code) : "",
    options: (countries ?? []).map(({ code }) => ({
      code,
      label: countryName(code),
    })),
    select: (code: string) => setParams({ country: code }, { replace: true }),
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && countries !== undefined,
    isError: query.isError,
    error: query.error,
    retry: () => void query.refetch(),
  };
}

export type AdminCountryBehavior = ReturnType<typeof useAdminCountry>;
