import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { persistor } from "@/app/store/create-store";
import { useAppDispatch } from "@/app/store/hooks";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import { THEME_OPTIONS } from "@/components/ui/theme-toggle";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { isSupportedTheme } from "@/lib/theme/config/theme-config";
import { useTheme } from "@/lib/theme/hooks/useTheme";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import {
  isEmailPending,
  mayAddPhoneNumber,
  mayChangeEmail,
  pendingEmailOf,
} from "@/modules/auth/models/SessionUser";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";
import { AUTH_ROUTES } from "@/modules/auth/routes/authRoutes";
import { changeUiLanguageAsync } from "@/modules/auth/usecases/change-ui-language/ChangeUiLanguageAsync";
import { logOutAsync } from "@/modules/auth/usecases/log-out/LogOutAsync";

/**
 * Profil (PRD E20) : préférences (langue du compte, thème), compte (pays,
 * numéro, e-mail) et déconnexion de ce téléphone.
 */
export function useProfilePage() {
  const { language, setLanguage } = useI18n();
  const { theme, setTheme } = useTheme();
  const countryName = useCountryName();
  const { data: me } = useGetMeQuery();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const [loggingOut, setLoggingOut] = useState(false);
  const [emailOpen, setEmailOpen] = useState(false);
  const [phoneOpen, setPhoneOpen] = useState(false);

  /** UC-006 : seul ce téléphone est déconnecté ; ses données locales sont effacées, sauf la langue. */
  const logOut = async () => {
    setLoggingOut(true);
    await dispatch(logOutAsync());
    await persistor.purge();
    navigate(AUTH_ROUTES.base, { replace: true });
  };

  return {
    language,
    languageLabel:
      LANGUAGE_OPTIONS.find(({ value }) => value === language)?.label ?? "",
    /** UC-007a : l'écran change tout de suite, le compte suit (R4 à R7). */
    chooseLanguage: (value: unknown) => {
      if (value !== "Fr" && value !== "En") return;
      setLanguage(value);
      void dispatch(changeUiLanguageAsync({ uiLanguage: toUiLanguage(value) }));
    },
    theme,
    themeLabelId: THEME_OPTIONS.find(({ value }) => value === theme)?.labelId,
    chooseTheme: (value: unknown) => {
      if (isSupportedTheme(value)) setTheme(value);
    },
    account: {
      isLoaded: !!me,
      country: me ? countryName(me.countryCode) : "",
      phoneNumber: me?.phoneNumber ?? null,
      email: me?.email ?? null,
      canAddPhoneNumber: mayAddPhoneNumber(me),
      isEmailPending: isEmailPending(me),
      canChangeEmail: mayChangeEmail(me),
      pendingEmail: pendingEmailOf(me),
    },
    phoneSheet: { open: phoneOpen, setOpen: setPhoneOpen },
    emailSheet: { open: emailOpen, setOpen: setEmailOpen },
    loggingOut,
    logOut: () => void logOut(),
  };
}

export type ProfilePageBehavior = ReturnType<typeof useProfilePage>;
