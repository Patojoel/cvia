import { invalidateWhen } from "@/app/store/invalidate-when";

import { correctJobOfferSheetAsync } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";

/** Ce que chaque écriture du module change. Donner une offre ne change rien de déjà lu. */
export const offersCacheInvalidations = [
  // UC-053 : la fiche et sa version changent ; la comparaison, liée à l'offre, se relit.
  invalidateWhen(correctJobOfferSheetAsync, ["JobOffers"]),
];
