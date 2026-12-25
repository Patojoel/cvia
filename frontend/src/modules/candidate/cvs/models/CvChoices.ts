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

/** UC-093 : ce que l'assistant propose pour un métier écrit ; des listes vides si ce n'en est pas un. */
export interface JobChoices {
  tasks: string[];
  skills: string[];
  degrees: string[];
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

/** Le métier préparé qui porte exactement ce nom ; « Secrétaire médicale » n'est pas « Secrétaire ». */
export const exactOccupation = (
  choices: CvChoices,
  title: string,
): Occupation | undefined =>
  choices.occupations.find((o) =>
    titlesOf(o).some((known) => plain(known) === plain(title)),
  );

/** Sans doublon, sans tenir compte des accents ni des majuscules ; la première forme reste. */
const unique = (values: readonly string[]): string[] => {
  const seen = new Set<string>();
  return values.filter((value) => {
    const key = plain(value);
    return !seen.has(key) && !!seen.add(key);
  });
};

/**
 * UC-093 R2 : ce qu'on propose pour un métier. Préparé sous ce nom : ses
 * réponses d'abord, elles ne bougent pas quand celles de l'assistant arrivent.
 * Sinon celles de l'assistant ; à défaut (R7), celles du métier le plus proche.
 */
const proposed = (
  choices: CvChoices,
  title: string,
  suggested: JobChoices | undefined,
  list: "tasks" | "skills",
): string[] => {
  const exact = exactOccupation(choices, title)?.[list];
  const own = suggested?.[list] ?? [];
  if (exact) return [...exact, ...own];
  return own.length > 0 ? own : (occupationOf(choices, title)?.[list] ?? []);
};

/** Les tâches à cocher pour un poste : celles du métier, puis celles que le candidat a ajoutées. */
export const taskChoices = (
  choices: CvChoices,
  title: string,
  chosen: readonly string[],
  suggested?: JobChoices,
): string[] =>
  unique([...proposed(choices, title, suggested, "tasks"), ...chosen]);

/** Les atouts à cocher : ceux des métiers exercés puis du métier recherché, puis les siens. */
export const skillChoices = (
  choices: CvChoices,
  titles: readonly string[],
  chosen: readonly string[],
  suggestedFor: (title: string) => JobChoices | undefined = () => undefined,
): string[] =>
  unique([
    ...titles.flatMap((title) =>
      proposed(choices, title, suggestedFor(title), "skills"),
    ),
    ...chosen,
  ]);

/** Les diplômes généraux du pays, sans ceux déjà proposés pour le métier ; le sien reste visible. */
export const otherDegrees = (
  choices: CvChoices,
  jobDegrees: readonly string[],
  chosen: string | undefined,
): string[] =>
  unique([
    ...jobDegrees,
    ...(chosen ? [chosen] : []),
    ...choices.degrees,
  ]).slice(jobDegrees.length);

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
