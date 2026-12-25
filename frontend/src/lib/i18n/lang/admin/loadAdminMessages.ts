import { withFrenchSpacing } from "../../french-spacing";

/** Les textes de l'espace admin dans la langue affichée. */
export const loadAdminMessages = async (
  locale: string,
): Promise<Record<string, string>> =>
  locale.startsWith("en")
    ? (await import("./admin-en")).adminEnLang
    : withFrenchSpacing((await import("./admin-fr")).adminFrLang);
