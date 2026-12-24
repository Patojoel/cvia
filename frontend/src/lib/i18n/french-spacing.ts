/**
 * Un « ? » ne passe jamais seul à la ligne : l'espace qui le précède devient
 * insécable dans tous les textes français.
 */
export const withFrenchSpacing = (
  messages: Record<string, string>,
): Record<string, string> =>
  Object.fromEntries(
    Object.entries(messages).map(([id, text]) => [
      id,
      text.replace(/ (?=[?!:;»])/g, "\u00a0").replace(/« /g, "«\u00a0"),
    ]),
  );
