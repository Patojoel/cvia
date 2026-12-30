import { jobSearchesEnLang } from "./job-searches/job-searches-en";
import { scoreEnLang } from "./score/score-en";
import { alertsEnLang } from "./alerts/alerts-en";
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
import type { BaseMessage } from "./fr";
import { pagesEnLang } from "./pages/pages-en";
import { shellEnLang } from "./shell/shell-en";
import { statusEnLang } from "./status/status-en";
import { portfolioEnLang } from "./portfolio/portfolio-en";
import { publicPageEnLang } from "./public-page/public-page-en";
import { referralEnLang } from "./referral/referral-en";
import { sharingEnLang } from "./sharing/sharing-en";
import { successEnLang } from "./success/success-en";

export const EN_LOCALE_MESSAGE: Record<BaseMessage, string> = {
  ...commonsEnLang,
  ...shellEnLang,
  ...pagesEnLang,
  ...errorsEnLang,
  ...statusEnLang,
  ...portfolioEnLang,
  ...publicPageEnLang,
  ...referralEnLang,
  ...sharingEnLang,
  ...alertsEnLang,
  ...applicationsEnLang,
  ...authEnLang,
  ...creditsEnLang,
  ...cvsEnLang,
  ...firstCvEnLang,
  ...documentsEnLang,
  ...offersEnLang,
  ...jobSearchesEnLang,
  ...loadingEnLang,
  ...tailoringEnLang,
  ...scoreEnLang,
  ...successEnLang,
};
