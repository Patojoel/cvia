import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { deleteApplicationAsync } from "../../usecases/delete-application/DeleteApplicationAsync";
import { recordApplicationStepAsync } from "../../usecases/record-application-step/RecordApplicationStepAsync";
import { removeOfferAsync } from "../../usecases/remove-offer/RemoveOfferAsync";
import { writeApplicationNoteAsync } from "../../usecases/write-application-note/WriteApplicationNoteAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const applicationsSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(deleteApplicationAsync, "success.applicationDeleted"),
  announceWhen(recordApplicationStepAsync, ({ step }) =>
    step === "interview" ? "success.interviewSaved" : "success.stageSaved",
  ),
  announceWhen(removeOfferAsync, "success.offerRemoved"),
  announceWhen(writeApplicationNoteAsync, "success.noteSaved"),
];
