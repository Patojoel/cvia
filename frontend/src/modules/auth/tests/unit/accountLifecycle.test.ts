import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";
import HttpException from "@/shared/exceptions/HttpException";
import { MemoryStorage } from "@/shared/test-utils/MemoryStorage";

import { authApi } from "../../infra/api/authApi";
import { authLocalStorage } from "../../infra/storage/authLocalStorage";
import {
  deletionCodeChannel,
  deletionConfirmation,
  mayLinkGoogle,
  otherOpenCountries,
  type SessionUser,
} from "../../models/SessionUser";
import { changeCountryAsync } from "../../usecases/change-country/ChangeCountryAsync";
import { deleteAccountAsync } from "../../usecases/delete-account/DeleteAccountAsync";
import { requestAccountDeletionCodeAsync } from "../../usecases/request-account-deletion-code/RequestAccountDeletionCodeAsync";
import {
  CAMEROON,
  FakeAuthReadGateway,
  FakeAuthWriteGateway,
} from "./FakeAuthGateways";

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

const settled = () => new Promise((resolve) => setTimeout(resolve, 0));

async function signedIn() {
  const read = new FakeAuthReadGateway();
  const write = new FakeAuthWriteGateway();
  read.me = async () => ME;
  const { store, dispatch } = createTestStore({
    auth: { authReadGateway: read, authWriteGateway: write },
  });
  await store.dispatch(authApi.endpoints.getMe.initiate());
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

describe("UC-010 : confirmer la suppression", () => {
  it("par un code avec un numéro, par Google sans numéro", () => {
    expect(deletionConfirmation(ME)).toBe("code");
    expect(
      deletionConfirmation({ ...ME, phoneNumber: null, hasGoogleSignIn: true }),
    ).toBe("google");
    expect(deletionConfirmation(undefined)).toBeNull();
  });

  it("UC-111 : le code suit le canal ouvert dans le pays du compte", () => {
    const countries = [
      { ...CAMEROON, code: "SN", otpChannels: ["sms" as const] },
      CAMEROON,
    ];
    expect(deletionCodeChannel(ME, countries)).toBe("whatsapp");
    expect(deletionCodeChannel({ ...ME, countryCode: "SN" }, countries)).toBe(
      "sms",
    );
    expect(deletionCodeChannel(ME, undefined)).toBe("whatsapp");
  });

  it("le code part sur le canal choisi", async () => {
    const { dispatch, write } = await signedIn();

    const result = await dispatch(
      requestAccountDeletionCodeAsync({ channel: "whatsapp" }),
    ).unwrap();

    expect(write.deletionCodeRequests).toEqual([{ channel: "whatsapp" }]);
    expect(result.resendAfterSeconds).toBe(60);
  });

  it("une suppression réussie fait oublier le compte à ce téléphone", async () => {
    const { store, dispatch, write } = await signedIn();
    authLocalStorage.setSignedIn(true);

    const result = await dispatch(
      deleteAccountAsync({ code: "123456" }),
    ).unwrap();

    expect(write.deletions).toEqual([{ code: "123456" }]);
    expect(result.purgeAfter.toISOString()).toBe("2027-01-20T10:00:00.000Z");
    expect(authLocalStorage.mayBeSignedIn()).toBe(false);
    expect(
      authApi.endpoints.getMe.select()(store.getState()).data,
    ).toBeUndefined();
  });

  it("un code refusé garde le compte et rend le code métier", async () => {
    const { store, dispatch, write } = await signedIn();
    authLocalStorage.setSignedIn(true);
    write.deleteAnswer = () =>
      Promise.reject(
        new HttpException({ status: 422, message: "", code: "OTP_INVALID" }),
      );

    const result = await dispatch(deleteAccountAsync({ code: "000000" }));

    expect(result.payload).toMatchObject({
      kind: "business",
      code: "OTP_INVALID",
    });
    expect(authLocalStorage.mayBeSignedIn()).toBe(true);
    expect(authApi.endpoints.getMe.select()(store.getState()).data).toEqual(ME);
  });
});

describe("UC-013 : lier Google", () => {
  it("seulement si aucun compte Google n'est lié", () => {
    expect(mayLinkGoogle(ME)).toBe(true);
    expect(mayLinkGoogle({ ...ME, hasGoogleSignIn: true })).toBe(false);
    expect(mayLinkGoogle(undefined)).toBe(false);
  });
});

describe("UC-007b : changer de pays", () => {
  it("propose les pays ouverts autres que celui du compte", () => {
    const countries = [{ code: "CM" }, { code: "SN" }];

    expect(otherOpenCountries(countries, ME)).toEqual([{ code: "SN" }]);
    expect(otherOpenCountries([{ code: "CM" }], ME)).toEqual([]);
    expect(otherOpenCountries(countries, undefined)).toEqual([]);
  });

  it("le nouveau pays part à l'API et le compte se relit", async () => {
    const { dispatch, read, write } = await signedIn();

    await dispatch(changeCountryAsync({ countryCode: "SN" })).unwrap();
    await settled();

    expect(write.countries).toEqual(["SN"]);
    expect(read.meCalls).toBe(2);
  });

  it("un refus ne relit rien", async () => {
    const { dispatch, read, write } = await signedIn();
    write.countryAnswer = () =>
      Promise.reject(
        new HttpException({
          status: 422,
          message: "",
          code: "COUNTRY_CHANGE_TOO_SOON",
        }),
      );

    const result = await dispatch(changeCountryAsync({ countryCode: "SN" }));
    await settled();

    expect(result.payload).toMatchObject({ code: "COUNTRY_CHANGE_TOO_SOON" });
    expect(read.meCalls).toBe(1);
  });
});
