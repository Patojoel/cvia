import {
  invalidateOnRefusal,
  invalidateWhen,
} from "@/app/store/invalidate-when";

import { openAlertOfferAsync } from "../../../alerts/usecases/open-alert-offer/OpenAlertOfferAsync";
import { tailoredCvsApi } from "../../../cvs/infra/api/tailoredCvsApi";
import type { TailoredCv } from "../../../cvs/models/TailoredCv";
import { deleteTailoredCvAsync } from "../../../cvs/usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { requestTailoredCvAsync } from "../../../cvs/usecases/request-tailored-cv/RequestTailoredCvAsync";
import { jobSearchesApi } from "../../../job-searches/infra/api/jobSearchesApi";
import type { JobSearch } from "../../../job-searches/models/JobSearch";
import { openFoundOfferAsync } from "../../../job-searches/usecases/open-found-offer/OpenFoundOfferAsync";
import { offersApi } from "../../../offers/infra/api/offersApi";
import type { JobOffer } from "../../../offers/models/JobOffer";
import { correctJobOfferSheetAsync } from "../../../offers/usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";
import type { WrittenMessage } from "../../models/WrittenMessage";
import { requestWrittenMessageAsync } from "../../usecases/request-written-message/RequestWrittenMessageAsync";
import { applicationsApi } from "./applicationsApi";
import { removeOfferAsync } from "../../usecases/remove-offer/RemoveOfferAsync";
import { deleteApplicationAsync } from "../../usecases/delete-application/DeleteApplicationAsync";
import { recordApplicationStepAsync } from "../../usecases/record-application-step/RecordApplicationStepAsync";
import { sendApplicationAsync } from "../../usecases/send-application/SendApplicationAsync";
import { sendFollowUpAsync } from "../../usecases/send-follow-up/SendFollowUpAsync";
import { writeApplicationNoteAsync } from "../../usecases/write-application-note/WriteApplicationNoteAsync";

const MY_CREDITS = { type: "Credits" as const, id: "MINE" };
const LIST = { type: "Applications" as const, id: "LIST" };
const MY_OFFERS = [{ type: "MyOffers" as const, id: "LIST" }];

/**
 * UC-113 : ce qui change une ligne du tableau. Les tâches de fond (recherche,
 * lecture d'une offre, CV adapté) finissent après la réponse de l'API : leur
 * lecture terminée tient lieu de commande, et l'écran relit à chaque arrivée.
 */
const myOffersInvalidations = [
  invalidateWhen(removeOfferAsync, MY_OFFERS),
  // Elle n'existe déjà plus côté serveur : la copie d'ici est périmée.
  invalidateOnRefusal(
    removeOfferAsync,
    MY_OFFERS,
    (error) => error.code === "JOB_OFFER_NOT_FOUND",
  ),
  invalidateWhen(openFoundOfferAsync, MY_OFFERS),
  invalidateWhen(openAlertOfferAsync, MY_OFFERS),
  invalidateWhen(requestTailoredCvAsync, MY_OFFERS),
  invalidateWhen(deleteTailoredCvAsync, MY_OFFERS),
  invalidateWhen(correctJobOfferSheetAsync, MY_OFFERS),
  invalidateWhen(sendApplicationAsync, MY_OFFERS),
  invalidateWhen(sendFollowUpAsync, MY_OFFERS),
  invalidateWhen(recordApplicationStepAsync, MY_OFFERS),
  invalidateWhen(deleteApplicationAsync, MY_OFFERS),
  invalidateWhen<JobSearch>(
    {
      fulfilled: {
        match: jobSearchesApi.endpoints.getMyJobSearch.matchFulfilled,
      },
    },
    MY_OFFERS,
    (search) => search.status !== "searching",
  ),
  invalidateWhen<JobOffer>(
    {
      fulfilled: { match: offersApi.endpoints.getMyJobOffer.matchFulfilled },
    },
    MY_OFFERS,
    (read) => read.status !== "reading",
  ),
  invalidateWhen<TailoredCv>(
    {
      fulfilled: {
        match: tailoredCvsApi.endpoints.getMyTailoredCv.matchFulfilled,
      },
    },
    MY_OFFERS,
    (cv) => cv.status !== "generating",
  ),
];

/** Ce que chaque écriture change dans le suivi, y compris depuis les CV et les offres. */
export const applicationsCacheInvalidations = [
  ...myOffersInvalidations,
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
