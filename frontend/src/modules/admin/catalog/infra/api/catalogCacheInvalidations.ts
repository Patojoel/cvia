import { invalidateWhen } from "@/app/store/invalidate-when";
import { invalidateOnConflict } from "@/modules/admin/config/invalidateOnConflict";

import { activateSourceAsync } from "../../usecases/activate-source/ActivateSourceAsync";
import { changeSourceAccessAsync } from "../../usecases/change-source-access/ChangeSourceAccessAsync";
import { checkSourceRobotsAsync } from "../../usecases/check-source-robots/CheckSourceRobotsAsync";
import { discardSourceAsync } from "../../usecases/discard-source/DiscardSourceAsync";
import { importJobSourcesAsync } from "../../usecases/import-job-sources/ImportJobSourcesAsync";
import { removePostingAsync } from "../../usecases/remove-posting/RemovePostingAsync";
import { reopenSourceAsync } from "../../usecases/reopen-source/ReopenSourceAsync";
import { reviewSourceTermsAsync } from "../../usecases/review-source-terms/ReviewSourceTermsAsync";
import { stopSourceAsync } from "../../usecases/stop-source/StopSourceAsync";
import { trySourceAsync } from "../../usecases/try-source/TrySourceAsync";

const LISTS = [
  { type: "AdminJobCatalog" as const, id: "OVERVIEW" },
  { type: "AdminJobCatalog" as const, id: "SOURCES" },
];
const SOURCE = [{ type: "AdminJobCatalog" as const, id: "SOURCE" }];
const JOURNAL = [{ type: "AdminAudit" as const, id: "LIST" }];

export const adminCatalogCacheInvalidations = [
  invalidateWhen(importJobSourcesAsync, [...LISTS, ...JOURNAL]),
  invalidateOnConflict(importJobSourcesAsync, LISTS),

  invalidateWhen(changeSourceAccessAsync, [...SOURCE, ...LISTS, ...JOURNAL]),
  invalidateOnConflict(changeSourceAccessAsync, SOURCE),
  invalidateWhen(checkSourceRobotsAsync, [...SOURCE, ...JOURNAL]),
  invalidateOnConflict(checkSourceRobotsAsync, SOURCE),
  invalidateWhen(reviewSourceTermsAsync, [...SOURCE, ...JOURNAL]),
  invalidateOnConflict(reviewSourceTermsAsync, SOURCE),
  invalidateWhen(discardSourceAsync, [...SOURCE, ...LISTS, ...JOURNAL]),
  invalidateOnConflict(discardSourceAsync, SOURCE),
  invalidateWhen(reopenSourceAsync, [...SOURCE, ...LISTS, ...JOURNAL]),
  invalidateOnConflict(reopenSourceAsync, SOURCE),
  invalidateWhen(trySourceAsync, SOURCE),
  invalidateOnConflict(trySourceAsync, SOURCE),
  invalidateWhen(activateSourceAsync, [...SOURCE, ...LISTS, ...JOURNAL]),
  invalidateOnConflict(activateSourceAsync, SOURCE),
  invalidateWhen(stopSourceAsync, [...SOURCE, ...LISTS, ...JOURNAL]),
  invalidateOnConflict(stopSourceAsync, SOURCE),
  invalidateWhen(removePostingAsync, [
    { type: "AdminJobCatalog", id: "POSTINGS" },
    ...LISTS,
    ...JOURNAL,
  ]),
];
