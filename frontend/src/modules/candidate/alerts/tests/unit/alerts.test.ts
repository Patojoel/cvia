import { afterEach, beforeEach, describe, expect, it } from "vitest";

import type { AppDispatch } from "@/app/store/create-store";
import { logOutAsync } from "@/modules/auth/usecases/log-out/LogOutAsync";
import { FakeAuthWriteGateway } from "@/modules/auth/tests/unit/FakeAuthGateways";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";
import { MemoryStorage } from "@/shared/test-utils/MemoryStorage";

import { alertsApi } from "../../infra/api/alertsApi";
import { AlertsFactory } from "../../infra/repo/factory/AlertsFactory";
import { pushSubscriptionStorage } from "../../infra/storage/pushSubscriptionStorage";
import {
  canAddAlert,
  needsEmail,
  purchaseOfOthers,
  pushOffer,
  vapidKeyToBytes,
  writtenInitially,
  type ThisDevice,
} from "../../models/Alert";
import { deleteJobAlertAsync } from "../../usecases/delete-job-alert/DeleteJobAlertAsync";
import { enablePushAsync } from "../../usecases/enable-push/EnablePushAsync";
import { obtainAlertOffersAsync } from "../../usecases/obtain-alert-offers/ObtainAlertOffersAsync";
import { openAlertOfferAsync } from "../../usecases/open-alert-offer/OpenAlertOfferAsync";
import { saveJobAlertAsync } from "../../usecases/save-job-alert/SaveJobAlertAsync";
import { setDeadlineRemindersAsync } from "../../usecases/set-deadline-reminders/SetDeadlineRemindersAsync";
import {
  FakeAlertsReadGateway,
  FakeAlertsWriteGateway,
  FakePushDevice,
} from "./FakeAlertsGateways";

const ALERT = {
  id: "a1",
  job: "Comptable",
  town: "Douala",
  contractType: "cdi" as const,
  minLevel: "close" as const,
};

const setup = () => {
  const read = new FakeAlertsReadGateway();
  const write = new FakeAlertsWriteGateway();
  const device = new FakePushDevice();
  const test = createTestStore({
    candidate: {
      alerts: {
        alertsReadGateway: read,
        alertsWriteGateway: write,
        pushDevice: device,
      },
    },
  });
  return { ...test, read, write, device };
};

const original = globalThis.localStorage;
beforeEach(() => {
  globalThis.localStorage = new MemoryStorage() as unknown as Storage;
});
afterEach(() => {
  globalThis.localStorage = original;
});

describe("Alertes : règles", () => {
  const phone: ThisDevice = {
    support: "supported",
    permission: "default",
    isSubscribed: false,
  };
  const settings = { pushPublicKey: "cle", hasPush: false };

  it("propose les notifications selon le navigateur et la clé", () => {
    expect(pushOffer({ ...settings, pushPublicKey: null }, phone)).toBe(
      "hidden",
    );
    expect(pushOffer(settings, { ...phone, support: "unsupported" })).toBe(
      "hidden",
    );
    expect(pushOffer(settings, { ...phone, support: "needsInstall" })).toBe(
      "install",
    );
    expect(pushOffer(settings, { ...phone, permission: "denied" })).toBe(
      "denied",
    );
    expect(pushOffer(settings, phone)).toBe("ask");
  });

  it("n'est « prévenu » que si le navigateur, ce téléphone et l'API s'accordent", () => {
    const on: ThisDevice = {
      ...phone,
      permission: "granted",
      isSubscribed: true,
    };

    expect(pushOffer({ ...settings, hasPush: true }, on)).toBe("on");
    expect(pushOffer(settings, on)).toBe("ask");
    expect(
      pushOffer({ ...settings, hasPush: true }, { ...on, isSubscribed: false }),
    ).toBe("ask");
  });

  it("R2 : invite à ajouter un e-mail quand rien ne peut partir", () => {
    expect(needsEmail({ hasPush: false, emailVerified: false })).toBe(true);
    expect(needsEmail({ hasPush: true, emailVerified: false })).toBe(false);
    expect(needsEmail({ hasPush: false, emailVerified: true })).toBe(false);
  });

  it("R2 : 3 alertes au plus", () => {
    const full = { alerts: [ALERT, ALERT, ALERT], maxAlerts: 3 };

    expect(canAddAlert(full)).toBe(false);
    expect(canAddAlert({ ...full, alerts: [ALERT] })).toBe(true);
  });

  it("écrit dans le champ libre ce qui n'est pas dans les choix", () => {
    expect(writtenInitially("Caissière", ["Comptable"])).toBe("Caissière");
    expect(writtenInitially("Comptable", ["Comptable"])).toBe("");
    expect(writtenInitially("", ["Comptable"])).toBe("");
    expect(writtenInitially(null, [])).toBe("");
  });

  it("prend toutes les autres offres, 20 au plus en une fois", () => {
    expect(purchaseOfOthers({ offers: 7, credits: 4 })).toEqual({
      offers: 7,
      credits: 4,
      takesAll: true,
    });
    expect(purchaseOfOthers({ offers: 45, credits: 23 })).toEqual({
      offers: 20,
      credits: 10,
      takesAll: false,
    });
  });

  it("convertit la clé publique base64url en octets", () => {
    expect([...vapidKeyToBytes("-_8")]).toEqual([251, 255]);
    expect([...vapidKeyToBytes("AQID")]).toEqual([1, 2, 3]);
  });
});

