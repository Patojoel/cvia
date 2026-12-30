import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import { THEME_OPTIONS } from "@/components/ui/theme-toggle";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { isSupportedTheme } from "@/lib/theme/config/theme-config";
import { useTheme } from "@/lib/theme/hooks/useTheme";
import {
  useGetMeQuery,
  useListCountriesQuery,
} from "@/modules/auth/infra/api/authApi";
import { goToGoogle } from "@/modules/auth/infra/ui/googleIntent";
import { useAccountActions } from "@/modules/auth/infra/ui/useAccountActions";
import {
  isEmailPending,
  mayAddPhoneNumber,
  mayChangeEmail,
  mayLinkGoogle,
  otherOpenCountries,
  pendingEmailOf,
} from "@/modules/auth/models/SessionUser";
import { changeCountryAsync } from "@/modules/auth/usecases/change-country/ChangeCountryAsync";

import { useGetMyCreditsQuery } from "../../../../credits/infra/api/creditsApi";
import { releaseFile, saveFile } from "../../../../documents/infra/ui/saveFile";
import { downloadMyDataAsync } from "../../../../documents/usecases/download-my-data/DownloadMyDataAsync";
import {
  actionToRetry,
  profileNoticeFrom,
  type ProfileNotice,
} from "../../../models/profileNotice";

/**
 * Profil (PRD E20) : préférences (langue du compte, thème), compte (pays,
 * numéro, e-mail) et déconnexion de ce téléphone.
 */
export function useProfilePage() {
  const { formatMessage, formatNumber } = useI18n();
  const { language, chooseLanguage, loggingOut, logOut } = useAccountActions();
  const { theme, setTheme } = useTheme();
  const countryName = useCountryName();
  const { data: me } = useGetMeQuery();
  const { data: countries } = useListCountriesQuery();
  const credits = useGetMyCreditsQuery();
  const dispatch = useAppDispatch();
  const [params, setParams] = useSearchParams();
  const [emailOpen, setEmailOpen] = useState(false);
  const [phoneOpen, setPhoneOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [changingCountry, setChangingCountry] = useState(false);
  const [exporting, setExporting] = useState(false);
  // UC-013, UC-010 : le résultat d'un retour de Google, lu une fois dans l'adresse.
  const [notice, setNotice] = useState<ProfileNotice | null>(() =>
    profileNoticeFrom(params),
  );

  // L'adresse est nettoyée : un rechargement ne réaffiche pas le message.
  useEffect(() => {
    if (params.has("error") || params.has("google"))
      setParams({}, { replace: true });
  }, [params, setParams]);

  /** UC-007b : le pays change ; packs et moyens de paiement suivent (invalidations). */
  const chooseCountry = async (code: string) => {
    if (!me || code === me.countryCode || changingCountry) return;
    setChangingCountry(true);
    setNotice(null);
    const result = await dispatch(changeCountryAsync({ countryCode: code }));
    setChangingCountry(false);
    setNotice(
      changeCountryAsync.fulfilled.match(result)
        ? { tone: "success", id: "pages.profile.countryChanged" }
        : {
            tone: "error",
            error: result.payload ?? { kind: "unknown" },
            action: { kind: "country", code },
          },
    );
  };

  /** UC-107 : l'archive des données du compte, enregistrée sur l'appareil. */
  const exportData = async () => {
    setExporting(true);
    setNotice(null);
    const result = await dispatch(downloadMyDataAsync());
    setExporting(false);
    if (downloadMyDataAsync.fulfilled.match(result)) {
      saveFile(
        result.payload.url,
        formatMessage({ id: "pages.profile.exportFile" }),
      );
      releaseFile(result.payload.url);
      setNotice({ tone: "success", id: "pages.profile.exportDone" });
    } else
      setNotice({
        tone: "error",
        error: result.payload ?? { kind: "unknown" },
        action: { kind: "export" },
      });
  };
  const toRetry = actionToRetry(notice);
  const retry = !toRetry
    ? undefined
    : toRetry.kind === "export"
      ? () => void exportData()
      : () => void chooseCountry(toRetry.code);
  const countryChoices = otherOpenCountries(countries, me);

  return {
    language,
    languageLabel:
      LANGUAGE_OPTIONS.find(({ value }) => value === language)?.label ?? "",
    chooseLanguage,
    theme,
    themeLabelId: THEME_OPTIONS.find(({ value }) => value === theme)?.labelId,
    chooseTheme: (value: unknown) => {
      if (isSupportedTheme(value)) setTheme(value);
    },
    notice,
    retry,
    balance:
      credits.data && !credits.isError
        ? formatNumber(credits.data.balance)
        : undefined,
    me,
    account: {
      isLoaded: !!me,
      /** UC-072 R1 : sur téléphone, l'administration s'ouvre d'ici. */
      isAdmin: me?.isAdmin === true,
      country: me ? countryName(me.countryCode) : "",
      countryCode: me?.countryCode ?? "",
      /** Le pays du compte, puis les autres pays ouverts (UC-007b R1). */
      countryOptions: me
        ? [me.countryCode, ...countryChoices.map((c) => c.code)].map(
            (code) => ({ code, label: countryName(code) }),
          )
        : [],
      canChangeCountry: countryChoices.length > 0 && !changingCountry,
      hasGoogle: !!me?.hasGoogleSignIn,
      canLinkGoogle: mayLinkGoogle(me),
      phoneNumber: me?.phoneNumber ?? null,
      email: me?.email ?? null,
      canAddPhoneNumber: mayAddPhoneNumber(me),
      isEmailPending: isEmailPending(me),
      canChangeEmail: mayChangeEmail(me),
      pendingEmail: pendingEmailOf(me),
    },
    chooseCountry: (value: unknown) => {
      if (typeof value === "string") void chooseCountry(value);
    },
    /** UC-013 : une navigation vers Google ; le retour se fait sur ce profil. */
    linkGoogle: () => goToGoogle("link"),
    phoneSheet: { open: phoneOpen, setOpen: setPhoneOpen },
    deleteSheet: { open: deleteOpen, setOpen: setDeleteOpen },
    emailSheet: { open: emailOpen, setOpen: setEmailOpen },
    exporting,
    exportData: () => void exportData(),
    loggingOut,
    logOut,
  };
}

export type ProfilePageBehavior = ReturnType<typeof useProfilePage>;
