import type { AppDependencies } from "@/app/config/dependencies";

import { pushSubscriptionStorage } from "../../infra/storage/pushSubscriptionStorage";

/**
 * À la déconnexion : retire l'abonnement de ce téléphone, au mieux. La demande à
 * l'API part tout de suite, avant la fermeture de la session ; personne
 * n'attend le résultat et aucun échec ne remonte.
 */
export function forgetThisDevice(
  { pushDevice, alertsWriteGateway }: AppDependencies["candidate"]["alerts"],
  { notifyApi = true }: { notifyApi?: boolean } = {},
): void {
  const id = pushSubscriptionStorage.read();
  pushSubscriptionStorage.write(null);
  const ignore = () => {};
  if (id && notifyApi)
    alertsWriteGateway.deletePushSubscription(id).catch(ignore);
  pushDevice.unsubscribe().catch(ignore);
}
