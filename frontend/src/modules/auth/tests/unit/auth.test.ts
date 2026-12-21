import { configureStore } from "@reduxjs/toolkit";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import type { AppDependencies } from "@/app/config/dependencies";
import { api } from "@/app/store/api";
import type { AppDispatch } from "@/app/store/create-store";
import { rootReducer } from "@/app/store/root-reducer";
import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";
import HttpException from "@/shared/exceptions/HttpException";
import { isAuthRoute } from "@/infrastructure/http/sessionRefresh";

import { authApi } from "../../infra/api/authApi";
import { googleStartUrl } from "../../infra/repo/api-routes/google-start-url";
import { AuthFactory } from "../../infra/repo/factory/AuthFactory";
import { authLocalStorage } from "../../infra/storage/authLocalStorage";
import { isValidNationalNumber, toE164 } from "../../models/phoneNumber";
import {
  logOutAsync,
  sendPendingLogOut,
} from "../../usecases/log-out/LogOutAsync";
import { requestOtpAsync } from "../../usecases/request-otp/RequestOtpAsync";
import {
  changeUiLanguageAsync,
  sendPendingUiLanguage,
} from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { verifyOtpAsync } from "../../usecases/verify-otp/VerifyOtpAsync";
import {
  CAMEROON,
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "./FakeAuthGateways";

/** `localStorage` écrit à la main pour l'environnement Node des tests. */
class MemoryStorage {
  private readonly items = new Map<string, string>();
  getItem = (key: string) => this.items.get(key) ?? null;
  setItem = (key: string, value: string) => void this.items.set(key, value);
  removeItem = (key: string) => void this.items.delete(key);
}

function setup() {
  const read = new FakeAuthReadGateway();
  const write = new FakeAuthWriteGateway();
  const extraArgument = {
    auth: { authReadGateway: read, authWriteGateway: write },
    system: {
      status: {
        statusReadGateway: { getStatus: () => Promise.reject(new Error()) },
      },
    },
  } satisfies AppDependencies;

  const store = configureStore({
    reducer: rootReducer,
    middleware: (getDefault) =>
      getDefault({ thunk: { extraArgument } }).concat(api.middleware),
  });

  // Le store réel ajoute la persistance : on garde son type de dispatch pour les thunks.
  const dispatch = store.dispatch as unknown as AppDispatch;

  return { store, dispatch, read, write };
}

beforeEach(() => {
  Object.defineProperty(globalThis, "localStorage", {
    value: new MemoryStorage(),
    configurable: true,
  });
});

afterEach(() => {
  Reflect.deleteProperty(globalThis, "localStorage");
});

describe("Numéro de téléphone (E02)", () => {
  it("accepte un numéro de la longueur du pays, espaces compris", () => {
    expect(isValidNationalNumber(CAMEROON, "6 12 34 56 78")).toBe(true);
    expect(isValidNationalNumber(CAMEROON, "6123456")).toBe(false);
  });

  it("forme le numéro international à partir de l'indicatif", () => {
    expect(toE164(CAMEROON, "6 12-34 56 78")).toBe("+237612345678");
  });

  it("envoie le numéro sans espaces, la langue de l'interface et la version des conditions", () => {
    const command = AuthFactory.toRequestOtpCommand(
      { countryCode: "CM", nationalNumber: "6 12 34 56 78", channel: "sms" },
      "en",
      "2026-12-20",
    );

    expect(command).toEqual({
      countryCode: "CM",
      nationalNumber: "612345678",
      channel: "sms",
      uiLanguage: "en",
      termsVersion: "2026-12-20",
    });
  });

  it("ignore un canal que l'application ne connaît pas", () => {
    const country = AuthFactory.fromCountryApi({
      code: "CM",
      dialCode: "+237",
      nationalNumberLength: 9,
      otpChannels: ["sms", "pigeon"],
      defaultLanguage: "fr",
    });

    expect(country.otpChannels).toEqual(["sms"]);
  });
});

describe("Demande et vérification du code (UC-002, UC-003)", () => {
  it("rend le délai de renvoi donné par l'API", async () => {
    const { dispatch, write } = setup();

    const result = await dispatch(
      requestOtpAsync(
        AuthFactory.toRequestOtpCommand(
          { countryCode: "CM", nationalNumber: "612345678", channel: "sms" },
          "fr",
          "2026-12-20",
        ),
      ),
    );

    expect(result.payload).toMatchObject({ resendAfterSeconds: 60 });
    expect(write.requested).toHaveLength(1);
  });

  it("rend le refus de l'API avec son code et le délai d'attente", async () => {
    const { dispatch, write } = setup();
    write.requestAnswer = () =>
      Promise.reject(
        new HttpException({
          status: 422,
          message: "",
          code: "OTP_RESEND_TOO_EARLY",
          details: { retryAfterSeconds: 42 },
        }),
      );

    const result = await dispatch(
      requestOtpAsync({
        countryCode: "CM",
        nationalNumber: "612345678",
        channel: "sms",
        uiLanguage: "fr",
        termsVersion: "2026-12-20",
      }),
    );

    expect(result.payload).toEqual({
      kind: "business",
      status: 422,
      code: "OTP_RESEND_TOO_EARLY",
      fieldErrors: undefined,
      retryAfterSeconds: 42,
    });
  });

  it("relit le compte connecté après un code juste", async () => {
    const { store, dispatch, read } = setup();
    read.me = async () => ({
      id: "u1",
      countryCode: "CM",
      uiLanguage: "fr",
      phoneNumber: "+237612345678",
      email: null,
      hasGoogleSignIn: false,
    });
    await store.dispatch(authApi.endpoints.getMe.initiate());
    expect(read.meCalls).toBe(1);

    await dispatch(
      verifyOtpAsync({ phoneNumber: "+237612345678", code: "123456" }),
    );
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.meCalls).toBe(2);
  });
});

