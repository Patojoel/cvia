/** Trois lignes au plus : au-delà, le nom deviendrait trop petit ou trop haut. */
const MAX_LINES = 3;

/** La largeur d'une lettre grasse, en part de la taille du texte. */
const letterWidth = (letter: string): number => {
  if (/[mwMWŒÆ@]/.test(letter)) return 0.98;
  if (/[iljftrI'’.\- ]/.test(letter)) return 0.42;
  return /\p{Lu}/u.test(letter) ? 0.78 : 0.64;
};

const lineWidth = (line: string) =>
  [...line].reduce((width, letter) => width + letterWidth(letter), 0);

/**
 * Un nom en très grand : un mot par ligne, regroupés au-delà de trois, et la
 * largeur de la plus longue ligne (en `em`), pour que le nom tienne à l'écran.
 */
export const displayName = (
  fullName: string,
): { lines: string[]; width: number } => {
  const words = fullName.trim().split(/\s+/).filter(Boolean);
  const perLine = Math.ceil(words.length / MAX_LINES);
  const lines = Array.from({ length: Math.ceil(words.length / perLine) || 0 })
    .map((_, line) => words.slice(line * perLine, (line + 1) * perLine))
    .map((group) => group.join(" "));
  return { lines, width: Math.max(1, ...lines.map(lineWidth)) };
};

/** La largeur du mot le plus long (en `em`) : un nom ne se coupe jamais dans un mot. */
export const longestWordWidth = (name: string): number =>
  Math.max(1, ...name.trim().split(/\s+/).map(lineWidth));

/** Les initiales, à la place d'une photo absente : deux lettres au plus. */
export const initials = (fullName: string): string => {
  const words = fullName.trim().split(/\s+/).filter(Boolean);
  const chosen = words.length > 1 ? [words[0]!, words.at(-1)!] : words;
  return chosen.map((word) => word.charAt(0).toUpperCase()).join("");
};
