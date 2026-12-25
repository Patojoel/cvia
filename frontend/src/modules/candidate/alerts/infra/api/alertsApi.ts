import { api, gatewayQuery } from "@/app/store/api";

import type {
  MyJobAlerts,
  NotificationSettings,
  ThisDevice,
} from "../../models/Alert";
import { pushSubscriptionStorage } from "../storage/pushSubscriptionStorage";

export const alertsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyJobAlerts: build.query<MyJobAlerts, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.alerts.alertsReadGateway.getMyJobAlerts(signal),
      ),
      providesTags: [{ type: "JobAlerts", id: "LIST" }],
    }),
    getMyNotifications: build.query<NotificationSettings, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.alerts.alertsReadGateway.getMyNotifications(signal),
      ),
      providesTags: [{ type: "Notifications", id: "MINE" }],
    }),
    // Lu sur le téléphone, pas sur le serveur.
    getThisDevice: build.query<ThisDevice, void>({
      queryFn: gatewayQuery(async ({ candidate }) => {
        const device = candidate.alerts.pushDevice;
        const support = device.support();
        const endpoint =
          support === "supported" ? await device.subscribedEndpoint() : null;
        return {
          support,
          permission: device.permission(),
          isSubscribed:
            endpoint !== null && pushSubscriptionStorage.read() !== null,
        };
      }),
      providesTags: [{ type: "Notifications", id: "DEVICE" }],
    }),
  }),
});

export const {
  useGetMyJobAlertsQuery,
  useGetMyNotificationsQuery,
  useGetThisDeviceQuery,
} = alertsApi;
