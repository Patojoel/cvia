import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { AlertsReadGateway } from "../../../gateway/read/AlertsReadGateway";
import type { MyJobAlerts, NotificationSettings } from "../../../models/Alert";
import { alertsApiRoutes } from "../api-routes/alerts-api-routes";
import {
  AlertsFactory,
  type JobAlertsApiDto,
  type NotificationsApiDto,
} from "../factory/AlertsFactory";

export class HttpAlertsReadGateway
  extends HttpProvider
  implements AlertsReadGateway
{
  async getMyJobAlerts(signal?: AbortSignal): Promise<MyJobAlerts> {
    const body = await this.getWithResult<JobAlertsApiDto>({
      url: alertsApiRoutes.alerts,
      signal,
    });
    return AlertsFactory.alertsFromApi(body);
  }

  async getMyNotifications(
    signal?: AbortSignal,
  ): Promise<NotificationSettings> {
    const body = await this.getWithResult<NotificationsApiDto>({
      url: alertsApiRoutes.notifications,
      signal,
    });
    return AlertsFactory.notificationsFromApi(body);
  }
}
