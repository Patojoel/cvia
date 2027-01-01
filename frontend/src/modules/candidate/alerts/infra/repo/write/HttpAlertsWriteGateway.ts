import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type {
  AlertsWriteGateway,
  SavePushSubscription,
} from "../../../gateway/write/AlertsWriteGateway";
import type { ObtainAlertOffersCommand } from "../../../usecases/obtain-alert-offers/ObtainAlertOffersCommand";
import type { ObtainAlertOffersResponse } from "../../../usecases/obtain-alert-offers/ObtainAlertOffersResponse";
import type { OpenAlertOfferCommand } from "../../../usecases/open-alert-offer/OpenAlertOfferCommand";
import type { OpenAlertOfferResponse } from "../../../usecases/open-alert-offer/OpenAlertOfferResponse";
import type { SaveJobAlertCommand } from "../../../usecases/save-job-alert/SaveJobAlertCommand";
import { alertsApiRoutes } from "../api-routes/alerts-api-routes";
import {
  AlertsFactory,
  type ObtainAlertOffersApiDto,
  type ObtainAlertOffersApiRequest,
  type OpenAlertOfferApiDto,
  type SaveJobAlertApiRequest,
  type SavePushSubscriptionApiRequest,
  type SetDeadlineRemindersApiRequest,
} from "../factory/AlertsFactory";

export class HttpAlertsWriteGateway
  extends HttpProvider
  implements AlertsWriteGateway
{
  async saveJobAlert(command: SaveJobAlertCommand): Promise<void> {
    await this.putWithResult<unknown, SaveJobAlertApiRequest>({
      url: alertsApiRoutes.alert(command.id),
      command: AlertsFactory.toSaveApi(command),
    });
  }

  async deleteJobAlert(alertId: string): Promise<void> {
    await this.deleteWithResult({ url: alertsApiRoutes.alert(alertId) });
  }

  async openAlertOffer(
    command: OpenAlertOfferCommand,
  ): Promise<OpenAlertOfferResponse> {
    const body = await this.postWithResult<OpenAlertOfferApiDto>({
      url: alertsApiRoutes.openOffer(command.alertOfferId),
      command: {},
    });
    return AlertsFactory.openedFromApi(body);
  }

  async obtainAlertOffers(
    command: ObtainAlertOffersCommand,
  ): Promise<ObtainAlertOffersResponse> {
    const body = await this.postWithResult<
      ObtainAlertOffersApiDto,
      ObtainAlertOffersApiRequest
    >({
      url: alertsApiRoutes.obtainOffers(command.alertId),
      command: AlertsFactory.toObtainApi(command),
      idempotencyKey: command.idempotencyKey,
    });
    return AlertsFactory.obtainedFromApi(body);
  }

  async setDeadlineReminders(remindsDeadlines: boolean): Promise<void> {
    await this.putWithResult<void, SetDeadlineRemindersApiRequest>({
      url: alertsApiRoutes.notifications,
      command: { remindsDeadlines },
    });
  }

  async savePushSubscription({
    id,
    endpoint,
  }: SavePushSubscription): Promise<void> {
    await this.putWithResult<void, SavePushSubscriptionApiRequest>({
      url: alertsApiRoutes.pushSubscription(id),
      command: { endpoint },
    });
  }

  async deletePushSubscription(subscriptionId: string): Promise<void> {
    await this.deleteWithResult({
      url: alertsApiRoutes.pushSubscription(subscriptionId),
    });
  }
}
