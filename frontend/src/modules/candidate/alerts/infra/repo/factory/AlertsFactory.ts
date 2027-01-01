import type { components } from "@/shared/api/openapi";

import {
  ALERT_CONTRACTS,
  type AlertOffer,
  type JobAlert,
  type MyJobAlert,
  type MyJobAlerts,
  type NotificationSettings,
} from "../../../models/Alert";
import type { ObtainAlertOffersCommand } from "../../../usecases/obtain-alert-offers/ObtainAlertOffersCommand";
import type { ObtainAlertOffersResponse } from "../../../usecases/obtain-alert-offers/ObtainAlertOffersResponse";
import type { OpenAlertOfferResponse } from "../../../usecases/open-alert-offer/OpenAlertOfferResponse";
import type { SaveJobAlertCommand } from "../../../usecases/save-job-alert/SaveJobAlertCommand";

type Schemas = components["schemas"];
export type JobAlertsApiDto = Schemas["JobAlertsReadModel"];
export type JobAlertApiDto = Schemas["JobAlertReadModel"];
export type AlertOfferApiDto = Schemas["AlertOfferReadModel"];
export type NotificationsApiDto = Schemas["NotificationsReadModel"];
export type SaveJobAlertApiRequest = Schemas["SaveJobAlertRequest"];
export type SavePushSubscriptionApiRequest =
  Schemas["SavePushSubscriptionRequest"];
export type SetDeadlineRemindersApiRequest =
  Schemas["SetDeadlineRemindersRequest"];
export type OpenAlertOfferApiDto = Schemas["SubmitJobOfferResponse"];
export type ObtainAlertOffersApiRequest = Schemas["ObtainAlertOffersRequest"];
export type ObtainAlertOffersApiDto = Schemas["JobSearchReadModel"];

/** Ce que la recherche en cours préremplit dans une nouvelle alerte. */
export interface AlertPrefill {
  job: string | null;
  /** `null` : pas de choix ; `""` : tout le pays. */
  town: string | null;
}

export interface AlertFormValues extends AlertPrefill {
  id: string;
  contractType: JobAlert["contractType"];
  minLevel: JobAlert["minLevel"];
}

const contractFromApi = (value: string): JobAlert["contractType"] =>
  ALERT_CONTRACTS.find((contract) => contract === value) ?? "";

/** Une proximité inconnue se lit comme la plus large. */
const levelFromApi = (value: string): JobAlert["minLevel"] =>
  value === "very_close" ? "very_close" : "close";

/** Toutes les conversions du module. */
export const AlertsFactory = {
  alertFromApi(dto: JobAlertApiDto): MyJobAlert {
    return {
      id: dto.id,
      job: dto.job,
      town: dto.town,
      contractType: contractFromApi(dto.contractType),
      minLevel: levelFromApi(dto.minLevel),
      isWaiting: dto.isWaiting,
      others: { offers: dto.others.offers, credits: dto.others.credits },
    };
  },

  offerFromApi(dto: AlertOfferApiDto): AlertOffer {
    return {
      id: dto.id,
      title: dto.title,
      company: dto.company,
      location: dto.location,
      postedOn: dto.postedOn,
      level: levelFromApi(dto.level),
      isOpened: dto.isOpened,
    };
  },

  alertsFromApi(dto: JobAlertsApiDto): MyJobAlerts {
    return {
      alerts: dto.alerts.map(AlertsFactory.alertFromApi),
      offers: dto.offers.map(AlertsFactory.offerFromApi),
      maxAlerts: dto.maxAlerts,
      maxFreeOffers: dto.maxFreeOffers,
    };
  },

  notificationsFromApi(dto: NotificationsApiDto): NotificationSettings {
    return {
      pushPublicKey: dto.pushPublicKey || null,
      hasPush: dto.hasPush,
      emailVerified: dto.emailVerified,
      remindsDeadlines: dto.remindsDeadlines,
      deadlines: dto.deadlines.map((deadline) => ({ ...deadline })),
    };
  },

  /** `?job=&town=` de l'adresse : la recherche d'où l'on vient. */
  prefillFromParams(params: URLSearchParams): AlertPrefill {
    return { job: params.get("job"), town: params.get("town") };
  },

  /** Sans alerte : un nouvel id, et ce que la recherche préremplit. */
  toFormValues(
    alert: JobAlert | undefined,
    fresh: AlertPrefill & { id: string },
  ): AlertFormValues {
    return (
      alert ?? {
        id: fresh.id,
        job: fresh.job,
        town: fresh.town,
        contractType: "",
        minLevel: "close",
      }
    );
  },

  toSaveApi(command: SaveJobAlertCommand): SaveJobAlertApiRequest {
    return {
      job: command.job.trim(),
      town: command.town.trim(),
      contractType: command.contractType,
      minLevel: command.minLevel,
    };
  },

  toObtainApi(command: ObtainAlertOffersCommand): ObtainAlertOffersApiRequest {
    return { id: command.searchId, offers: command.offers };
  },

  obtainedFromApi(dto: ObtainAlertOffersApiDto): ObtainAlertOffersResponse {
    return { searchId: dto.id };
  },

  openedFromApi(dto: OpenAlertOfferApiDto): OpenAlertOfferResponse {
    return { offerId: dto.offerId };
  },
};
