import type { OpenAlertOfferCommand } from "../../usecases/open-alert-offer/OpenAlertOfferCommand";
import type { OpenAlertOfferResponse } from "../../usecases/open-alert-offer/OpenAlertOfferResponse";
import type { SaveJobAlertCommand } from "../../usecases/save-job-alert/SaveJobAlertCommand";

export interface SavePushSubscription {
  id: string;
  endpoint: string;
}

export interface AlertsWriteGateway {
  saveJobAlert(command: SaveJobAlertCommand): Promise<void>;
  deleteJobAlert(alertId: string): Promise<void>;
  openAlertOffer(
    command: OpenAlertOfferCommand,
  ): Promise<OpenAlertOfferResponse>;
  setDeadlineReminders(remindsDeadlines: boolean): Promise<void>;
  savePushSubscription(subscription: SavePushSubscription): Promise<void>;
  deletePushSubscription(subscriptionId: string): Promise<void>;
}
