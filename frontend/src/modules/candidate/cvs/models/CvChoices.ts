/** UC-039 : les réponses proposées dans le pays du compte ; des listes vides si rien n'y est préparé. */
export interface Occupation {
  title: string;
  /** La forme féminine, ou null si elle est la même. */
  feminineTitle: string | null;
  tasks: string[];
  skills: string[];
}

export interface CvChoices {
  occupations: Occupation[];
  cities: string[];
  degrees: string[];
  languages: string[];
}

export const NO_CHOICES: CvChoices = {
  occupations: [],
  cities: [],
  degrees: [],
  languages: [],
};

/** Sans accents ni majuscules, pour comparer ce que le candidat écrit. */
const plain = (value: string): string =>
  value
    .normalize("NFD")
    .replace(/\p{Mn}/gu, "")
    .toLowerCase()
    .trim();

const titlesOf = (occupation: Occupation): string[] =>
  occupation.feminineTitle
    ? [occupation.title, occupation.feminineTitle]
    : [occupation.title];

/** Les métiers à toucher : chaque forme a son bouton, on n'a pas à deviner laquelle écrire. */
export const occupationTitles = (choices: CvChoices): string[] =>
  choices.occupations.flatMap(titlesOf);

/**
 * Le métier proposé qui correspond à un titre écrit à la main : le même, ou
 * celui que le titre contient (« Aide-comptable » prend les tâches du comptable).
 */
export const occupationOf = (
  choices: CvChoices,
  title: string,
): Occupation | undefined => {
  const written = plain(title);
  if (written.length < 3) return undefined;
  const matching = (test: (known: string) => boolean) =>
    choices.occupations.find((o) => titlesOf(o).some((t) => test(plain(t))));
  return (
    matching((known) => known === written) ??
    matching((known) => written.includes(known))
  );
};

const unique = (values: string[]): string[] => [...new Set(values)];

/** Les tâches à cocher pour un poste : celles du métier, puis celles que le candidat a ajoutées. */
export const taskChoices = (
  choices: CvChoices,
  title: string,
  chosen: readonly string[],
): string[] =>
  unique([...(occupationOf(choices, title)?.tasks ?? []), ...chosen]);

/** Les atouts à cocher : ceux des métiers exercés puis du métier recherché, puis les siens. */
export const skillChoices = (
  choices: CvChoices,
  titles: readonly string[],
  chosen: readonly string[],
): string[] =>
  unique([
    ...titles.flatMap((title) => occupationOf(choices, title)?.skills ?? []),
    ...chosen,
  ]);

/** Les réponses qui contiennent ce qui est écrit ; toutes si rien ne correspond ou si la réponse est complète. */
export const matchingChoices = (
  choices: readonly string[],
  written: string,
): string[] => {
  const search = plain(written);
  if (search.length < 2 || choices.some((c) => plain(c) === search))
    return [...choices];
  const found = choices.filter((c) => plain(c).includes(search));
  return found.length > 0 ? found : [...choices];
};

/** Les premières réponses, avec toujours celle qui est choisie. */
export const firstChoices = (
  choices: readonly string[],
  count: number,
  chosen: readonly string[],
): string[] => {
  const first = choices.slice(0, count);
  return [
    ...first,
    ...choices.slice(count).filter((choice) => chosen.includes(choice)),
  ];
};

/** Coche ou décoche une réponse. */
export const toggleChoice = (
  chosen: readonly string[],
  value: string,
): string[] =>
  chosen.includes(value)
    ? chosen.filter((choice) => choice !== value)
    : [...chosen, value];

/** Ajoute une réponse écrite à la main, une seule fois. */
export const withChoice = (
  chosen: readonly string[],
  value: string,
): string[] => unique([...chosen, value.trim()]);
