import { authSuccesses } from "@/modules/auth/infra/api/authSuccesses";
import { alertsSuccesses } from "@/modules/candidate/alerts/infra/api/alertsSuccesses";
import { applicationsSuccesses } from "@/modules/candidate/applications/infra/api/applicationsSuccesses";
import { cvsSuccesses } from "@/modules/candidate/cvs/infra/api/cvsSuccesses";
import { documentsSuccesses } from "@/modules/candidate/documents/infra/api/documentsSuccesses";
import { offersSuccesses } from "@/modules/candidate/offers/infra/api/offersSuccesses";
import { portfolioSuccesses } from "@/modules/candidate/portfolio/infra/api/portfolioSuccesses";
import { sharingSuccesses } from "@/modules/candidate/sharing/infra/api/sharingSuccesses";

import type { Announce, SuccessAnnouncement } from "./announce-when";
import type { AppStartListening } from "./listener";

const ALL: readonly SuccessAnnouncement[] = [
  ...authSuccesses,
  ...alertsSuccesses,
  ...applicationsSuccesses,
  ...cvsSuccesses,
  ...documentsSuccesses,
  ...offersSuccesses,
  ...portfolioSuccesses,
  ...sharingSuccesses,
];

/** Enregistre toutes les annonces de succès sur le listener d'un store. */
export function registerSuccessAnnouncements(
  startListening: AppStartListening,
  announce: Announce,
): void {
  for (const success of ALL) success.register(startListening, announce);
}
