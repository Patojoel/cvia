import type { CvDocument } from "./CvDocument";
import type { TailorLanguage } from "./TailoredCv";

/** UC-097 R1 : le prix d'une traduction, rendu si elle échoue. */
export const TRANSLATION_COST = 2;

const FRENCH = new Set(
  "les des une pour avec dans sur aux par chez que je du et au".split(" "),
);
const ENGLISH = new Set(
  "the and for with from of to by at about new helped handled managed".split(
    " ",
  ),
);

/**
 * La langue d'un CV d'après les petits mots du résumé et des missions, ou
 * `null` si rien ne tranche. Copie de `CvLanguages` du serveur, qui reste juge.
 */
export const cvLanguageOf = (cv: CvDocument): TailorLanguage | null => {
  const words = [
    ...cv.experiences.flatMap((experience) => experience.missions),
    cv.summary,
  ].flatMap((text) => text.toLowerCase().split(/[ '’,.\n]/));
  const french = words.filter((word) => FRENCH.has(word)).length;
  const english = words.filter((word) => ENGLISH.has(word)).length;
  return french === english ? null : french > english ? "fr" : "en";
};

/** R3 : vers la langue que le CV n'a pas ; les deux si on ne la connaît pas. */
export const translationTargets = (
  current: TailorLanguage | null,
): TailorLanguage[] =>
  current === null ? ["en", "fr"] : [current === "fr" ? "en" : "fr"];

export const canAffordTranslation = (balance: number | undefined): boolean =>
  (balance ?? 0) >= TRANSLATION_COST;

/** R6 : le CV à envoyer est d'abord celui qui est dans la langue de l'offre. */
export const inOfferLanguageFirst = <
  TCard extends { language: TailorLanguage | null },
>(
  cards: readonly TCard[],
  offerLanguage: TailorLanguage,
): TCard[] =>
  [...cards].sort(
    (a, b) =>
      Number(b.language === offerLanguage) -
      Number(a.language === offerLanguage),
  );
