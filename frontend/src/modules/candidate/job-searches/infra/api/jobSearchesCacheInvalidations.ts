import { invalidateWhen } from "@/app/store/invalidate-when";

import { isInProgress, type JobSearch } from "../../models/JobSearch";
import { openFoundOfferAsync } from "../../usecases/open-found-offer/OpenFoundOfferAsync";
import { rankOffersAsync } from "../../usecases/rank-offers/RankOffersAsync";
import { requestJobSearchAsync } from "../../usecases/request-job-search/RequestJobSearchAsync";
import { searchElsewhereAsync } from "../../usecases/search-elsewhere/SearchElsewhereAsync";
import { jobSearchesApi } from "./jobSearchesApi";

const MY_CREDITS = { type: "Credits" as const, id: "MINE" };
const LIST = { type: "JobSearches" as const, id: "LIST" };

/** Ce que les recherches changent. Une recherche lue terminée tient lieu de commande. */
export const jobSearchesCacheInvalidations = [
  invalidateWhen(requestJobSearchAsync, [LIST, MY_CREDITS]),
  // Des crédits sont réservés, et la recherche se relit jusqu'à la fin.
  invalidateWhen(searchElsewhereAsync, ["JobSearches", MY_CREDITS]),
  invalidateWhen(rankOffersAsync, ["JobSearches"]),
  // Prête : débit confirmé. En échec : crédits rendus. La liste change d'état.
  invalidateWhen<JobSearch>(
    {
      fulfilled: {
        match: jobSearchesApi.endpoints.getMyJobSearch.matchFulfilled,
      },
    },
    [LIST, MY_CREDITS],
    (search) => !isInProgress(search),
  ),
  // R8 : l'offre est marquée ouverte, et existe maintenant dans « Mes offres ».
  invalidateWhen(openFoundOfferAsync, ["JobSearches", "JobOffers"]),
];