describe("Déconnexion (UC-006)", () => {
  it("déconnecte ce téléphone auprès de l'API", async () => {
    const { dispatch, write } = setup();

    await dispatch(logOutAsync());

    expect(write.logOutCalls).toBe(1);
    expect(authLocalStorage.hasPendingLogOut()).toBe(false);
  });

  it("garde la déconnexion hors ligne et l'envoie au retour du réseau", async () => {
    const { dispatch, write } = setup();
    write.logOutAnswer = () => Promise.reject(new InternetErrorException());

    await dispatch(logOutAsync());
    expect(authLocalStorage.hasPendingLogOut()).toBe(true);

    write.logOutAnswer = async () => undefined;
    await dispatch(sendPendingLogOut());

    expect(write.logOutCalls).toBe(2);
    expect(authLocalStorage.hasPendingLogOut()).toBe(false);
  });
});

describe("Parrainage et Google (UC-001 R8, UC-004)", () => {
  it("retient un code parrain valide et écarte un code mal formé", () => {
    authLocalStorage.rememberReferralCode("AWA<script>");
    expect(authLocalStorage.getReferralCode()).toBeNull();

    authLocalStorage.rememberReferralCode("AWA123");
    expect(authLocalStorage.getReferralCode()).toBe("AWA123");
  });

  it("part vers Google avec le pays, la langue, les conditions et le code parrain", () => {
    const url = googleStartUrl({
      countryCode: "CM",
      uiLanguage: "fr",
      termsVersion: "2026-12-20",
      referralCode: "AWA123",
    });

    expect(url).toBe(
      "http://localhost:5180/api/v1/auth/google/start?country=CM&language=fr&termsVersion=2026-12-20&referralCode=AWA123",
    );
  });

  it("ne renouvelle jamais la session sur une route d'authentification", () => {
    expect(isAuthRoute("auth/otp/verify")).toBe(true);
    expect(isAuthRoute("/auth/session/refresh")).toBe(true);
    expect(isAuthRoute("me")).toBe(false);
    expect(isAuthRoute("author/1")).toBe(false);
  });
});

describe("Indice de session (aucun 401 pour un visiteur)", () => {
  it("est posé à la connexion et retiré à la déconnexion", async () => {
    const { dispatch } = setup();
    authLocalStorage.setSignedIn(true);
    expect(authLocalStorage.mayBeSignedIn()).toBe(true);

    await dispatch(logOutAsync());

    expect(authLocalStorage.mayBeSignedIn()).toBe(false);
  });
});

