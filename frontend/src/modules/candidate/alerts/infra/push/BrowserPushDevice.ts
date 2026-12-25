import type { PushDevice } from "../../gateway/device/PushDevice";
import {
  vapidKeyToBytes,
  type PushPermission,
  type PushSupport,
} from "../../models/Alert";

const READY_TIMEOUT_MS = 10_000;

/** Sur iPhone et iPad, les notifications n'existent que dans l'application installée. */
const isAppleInBrowser = (): boolean => {
  const isApple =
    /iPad|iPhone|iPod/.test(navigator.userAgent) ||
    (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
  return isApple && !window.matchMedia("(display-mode: standalone)").matches;
};

const registration = async () =>
  "serviceWorker" in navigator
    ? navigator.serviceWorker.getRegistration()
    : undefined;

/** Le service worker s'installe peut-être encore ; sans lui, on abandonne. */
const readyRegistration = async (): Promise<ServiceWorkerRegistration> => {
  if (!(await registration())) throw new Error("No service worker");
  return Promise.race([
    navigator.serviceWorker.ready,
    new Promise<never>((_, reject) =>
      setTimeout(
        () => reject(new Error("Service worker not ready")),
        READY_TIMEOUT_MS,
      ),
    ),
  ]);
};

export class BrowserPushDevice implements PushDevice {
  support(): PushSupport {
    if (typeof window === "undefined") return "unsupported";
    if (isAppleInBrowser()) return "needsInstall";
    return "serviceWorker" in navigator &&
      "PushManager" in window &&
      "Notification" in window
      ? "supported"
      : "unsupported";
  }

  permission(): PushPermission {
    return typeof Notification === "undefined"
      ? "default"
      : Notification.permission;
  }

  requestPermission(): Promise<PushPermission> {
    return Notification.requestPermission();
  }

  async subscribedEndpoint(): Promise<string | null> {
    const found = await (await registration())?.pushManager?.getSubscription();
    return found?.endpoint ?? null;
  }

  async subscribe(publicKey: string): Promise<string> {
    const { pushManager } = await readyRegistration();
    const options = {
      userVisibleOnly: true,
      applicationServerKey: vapidKeyToBytes(publicKey),
    };
    try {
      return (await pushManager.subscribe(options)).endpoint;
    } catch (error: unknown) {
      // Un ancien abonnement avec une autre clé bloque le nouveau.
      const old = await pushManager.getSubscription();
      if (!old) throw error;
      await old.unsubscribe();
      return (await pushManager.subscribe(options)).endpoint;
    }
  }

  async unsubscribe(): Promise<void> {
    const found = await (await registration())?.pushManager?.getSubscription();
    await found?.unsubscribe();
  }
}
