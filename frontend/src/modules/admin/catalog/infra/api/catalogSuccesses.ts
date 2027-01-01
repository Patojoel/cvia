import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { activateSourceAsync } from "../../usecases/activate-source/ActivateSourceAsync";
import { changeSourceAccessAsync } from "../../usecases/change-source-access/ChangeSourceAccessAsync";
import { discardSourceAsync } from "../../usecases/discard-source/DiscardSourceAsync";
import { importJobSourcesAsync } from "../../usecases/import-job-sources/ImportJobSourcesAsync";
import { removePostingAsync } from "../../usecases/remove-posting/RemovePostingAsync";
import { reopenSourceAsync } from "../../usecases/reopen-source/ReopenSourceAsync";
import { reviewSourceTermsAsync } from "../../usecases/review-source-terms/ReviewSourceTermsAsync";
import { stopSourceAsync } from "../../usecases/stop-source/StopSourceAsync";

// Robots.txt et l'essai ne sont pas annoncés : leur réponse s'affiche à leur place.
export const adminCatalogSuccesses: readonly SuccessAnnouncement[] = [
  // UC-119 R3 : ce qui a été laissé de côté se dit aussi.
  announceWhen(importJobSourcesAsync, (_command, result) => ({
    id: "success.jobSourcesImported",
    values: { ...result },
  })),
  announceWhen(changeSourceAccessAsync, "success.jobSourceSaved"),
  announceWhen(reviewSourceTermsAsync, "success.jobSourceTermsSaved"),
  announceWhen(discardSourceAsync, "success.jobSourceDiscarded"),
  announceWhen(reopenSourceAsync, "success.jobSourceReopened"),
  announceWhen(activateSourceAsync, "success.jobSourceActivated"),
  announceWhen(stopSourceAsync, "success.jobSourceStopped"),
  announceWhen(removePostingAsync, "success.jobPostingRemoved"),
];
