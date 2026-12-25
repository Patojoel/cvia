import { applicationsEnLang } from "./applications/applications-en";
import { authEnLang } from "./auth/auth-en";
import { creditsEnLang } from "./credits/credits-en";
import { cvsEnLang } from "./cvs/cvs-en";
import { loadingEnLang } from "./loading/loading-en";
import { offersEnLang } from "./offers/offers-en";
import { tailoringEnLang } from "./tailoring/tailoring-en";
import { firstCvEnLang } from "./first-cv/first-cv-en";
import { documentsEnLang } from "./documents/documents-en";
import { commonsEnLang } from "./commons/commons-en";
import { errorsEnLang } from "./errors/errors-en";
import type { LocalMessage } from "./fr";
import { pagesEnLang } from "./pages/pages-en";
import { shellEnLang } from "./shell/shell-en";
import { statusEnLang } from "./status/status-en";

export const EN_LOCALE_MESSAGE: Record<LocalMessage, string> = {
  ...commonsEnLang,
  ...shellEnLang,
  ...pagesEnLang,
  ...errorsEnLang,
  ...statusEnLang,
  ...applicationsEnLang,
  ...authEnLang,
  ...creditsEnLang,
  ...cvsEnLang,
  ...firstCvEnLang,
  ...documentsEnLang,
  ...offersEnLang,
  ...loadingEnLang,
  ...tailoringEnLang,
};