describe("Alertes : Factory", () => {
  it("absorbe l'inconnu et n'accepte qu'un lien en https", () => {
    expect(
      AlertsFactory.alertFromApi({
        ...ALERT,
        contractType: "autre",
        minLevel: "autre",
        createdAt: "2026-12-25T00:00:00Z",
        isWaiting: true,
        others: { offers: 6, credits: 3 },
      }),
    ).toEqual({
      ...ALERT,
      contractType: "",
      isWaiting: true,
      others: { offers: 6, credits: 3 },
    });
    expect(
      AlertsFactory.offerFromApi({
        id: "o1",
        alertId: "a1",
        title: "Comptable",
        company: "",
        location: "",
        url: "http://exemple.cm",
        source: "exemple.cm",
        postedOn: null,
        level: "very_close",
        foundAt: "2026-12-25T00:00:00Z",
        isOpened: false,
      }),
    ).toMatchObject({ id: "o1", level: "very_close" });
  });

  it("préremplit une nouvelle alerte avec la recherche en cours", () => {
    const prefill = AlertsFactory.prefillFromParams(
      new URLSearchParams("job=Comptable&town="),
    );

    expect(
      AlertsFactory.toFormValues(undefined, { id: "n1", ...prefill }),
    ).toEqual({
      id: "n1",
      job: "Comptable",
      town: "",
      contractType: "",
      minLevel: "close",
    });
    expect(AlertsFactory.toFormValues(ALERT, { id: "n1", ...prefill })).toEqual(
      ALERT,
    );
  });
});

describe("Alertes : écritures et invalidations", () => {
  const changes: [string, (dispatch: AppDispatch) => Promise<unknown>][] = [
    ["enregistrer", (dispatch) => dispatch(saveJobAlertAsync(ALERT)).unwrap()],
    [
      "arrêter",
      (dispatch) => dispatch(deleteJobAlertAsync({ alertId: "a1" })).unwrap(),
    ],
    [
      "ouvrir une offre",
      (dispatch) =>
        dispatch(openAlertOfferAsync({ alertOfferId: "o1" })).unwrap(),
    ],
  ];

  it.each(changes)("%s fait relire les alertes", async (_name, change) => {
    const { store, dispatch, read } = setup();
    await store.dispatch(alertsApi.endpoints.getMyJobAlerts.initiate());

    await change(dispatch);
    await Promise.all(store.dispatch(alertsApi.util.getRunningQueriesThunk()));

    expect(read.calls.alerts).toBe(2);
  });

  it("rend le code du refus et ne relit rien", async () => {
    const { store, dispatch, read, write } = setup();
    write.refusal = new HttpException({
      status: 422,
      message: "Unprocessable",
      code: "JOB_ALERT_LIMIT",
    });
    await store.dispatch(alertsApi.endpoints.getMyJobAlerts.initiate());

    await expect(
      dispatch(saveJobAlertAsync(ALERT)).unwrap(),
    ).rejects.toMatchObject({ code: "JOB_ALERT_LIMIT" });
    expect(read.calls.alerts).toBe(1);
  });

  const reminds = (test: ReturnType<typeof setup>) =>
    alertsApi.endpoints.getMyNotifications.select()(test.store.getState()).data
      ?.remindsDeadlines;

  it("bascule le rappel tout de suite", async () => {
    const test = setup();
    await test.store.dispatch(
      alertsApi.endpoints.getMyNotifications.initiate(),
    );

    const sent = test.dispatch(
      setDeadlineRemindersAsync({ remindsDeadlines: false }),
    );
    expect(reminds(test)).toBe(false);
    await sent.unwrap();

    expect(test.write.reminders).toEqual([false]);
    expect(reminds(test)).toBe(false);
  });

  it("remet le rappel comme avant sur un refus", async () => {
    const test = setup();
    test.write.refusal = new HttpException({ status: 500, message: "Error" });
    await test.store.dispatch(
      alertsApi.endpoints.getMyNotifications.initiate(),
    );

    await test.dispatch(setDeadlineRemindersAsync({ remindsDeadlines: false }));

    expect(reminds(test)).toBe(true);
  });
});

