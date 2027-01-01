import HttpException from "@/shared/exceptions/HttpException";

import type { PushDevice } from "../../gateway/device/PushDevice";
import type { AlertsReadGateway } from "../../gateway/read/AlertsReadGateway";
import type {
  AlertsWriteGateway,
  SavePushSubscription,
} from "../../gateway/write/AlertsWriteGateway";
import type {
  MyJobAlerts,
  NotificationSettings,
  PushPermission,
  PushSupport,
} from "../../models/Alert";
import type { ObtainAlertOffersCommand } from "../../usecases/obtain-alert-offers/ObtainAlertOffersCommand";
import type { OpenAlertOfferCommand } from "../../usecases/open-alert-offer/OpenAlertOfferCommand";
import type { SaveJobAlertCommand } from "../../usecases/save-job-alert/SaveJobAlertCommand";

export class FakeAlertsReadGateway implements AlertsReadGateway {
  alerts: MyJobAlerts = {
    alerts: [],
    offers: [],
    maxAlerts: 3,
    maxFreeOffers: 3,
  };
  notifications: NotificationSettings = {
    pushPublicKey: "cle",
    hasPush: false,
    emailVerified: false,
    remindsDeadlines: true,
    deadlines: [],
  };
  calls = { alerts: 0, notifications: 0 };

  async getMyJobAlerts() {
    this.calls.alerts++;
    return this.alerts;
  }

  async getMyNotifications() {
    this.calls.notifications++;
    return { ...this.notifications };
  }
}

export class FakeAlertsWriteGateway implements AlertsWriteGateway {
  saved: SaveJobAlertCommand[] = [];
  deleted: string[] = [];
  opened: OpenAlertOfferCommand[] = [];
  obtained: ObtainAlertOffersCommand[] = [];
  reminders: boolean[] = [];
  subscriptions: SavePushSubscription[] = [];
  forgotten: string[] = [];
  refusal: HttpException | null = null;
  /** Appels dans l'ordre, partagés avec d'autres fakes. */
  journal: string[] = [];

  private refuse() {
    if (this.refusal) throw this.refusal;
  }

  async saveJobAlert(command: SaveJobAlertCommand) {
    this.saved.push(command);
    this.refuse();
  }

  async deleteJobAlert(alertId: string) {
    this.deleted.push(alertId);
    this.refuse();
  }

  async openAlertOffer(command: OpenAlertOfferCommand) {
    this.opened.push(command);
    this.refuse();
    return { offerId: command.alertOfferId };
  }

  async obtainAlertOffers(command: ObtainAlertOffersCommand) {
    this.obtained.push(command);
    this.refuse();
    return { searchId: command.searchId };
  }

  async setDeadlineReminders(remindsDeadlines: boolean) {
    this.reminders.push(remindsDeadlines);
    this.refuse();
  }

  async savePushSubscription(subscription: SavePushSubscription) {
    this.subscriptions.push(subscription);
    this.refuse();
  }

  async deletePushSubscription(subscriptionId: string) {
    this.journal.push("deletePushSubscription");
    this.forgotten.push(subscriptionId);
    this.refuse();
  }
}

/** Un téléphone réglable : ce qu'il sait faire et ce que le candidat répond. */
export class FakePushDevice implements PushDevice {
  supported: PushSupport = "supported";
  current: PushPermission = "default";
  answer: PushPermission = "granted";
  endpoint: string | null = null;
  asked = 0;
  keys: string[] = [];
  unsubscribed = 0;

  support() {
    return this.supported;
  }
  permission() {
    return this.current;
  }
  async requestPermission() {
    this.asked++;
    this.current = this.answer;
    return this.answer;
  }
  async subscribedEndpoint() {
    return this.endpoint;
  }
  async subscribe(publicKey: string) {
    this.keys.push(publicKey);
    this.endpoint = "https://push.example/abonnement";
    return this.endpoint;
  }
  async unsubscribe() {
    this.unsubscribed++;
    this.endpoint = null;
  }
}
