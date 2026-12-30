import type { AdminMessage } from "./admin/admin-fr";
import { jobSearchesFrLang } from "./job-searches/job-searches-fr";
import { scoreFrLang } from "./score/score-fr";
import { alertsFrLang } from "./alerts/alerts-fr";
import { applicationsFrLang } from "./applications/applications-fr";
import { authFrLang } from "./auth/auth-fr";
import { creditsFrLang } from "./credits/credits-fr";
import { cvsFrLang } from "./cvs/cvs-fr";
import { loadingFrLang } from "./loading/loading-fr";
import { offersFrLang } from "./offers/offers-fr";
import { tailoringFrLang } from "./tailoring/tailoring-fr";
import { firstCvFrLang } from "./first-cv/first-cv-fr";
import { documentsFrLang } from "./documents/documents-fr";
import { commonsFrLang } from "./commons/commons-fr";
import { errorsFrLang } from "./errors/errors-fr";
import { pagesFrLang } from "./pages/pages-fr";
import { shellFrLang } from "./shell/shell-fr";
import { statusFrLang } from "./status/status-fr";
import { portfolioFrLang } from "./portfolio/portfolio-fr";
import { publicPageFrLang } from "./public-page/public-page-fr";
import { referralFrLang } from "./referral/referral-fr";
import { sharingFrLang } from "./sharing/sharing-fr";
import { successFrLang } from "./success/success-fr";

/** Langue de référence : ses clés typent toutes les autres langues. */
export const FR_LOCALE_MESSAGE = {
  ...commonsFrLang,
  ...shellFrLang,
  ...pagesFrLang,
  ...errorsFrLang,
  ...statusFrLang,
  ...portfolioFrLang,
  ...publicPageFrLang,
  ...referralFrLang,
  ...sharingFrLang,
  ...alertsFrLang,
  ...applicationsFrLang,
  ...authFrLang,
  ...creditsFrLang,
  ...cvsFrLang,
  ...firstCvFrLang,
  ...documentsFrLang,
  ...offersFrLang,
  ...jobSearchesFrLang,
  ...loadingFrLang,
  ...tailoringFrLang,
  ...scoreFrLang,
  ...successFrLang,
} as const;

/** Les clés chargées pour tout le monde. */
export type BaseMessage = keyof typeof FR_LOCALE_MESSAGE;

/** Toutes les clés ; celles de l'admin n'arrivent qu'avec son espace (`AdminMessages`). */
export type LocalMessage = BaseMessage | AdminMessage;