describe("Notifications du téléphone", () => {
  it("accordé : abonne avec la clé, l'envoie à l'API et garde l'id", async () => {
    const { dispatch, write, device } = setup();

    const result = await dispatch(
      enablePushAsync({ publicKey: "cle" }),
    ).unwrap();

    expect(result.outcome).toBe("on");
    expect(device.keys).toEqual(["cle"]);
    expect(write.subscriptions).toHaveLength(1);
    expect(pushSubscriptionStorage.read()).toBe(write.subscriptions[0]?.id);
  });

  it("réutilise l'id gardé", async () => {
    const { dispatch, write } = setup();
    pushSubscriptionStorage.write("garde");

    await dispatch(enablePushAsync({ publicKey: "cle" })).unwrap();

    expect(write.subscriptions[0]?.id).toBe("garde");
  });

  it("refusé : rien n'est abonné ni envoyé", async () => {
    const { dispatch, write, device } = setup();
    device.answer = "denied";

    const result = await dispatch(
      enablePushAsync({ publicKey: "cle" }),
    ).unwrap();

    expect(result.outcome).toBe("denied");
    expect(device.keys).toEqual([]);
    expect(write.subscriptions).toEqual([]);
  });

  it("refus de l'API : l'id n'est pas gardé, l'écran reproposera", async () => {
    const { dispatch, write } = setup();
    write.refusal = new HttpException({
      status: 422,
      message: "Unprocessable",
      code: "PUSH_SUBSCRIPTION_INVALID",
    });

    await expect(
      dispatch(enablePushAsync({ publicKey: "cle" })).unwrap(),
    ).rejects.toMatchObject({ code: "PUSH_SUBSCRIPTION_INVALID" });
    expect(pushSubscriptionStorage.read()).toBeNull();
  });

  const thisDevice = async (test: ReturnType<typeof setup>) =>
    (
      await test.store.dispatch(
        alertsApi.endpoints.getThisDevice.initiate(undefined, {
          forceRefetch: true,
        }),
      )
    ).data;

  it("un abonnement sans id gardé, ou l'inverse, ne compte pas", async () => {
    const test = setup();
    test.device.endpoint = "https://push.example/ancien";
    expect((await thisDevice(test))?.isSubscribed).toBe(false);

    test.device.endpoint = null;
    pushSubscriptionStorage.write("garde");
    expect((await thisDevice(test))?.isSubscribed).toBe(false);

    test.device.endpoint = "https://push.example/ancien";
    expect((await thisDevice(test))?.isSubscribed).toBe(true);
  });

  it("navigateur qui ne sait pas : on ne le questionne pas", async () => {
    const test = setup();
    test.device.supported = "unsupported";

    expect(await thisDevice(test)).toMatchObject({
      support: "unsupported",
      isSubscribed: false,
    });
  });

  const signOut = () => {
    const write = new FakeAlertsWriteGateway();
    const device = new FakePushDevice();
    const auth = new FakeAuthWriteGateway();
    const logOut = auth.logOut.bind(auth);
    auth.logOut = async () => {
      write.journal.push("logOut");
      return logOut();
    };
    const { dispatch } = createTestStore({
      auth: { authWriteGateway: auth },
      candidate: {
        alerts: { alertsWriteGateway: write, pushDevice: device },
      },
    });
    return { dispatch, write, device };
  };

  it("déconnexion : retire l'abonnement avant de fermer la session", async () => {
    const { dispatch, write, device } = signOut();
    pushSubscriptionStorage.write("garde");

    await dispatch(logOutAsync()).unwrap();

    expect(write.journal).toEqual(["deletePushSubscription", "logOut"]);
    expect(write.forgotten).toEqual(["garde"]);
    expect(device.unsubscribed).toBe(1);
    expect(pushSubscriptionStorage.read()).toBeNull();
  });

  it("déconnexion : un échec ne bloque pas la sortie", async () => {
    const { dispatch, write } = signOut();
    pushSubscriptionStorage.write("garde");
    write.deletePushSubscription = () => new Promise<void>(() => {});

    await dispatch(logOutAsync()).unwrap();

    expect(write.journal).toEqual(["logOut"]);
  });
});

describe("UC-121 A3 : les autres offres du matin", () => {
  it("s'achètent une fois, puis l'alerte se relit", async () => {
    const { read, write, store, dispatch } = setup();
    await store.dispatch(alertsApi.endpoints.getMyJobAlerts.initiate());

    const response = await dispatch(
      obtainAlertOffersAsync({
        alertId: "a1",
        searchId: "s1",
        offers: 6,
        idempotencyKey: "cle-1",
      }),
    ).unwrap();
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(response).toEqual({ searchId: "s1" });
    expect(write.obtained).toEqual([
      { alertId: "a1", searchId: "s1", offers: 6, idempotencyKey: "cle-1" },
    ]);
    expect(read.calls.alerts).toBe(2);
  });
});