describe("Langue du compte (UC-007a)", () => {
  const signedIn = () => authLocalStorage.setSignedIn(true);

  it("envoie la langue choisie et ne garde rien en attente (S4)", async () => {
    const { dispatch, write } = setup();
    signedIn();

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    expect(write.uiLanguages).toEqual(["en"]);
    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });

  it("reporte le choix dans le compte en cache, sans attendre l'API", async () => {
    const { store, dispatch, read, write } = setup();
    signedIn();
    read.me = async () => ({
      id: "u1",
      countryCode: "CM",
      uiLanguage: "fr",
      phoneNumber: "+237612345678",
      email: null,
      hasGoogleSignIn: false,
    });
    await store.dispatch(authApi.endpoints.getMe.initiate());
    let release = () => undefined as void;
    write.uiLanguageAnswer = () =>
      new Promise<void>((resolve) => {
        release = resolve;
      });

    const sending = dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    expect(
      authApi.endpoints.getMe.select()(store.getState()).data?.uiLanguage,
    ).toBe("en");
    release();
    await sending;
  });

  it("garde le choix hors ligne et l'envoie au retour du réseau (S7)", async () => {
    const { dispatch, write } = setup();
    signedIn();
    write.uiLanguageAnswer = () => Promise.reject(new InternetErrorException());

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));
    expect(authLocalStorage.getPendingUiLanguage()).toBe("en");

    write.uiLanguageAnswer = async () => undefined;
    await dispatch(sendPendingUiLanguage());

    expect(write.uiLanguages).toEqual(["en", "en"]);
    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });

  it("n'envoie que le dernier choix fait hors ligne (R7, S8)", async () => {
    const { dispatch, write } = setup();
    signedIn();
    write.uiLanguageAnswer = () => Promise.reject(new InternetErrorException());
    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));
    await dispatch(changeUiLanguageAsync({ uiLanguage: "fr" }));
    write.uiLanguages.length = 0;

    write.uiLanguageAnswer = async () => undefined;
    await dispatch(sendPendingUiLanguage());

    expect(write.uiLanguages).toEqual(["fr"]);
  });

  it("envoie à son tour un choix fait pendant un envoi (R8)", async () => {
    const { dispatch, write } = setup();
    signedIn();
    let release = () => undefined as void;
    write.uiLanguageAnswer = () =>
      new Promise<void>((resolve) => {
        release = resolve;
      });

    const first = dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));
    const second = dispatch(changeUiLanguageAsync({ uiLanguage: "fr" }));
    write.uiLanguageAnswer = async () => undefined;
    release();
    await Promise.all([first, second]);

    expect(write.uiLanguages).toEqual(["en", "fr"]);
    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });

  it("réessaie plus tard après un conflit de version", async () => {
    const { dispatch, write } = setup();
    signedIn();
    write.uiLanguageAnswer = () =>
      Promise.reject(
        new HttpException({ status: 409, message: "", code: "CONCURRENCY_CONFLICT" }),
      );

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    expect(authLocalStorage.getPendingUiLanguage()).toBe("en");
  });

  it("abandonne l'envoi si la session est terminée, la langue reste sur le téléphone (Q1)", async () => {
    const { dispatch, write } = setup();
    signedIn();
    write.uiLanguageAnswer = () =>
      Promise.reject(new HttpException({ status: 401, message: "" }));

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });

  it("n'envoie rien sans session sur ce téléphone", async () => {
    const { dispatch, write } = setup();

    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    expect(write.uiLanguages).toEqual([]);
    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });

  it("oublie le choix en attente à la déconnexion (Q3)", async () => {
    const { dispatch, write } = setup();
    signedIn();
    write.uiLanguageAnswer = () => Promise.reject(new InternetErrorException());
    await dispatch(changeUiLanguageAsync({ uiLanguage: "en" }));

    await dispatch(logOutAsync());

    expect(authLocalStorage.getPendingUiLanguage()).toBeNull();
  });
});
