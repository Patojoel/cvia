import type { MyJobAlerts, NotificationSettings } from "../../models/Alert";

export interface AlertsReadGateway {
  getMyJobAlerts(signal?: AbortSignal): Promise<MyJobAlerts>;
  getMyNotifications(signal?: AbortSignal): Promise<NotificationSettings>;
}
