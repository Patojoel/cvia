import { invalidateWhen } from "@/app/store/invalidate-when";

import { tailoredCvsApi } from "../../../cvs/infra/api/tailoredCvsApi";
import type { TailoredCv } from "../../../cvs/models/TailoredCv";
import { deleteTailoredCvAsync } from "../../../cvs/usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { correctJobOfferSheetAsync } from "../../../offers/usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";
import type { WrittenMessage } from "../../models/WrittenMessage";
import { requestWrittenMessageAsync } from "../../usecases/request-written-message/RequestWrittenMessageAsync";
import { applicationsApi } from "./applicationsApi";
import { deleteApplicationAsync } from "../../usecases/delete-application/DeleteApplicationAsync";
import { recordApplicationStepAsync } from "../../usecases/record-application-step/RecordApplicationStepAsync";
import { sendApplicationAsync } from "../../usecases/send-application/SendApplicationAsync";
import { sendFollowUpAsync } from "../../usecases/send-follow-up/SendFollowUpAsync";
import { writeApplicationNoteAsync } from "../../usecases/write-application-note/WriteApplicationNoteAsync";

const MY_CREDITS = { type: "Credits" as const, id: "MINE" };
const LIST = { type: "Applications" as const, id: "LIST" };

/** Ce que chaque écriture change dans le suivi, y compris depuis les CV et les offres. */
export const applicationsCacheInvalidations = [
  // UC-098 : le crédit est réservé, puis rendu si l'écriture échoue.
  invalidateWhen(requestWrittenMessageAsync, [MY_CREDITS]),
  invalidateWhen<WrittenMessage>(
    {
      fulfilled: {
        match: applicationsApi.endpoints.getMyWrittenMessage.matchFulfilled,
      },
    },
    [MY_CREDITS],
    (message) => message.status === "failed",
  ),
  invalidateWhen(sendApplicationAsync, ["Applications"]),
  invalidateWhen(sendFollowUpAsync, ["Applications"]),
  invalidateWhen(recordApplicationStepAsync, ["Applications"]),
  invalidateWhen(writeApplicationNoteAsync, ["Applications"]),
  // La candidature supprimée ne se relit pas : elle n'existe plus.
  invalidateWhen(deleteApplicationAsync, [LIST]),
  // UC-091 R1 : « à envoyer » suit les CV adaptés, et les titres suivent la fiche.
  invalidateWhen(deleteTailoredCvAsync, ["Applications"]),
  invalidateWhen(correctJobOfferSheetAsync, ["Applications"]),
  invalidateWhen<TailoredCv>(
    {
      fulfilled: {
        match: tailoredCvsApi.endpoints.getMyTailoredCv.matchFulfilled,
      },
    },
    [LIST],
    (cv) => cv.status !== "generating",
  ),
];
