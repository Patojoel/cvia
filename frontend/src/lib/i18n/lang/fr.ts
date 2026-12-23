import { authFrLang } from "./auth/auth-fr";
import { creditsFrLang } from "./credits/credits-fr";
import { cvsFrLang } from "./cvs/cvs-fr";
import { offersFrLang } from "./offers/offers-fr";
import { documentsFrLang } from "./documents/documents-fr";
import { commonsFrLang } from "./commons/commons-fr";
import { errorsFrLang } from "./errors/errors-fr";
import { pagesFrLang } from "./pages/pages-fr";
import { shellFrLang } from "./shell/shell-fr";
import { statusFrLang } from "./status/status-fr";

/** Langue de référence : ses clés typent toutes les autres langues. */
export const FR_LOCALE_MESSAGE = {
  ...commonsFrLang,
  ...shellFrLang,
  ...pagesFrLang,
  ...errorsFrLang,
  ...statusFrLang,
  ...authFrLang,
  ...creditsFrLang,
  ...cvsFrLang,
  ...documentsFrLang,
  ...offersFrLang,
} as const;

export type LocalMessage = keyof typeof FR_LOCALE_MESSAGE;
