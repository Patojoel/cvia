/** UC-119 R14 : une annonce de la base, sans son contact. */
export interface CatalogPosting {
  id: string;
  title: string;
  company: string;
  city: string;
  sourceName: string;
  addedOn: string;
  hasContact: boolean;
}

export const POSTING_SEARCH_MIN = 3;
export const POSTING_SEARCH_MAX = 200;

/** Le texte cherché : un titre ou une adresse web, assez long pour en trouver peu. */
export const readPostingSearch = (value: string): string | null => {
  const text = value.trim();
  return text.length >= POSTING_SEARCH_MIN ? text : null;
};
