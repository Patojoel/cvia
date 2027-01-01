import { invalidateWhen } from "@/app/store/invalidate-when";

import { deleteJobAlertAsync } from "../../usecases/delete-job-alert/DeleteJobAlertAsync";
import { enablePushAsync } from "../../usecases/enable-push/EnablePushAsync";
import { obtainAlertOffersAsync } from "../../usecases/obtain-alert-offers/ObtainAlertOffersAsync";
import { openAlertOfferAsync } from "../../usecases/open-alert-offer/OpenAlertOfferAsync";
import { saveJobAlertAsync } from "../../usecases/save-job-alert/SaveJobAlertAsync";

const ALERTS = [{ type: "JobAlerts" as const, id: "LIST" }];

export const alertsCacheInvalidations = [
  invalidateWhen(saveJobAlertAsync, ALERTS),
  invalidateWhen(deleteJobAlertAsync, ALERTS),
  // Ces offres ne sont plus « en attente », et le solde a baissé.
  invalidateWhen(obtainAlertOffersAsync, [
    ...ALERTS,
    { type: "JobSearches", id: "LIST" },
    { type: "Credits", id: "MINE" },
  ]),
  // L'offre est marquée ouverte, et existe maintenant dans « Mes offres ».
  invalidateWhen(openAlertOfferAsync, [...ALERTS, "JobOffers"]),
  // Accepté ou refusé : l'état du téléphone a changé.
  invalidateWhen(enablePushAsync, ["Notifications"]),
];
