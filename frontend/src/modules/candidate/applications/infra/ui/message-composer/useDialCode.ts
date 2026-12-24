import {
  useGetMeQuery,
  useListCountriesQuery,
} from "@/modules/auth/infra/api/authApi";

/** L'indicatif du pays du compte, pour compléter un numéro national de l'annonce. */
export function useDialCode(): { isLoading: boolean; dialCode: string } {
  const me = useGetMeQuery();
  const countries = useListCountriesQuery();
  return {
    isLoading: me.isLoading || countries.isLoading,
    dialCode:
      countries.data?.find(({ code }) => code === me.data?.countryCode)
        ?.dialCode ?? "",
  };
}
