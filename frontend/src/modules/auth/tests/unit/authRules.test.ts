import { describe, expect, it } from "vitest";

import {
  authStepOf,
  firstAuthStep,
  previousAuthStep,
} from "../../models/authStep";
import { canRetryEmailConfirmation } from "../../models/email";
import { pickOtpChannel } from "../../models/OtpChannel";
import { displayPhoneNumber } from "../../models/phoneNumber";
import {
  isEmailPending,
  mayAddPhoneNumber,
  mayChangeEmail,
  pendingEmailOf,
  type SessionUser,
} from "../../models/SessionUser";
import {
  canSendCode,
  canStartGoogle,
  signInProblems,
} from "../../models/signInForm";
import { CAMEROON } from "./FakeAuthGateways";

describe("Étapes de la connexion (UC-001)", () => {
  it("commence par la présentation, sauf déjà vue ou au retour d'un refus Google", () => {
    expect(firstAuthStep(false, false)).toBe("welcome");
    expect(firstAuthStep(false, true)).toBe("phone");
    expect(firstAuthStep(true, false)).toBe("phone");
  });

  it("lit l'étape de l'URL, et retombe sur la première si elle est inconnue", () => {
    expect(authStepOf("otp", "welcome")).toBe("otp");
    expect(authStepOf("pigeon", "welcome")).toBe("welcome");
    expect(authStepOf(null, "phone")).toBe("phone");
  });

  it("revient à l'étape précédente, jamais avant le premier écran", () => {
    expect(previousAuthStep("otp", "phone")).toBe("phone");
    expect(previousAuthStep("phone", "welcome")).toBe("welcome");
    expect(previousAuthStep("phone", "phone")).toBeUndefined();
    expect(previousAuthStep("welcome", "welcome")).toBeUndefined();
  });
});

describe("Formulaire du numéro (E02)", () => {
  const valid = {
    country: CAMEROON,
    nationalNumber: "612345678",
    consent: true,
    referralCode: "",
  };

  it("envoie le code quand le numéro, l'accord et le code parrain vont", () => {
    expect(canSendCode(signInProblems(valid))).toBe(true);
  });

  it("refuse un numéro trop court, un pays absent ou l'accord manquant", () => {
    expect(signInProblems({ ...valid, nationalNumber: "6123" }).phone).toBe(
      true,
    );
    expect(signInProblems({ ...valid, country: undefined }).phone).toBe(true);
    expect(signInProblems({ ...valid, consent: false }).consent).toBe(true);
  });

  it("refuse un code parrain mal formé, accepte un code vide", () => {
    expect(
      signInProblems({ ...valid, referralCode: "AB-12" }).referralCode,
    ).toBe(true);
    expect(signInProblems(valid).referralCode).toBe(false);
  });

  it("part vers Google sans numéro, mais jamais sans l'accord (UC-004)", () => {
    const noPhone = signInProblems({ ...valid, nationalNumber: "" });
    expect(canSendCode(noPhone)).toBe(false);
    expect(canStartGoogle(noPhone)).toBe(true);
    expect(canStartGoogle(signInProblems({ ...valid, consent: false }))).toBe(
      false,
    );
  });

  it("garde le canal choisi s'il est ouvert, sinon le premier ouvert", () => {
    expect(pickOtpChannel(["sms", "whatsapp"], "whatsapp")).toBe("whatsapp");
    expect(pickOtpChannel(["sms"], "whatsapp")).toBe("sms");
    expect(pickOtpChannel(["whatsapp"], "sms")).toBe("whatsapp");
    expect(pickOtpChannel([], "sms")).toBe("whatsapp");
  });
});

describe("Saisie du code (E03)", () => {
  it("affiche le numéro par paires, sans coupure de ligne", () => {
    expect(displayPhoneNumber("+237", "612345678")).toBe(
      "+237\u00a06\u00a012\u00a034\u00a056\u00a078",
    );
  });
});

describe("Lien de confirmation de l'adresse (UC-009)", () => {
  it("propose de réessayer seulement si le lien n'a pas été consommé", () => {
    expect(canRetryEmailConfirmation({ kind: "network" })).toBe(true);
    expect(canRetryEmailConfirmation({ kind: "server" })).toBe(true);
    expect(canRetryEmailConfirmation({ kind: "rateLimited" })).toBe(true);
    expect(
      canRetryEmailConfirmation({
        kind: "business",
        code: "EMAIL_TOKEN_EXPIRED",
      }),
    ).toBe(false);
    expect(canRetryEmailConfirmation(null)).toBe(false);
  });
});

describe("Compte connecté (E20)", () => {
  const me: SessionUser = {
    id: "u1",
    countryCode: "CM",
    uiLanguage: "fr",
    phoneNumber: null,
    email: "awa@example.com",
    emailVerified: false,
    hasGoogleSignIn: true,
    isAdmin: false,
  };

  it("propose d'ajouter un numéro seulement à un compte qui n'en a pas (UC-012 R13)", () => {
    expect(mayAddPhoneNumber(me)).toBe(true);
    expect(mayAddPhoneNumber({ ...me, phoneNumber: "+237612345678" })).toBe(
      false,
    );
    expect(mayAddPhoneNumber(undefined)).toBe(false);
  });

  it("garde l'adresse en attente tant que le lien n'est pas ouvert (UC-008 A5)", () => {
    expect(isEmailPending(me)).toBe(true);
    expect(pendingEmailOf(me)).toBe("awa@example.com");
    expect(mayChangeEmail(me)).toBe(true);
  });

  it("fige une adresse confirmée, et n'a rien en attente sans adresse (UC-009)", () => {
    const verified = { ...me, emailVerified: true };
    expect(isEmailPending(verified)).toBe(false);
    expect(pendingEmailOf(verified)).toBeNull();
    expect(mayChangeEmail(verified)).toBe(false);
    expect(isEmailPending({ ...me, email: null })).toBe(false);
    expect(mayChangeEmail(undefined)).toBe(false);
  });
});
