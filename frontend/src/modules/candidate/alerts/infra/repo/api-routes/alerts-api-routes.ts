/** Routes des alertes et des notifications (relatives à `VITE_API_BASE_URL`). */
export const alertsApiRoutes = {
  alerts: "me/job-alerts",
  alert: (alertId: string) => `me/job-alerts/${encodeURIComponent(alertId)}`,
  obtainOffers: (alertId: string) =>
    `me/job-alerts/${encodeURIComponent(alertId)}/searches`,
  openOffer: (alertOfferId: string) =>
    `me/job-alerts/offers/${encodeURIComponent(alertOfferId)}/offer`,
  notifications: "me/notifications",
  pushSubscription: (id: string) =>
    `me/push-subscriptions/${encodeURIComponent(id)}`,
} as const;
