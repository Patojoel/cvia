import { useEffect } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { fromUiLanguage } from "../../models/UiLanguage";
import { sendPendingUiLanguage } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { useGetMeQuery } from "../api/authApi";
import { authLocalStorage } from "../storage/authLocalStorage";

/**
 * Espace connecté : l'interface suit la langue du compte (UC-003 R9, UC-004 R6
 * au retour de Google, UC-007a R5 et Q2), sauf si un choix fait sur ce
 * téléphone attend encore d'être envoyé. Ce choix repart au retour du réseau (R7).
 */
export function useAccountLanguage() {
  const dispatch = useAppDispatch();
  const { setLanguage } = useI18n();
  const accountLanguage = useGetMeQuery().data?.uiLanguage;

  useEffect(() => {
    if (!accountLanguage || authLocalStorage.getPendingUiLanguage()) return;
    setLanguage(fromUiLanguage(accountLanguage));
  }, [accountLanguage, setLanguage]);

  useEffect(() => {
    const send = () => void dispatch(sendPendingUiLanguage());
    window.addEventListener("online", send);
    return () => window.removeEventListener("online", send);
  }, [dispatch]);
}
