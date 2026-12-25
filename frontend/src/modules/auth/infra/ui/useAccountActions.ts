import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { persistor } from "@/app/store/create-store";
import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { toUiLanguage } from "../../models/UiLanguage";
import { AUTH_ROUTES } from "../../routes/authRoutes";
import { changeUiLanguageAsync } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { logOutAsync } from "../../usecases/log-out/LogOutAsync";

/** Ce que tout écran connecté peut faire du compte : changer la langue, se déconnecter. */
export function useAccountActions() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { language, setLanguage } = useI18n();
  const [loggingOut, setLoggingOut] = useState(false);

  /** UC-006 : seul ce téléphone est déconnecté ; ses données locales sont effacées, sauf la langue. */
  const logOut = async () => {
    setLoggingOut(true);
    await dispatch(logOutAsync());
    await persistor.purge();
    void navigate(AUTH_ROUTES.base, { replace: true });
  };

  return {
    language,
    /** UC-007a : l'écran change tout de suite, le compte suit (R4 à R7). */
    chooseLanguage: (value: unknown) => {
      if (value !== "Fr" && value !== "En") return;
      setLanguage(value);
      void dispatch(changeUiLanguageAsync({ uiLanguage: toUiLanguage(value) }));
    },
    loggingOut,
    logOut: () => void logOut(),
  };
}
