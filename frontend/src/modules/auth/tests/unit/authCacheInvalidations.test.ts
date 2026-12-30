import { afterEach, beforeEach, describe, expect, it } from "vitest";

import type { AppDispatch } from "@/app/store/create-store";
import { creditsApi } from "@/modules/candidate/credits/infra/api/creditsApi";
import { FakeCreditsReadGateway } from "@/modules/candidate/credits/tests/unit/FakeCreditsReadGateway";
import { createTestStore } from "@/shared/test-utils/createTestStore";
import { MemoryStorage } from "@/shared/test-utils/MemoryStorage";
import HttpException from "@/shared/exceptions/HttpException";

import { authApi } from "../../infra/api/authApi";
import { authLocalStorage } from "../../infra/storage/authLocalStorage";
import type { SessionUser } from "../../models/SessionUser";
import { addPhoneNumberAsync } from "../../usecases/add-phone-number/AddPhoneNumberAsync";
import { sendPendingUiLanguage } from "../../usecases/change-ui-language/ChangeUiLanguageAsync";
import { confirmEmailAsync } from "../../usecases/confirm-email/ConfirmEmailAsync";
import { requestEmailConfirmationAsync } from "../../usecases/request-email-confirmation/RequestEmailConfirmationAsync";
import { verifyOtpAsync } from "../../usecases/verify-otp/VerifyOtpAsync";
import { FakeAuthReadGateway, FakeAuthWriteGateway } from "./FakeAuthGateways";

const ME: SessionUser = {
  id: "u1",
  countryCode: "CM",
  uiLanguage: "fr",
  phoneNumber: "+237612345678",
  email: null,
  emailVerified: false,
  hasGoogleSignIn: false,
  isAdmin: false,
};

/** Store de test avec le compte déjà lu une fois. */
async function signedIn() {
  const read = new FakeAuthReadGateway();
  const write = new FakeAuthWriteGateway();
  read.me = async () => ME;
  const { store, dispatch } = createTestStore({
    auth: { authReadGateway: read, authWriteGateway: write },
  });
  await store.dispatch(authApi.endpoints.getMe.initiate());

  const settled = () => new Promise((resolve) => setTimeout(resolve, 0));

  return { dispatch, read, write, settled };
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

describe("Le compte connecté se relit après une écriture qui le change", () => {
  it.each([
    [
      "un code juste (UC-003)",
      (d: AppDispatch) =>
        d(verifyOtpAsync({ phoneNumber: "+237612345678", code: "123456" })),
    ],
    [
      "un numéro ajouté (UC-012)",
      (d: AppDispatch) =>
        d(
          addPhoneNumberAsync({ phoneNumber: "+237612345678", code: "123456" }),
        ),
    ],
    [
      "une adresse enregistrée (UC-008)",
      (d: AppDispatch) =>
        d(requestEmailConfirmationAsync({ email: "awa@example.com" })),
    ],
    [
      "une adresse confirmée (UC-009)",
      (d: AppDispatch) => d(confirmEmailAsync({ token: "t" })),
    ],
  ])("après %s", async (_name, write) => {
    const { dispatch, read, settled } = await signedIn();

    await write(dispatch);
    await settled();

    expect(read.meCalls).toBe(2);
  });

  it("un numéro ajouté relit aussi les crédits : ceux de bienvenue n'attendent plus (UC-021 R12)", async () => {
    const credits = new FakeCreditsReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: { credits: { creditsReadGateway: credits } },
    });
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());

    await dispatch(
      addPhoneNumberAsync({ phoneNumber: "+237612345678", code: "123456" }),
    );
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(credits.calls).toBe(2);
  });

  it("pas après un refus", async () => {
    const { dispatch, read, write, settled } = await signedIn();
    write.addPhoneAnswer = () =>
      Promise.reject(
        new HttpException({
          status: 409,
          message: "",
          code: "PHONE_NUMBER_TAKEN",
        }),
      );

    await dispatch(
      addPhoneNumberAsync({ phoneNumber: "+237612345678", code: "123456" }),
    );
    await settled();

    expect(read.meCalls).toBe(1);
  });

  it("après l'envoi d'une langue en attente, pas quand rien n'est parti (UC-007a)", async () => {
    const { dispatch, read, settled } = await signedIn();

    await dispatch(sendPendingUiLanguage());
    await settled();
    expect(read.meCalls).toBe(1);

    authLocalStorage.setSignedIn(true);
    authLocalStorage.setPendingUiLanguage("en");
    await dispatch(sendPendingUiLanguage());
    await settled();
    expect(read.meCalls).toBe(2);
  });
});
