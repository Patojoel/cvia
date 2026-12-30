import { parseChoices, type SearchChoices } from "../../models/SearchChoices";

const KEY = "cv-ia:job-search-choices";

/** Pays, ville, à distance et nombre d'offres, gardés sur ce téléphone. */
export const searchChoicesStorage = {
  read: (): SearchChoices => {
    try {
      return parseChoices(localStorage.getItem(KEY));
    } catch {
      return parseChoices(null);
    }
  },
  write: (choices: SearchChoices): void => {
    try {
      localStorage.setItem(KEY, JSON.stringify(choices));
    } catch {
      // Stockage indisponible : les choix vaudront pour cette fois seulement.
    }
  },
};
