/** Sans accents, majuscules, tirets ni apostrophes : ce qu'on tape au téléphone. */
const plain = (text: string): string =>
  text
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLocaleLowerCase("fr")
    .replace(/[^\p{L}\p{N}]+/gu, " ")
    .trim();

export const matchesSearch = (text: string, query: string): boolean =>
  plain(text).includes(plain(query));
