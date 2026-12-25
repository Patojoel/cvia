import type { PushPermission, PushSupport } from "../../models/Alert";

/** Port vers le navigateur : Notification, service worker et PushManager. */
export interface PushDevice {
  support(): PushSupport;
  permission(): PushPermission;
  /** À appeler pendant un clic, avant toute attente. */
  requestPermission(): Promise<PushPermission>;
  /** L'adresse de l'abonnement du navigateur, ou `null`. */
  subscribedEndpoint(): Promise<string | null>;
  subscribe(publicKey: string): Promise<string>;
  unsubscribe(): Promise<void>;
}
