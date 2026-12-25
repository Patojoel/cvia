import { describe, expect, it } from "vitest";

import { createLanguageSwitcher, loadMessages } from "./i18n-config";

describe("Textes chargés à la demande", () => {
  it("charge les deux langues avec les mêmes clés", async () => {
    const [fr, en] = await Promise.all([
      loadMessages("fr-FR"),
      loadMessages("en-US"),
    ]);

    expect(Object.keys(en).sort()).toEqual(Object.keys(fr).sort());
    expect(fr["loading.app"]).toBeTruthy();
    expect(en["loading.app"]).not.toBe(fr["loading.app"]);
  });

  it("ne garde que la dernière langue demandée", async () => {
    const pending: Record<string, () => void> = {};
    const applied: string[] = [];
    const switchTo = createLanguageSwitcher(
      (locale) =>
        new Promise((resolve) => {
          pending[locale] = () => resolve({ locale });
        }),
      (locale) => applied.push(locale),
    );

    const first = switchTo("en-US");
    const second = switchTo("fr-FR");
    pending["fr-FR"]?.();
    pending["en-US"]?.();
    await Promise.all([first, second]);

    expect(applied).toEqual(["fr-FR"]);
  });
});
