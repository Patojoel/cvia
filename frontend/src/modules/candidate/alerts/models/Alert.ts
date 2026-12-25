/** UC-103, UC-104 : alertes d'offres, rappels et notifications, avec leurs règles pures. */

/** `""` : tout contrat. */
export const ALERT_CONTRACTS = [
  "",
  "cdi",
  "cdd",
  "internship",
  "freelance",
  "temporary",
] as const;
export type AlertContract = (typeof ALERT_CONTRACTS)[number];

/** `close` : proches et très proches du CV. */
export const ALERT_LEVELS = ["close", "very_close"] as const;
export type AlertLevel = (typeof ALERT_LEVELS)[number];

export interface JobAlert {
  id: string;
  job: string;
  /** Vide : tout le pays. */
  town: string;
  contractType: AlertContract;
  minLevel: AlertLevel;
}

export interface AlertOffer {
  id: string;
  title: string;
  company: string;
  location: string;
  /** `null` si l'adresse n'est pas en https. */
  url: string | null;
  source: string;
  postedOn: string | null;
  level: AlertLevel;
  isOpened: boolean;
}

export interface MyJobAlerts {
  alerts: JobAlert[];
  offers: AlertOffer[];
  maxAlerts: number;
}

export interface DeadlineOffer {
  offerId: string;
  title: string;
  company: string;
  /** AAAA-MM-JJ. */
  deadline: string;
}

export interface NotificationSettings {
  /** `null` : les notifications ne sont pas branchées. */
  pushPublicKey: string | null;
  /** Au moins un appareil du compte est prévenu. */
  hasPush: boolean;
  emailVerified: boolean;
  remindsDeadlines: boolean;
  deadlines: DeadlineOffer[];
}

export type PushSupport = "supported" | "unsupported" | "needsInstall";
export type PushPermission = "default" | "granted" | "denied";

/** Ce téléphone, tel que le navigateur le voit. */
export interface ThisDevice {
  support: PushSupport;
  permission: PushPermission;
  /** Le navigateur est abonné et nous gardons l'id de cet abonnement. */
  isSubscribed: boolean;
}

export type PushOffer = "hidden" | "install" | "denied" | "ask" | "on";

/** Ce que l'écran propose pour les notifications de ce téléphone. */
export const pushOffer = (
  settings: Pick<NotificationSettings, "pushPublicKey" | "hasPush">,
  device: ThisDevice,
): PushOffer => {
  if (!settings.pushPublicKey || device.support === "unsupported")
    return "hidden";
  if (device.support === "needsInstall") return "install";
  if (device.permission === "denied") return "denied";
  // L'abonnement du navigateur sans celui de l'API (ou l'inverse) se refait.
  return device.permission === "granted" &&
    device.isSubscribed &&
    settings.hasPush
    ? "on"
    : "ask";
};

/** R2 : sans notification ni e-mail vérifié, rien ne part. */
export const needsEmail = (
  settings: Pick<NotificationSettings, "hasPush" | "emailVerified">,
): boolean => !settings.hasPush && !settings.emailVerified;

export const canAddAlert = ({ alerts, maxAlerts }: MyJobAlerts): boolean =>
  alerts.length < maxAlerts;

/** Le texte du champ libre à l'ouverture : une valeur absente des choix. */
export const writtenInitially = (
  saved: string | null,
  choices: readonly string[],
): string => (saved && !choices.includes(saved) ? saved : "");

/** La clé publique VAPID (base64url) en octets, pour `pushManager.subscribe`. */
export const vapidKeyToBytes = (key: string): Uint8Array<ArrayBuffer> => {
  const base64 = key.replaceAll("-", "+").replaceAll("_", "/");
  const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, "=");
  const raw = atob(padded);
  const bytes = new Uint8Array(raw.length);
  for (let i = 0; i < raw.length; i += 1) bytes[i] = raw.charCodeAt(i);
  return bytes;
};
