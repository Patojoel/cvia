import { createIntl } from "react-intl";
import { describe, expect, it } from "vitest";

import { EN_LOCALE_MESSAGE } from "@/lib/i18n/lang/en";
import { FR_LOCALE_MESSAGE } from "@/lib/i18n/lang/fr";

import { authErrorMessage } from "../../infra/ui/authErrorMessage";

const messageIn = (language: "fr" | "en") => {
  const intl = createIntl({
    locale: language,
    messages: language === "fr" ? FR_LOCALE_MESSAGE : EN_LOCALE_MESSAGE,
  });
  return (code: string, retryAfterSeconds?: number) =>
    authErrorMessage(
      { kind: "rateLimited", code, retryAfterSeconds },
      ({ id, values }) => intl.formatMessage({ id }, values),
    );
};

describe("Attente annoncée par un refus (UC-111)", () => {
  const french = messageIn("fr");
  const english = messageIn("en");

  it("compte en minutes jusqu'à une heure et demie", () => {
    expect(french("OTP_TOO_MANY_REQUESTS", 61)).toContain("dans 2 min");
    expect(french("PHONE_NUMBER_LOCKED", 900)).toContain("pendant 15 min");
    expect(french("OTP_DAILY_BUDGET_REACHED", 5_400)).toContain("dans 90 min");
  });

  it("compte en heures au-delà, arrondies vers le haut", () => {
    expect(french("OTP_TOO_MANY_REQUESTS", 5_401)).toContain("dans 2 heures");
    expect(french("TOO_MANY_REQUESTS", 86_400)).toContain("dans 24 heures");
    expect(english("TOO_MANY_REQUESTS", 86_400)).toContain("in 24 hours");
  });

  it("reste vague quand l'API ne dit pas combien de temps attendre", () => {
    expect(french("TOO_MANY_REQUESTS")).toContain("dans quelques minutes");
    expect(english("TOO_MANY_REQUESTS")).toContain("in a few minutes");
  });
});
