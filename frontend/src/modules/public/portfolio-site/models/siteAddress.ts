import { portfolioProjectPath, portfolioSitePath } from "./siteLinks";

/** UC-110 R2 et R3 : l'adresse `<domaine>/portfolio/<nom>`. */
export const ADDRESS_LIMITS = { min: 3, max: 40 } as const;

/**
 * La saisie convertie au fil de la frappe : accents retirés, espaces et signes en
 * tirets. Le tiret final reste, pour pouvoir écrire le mot suivant.
 */
export const typeAddress = (typed: string): string =>
  typed
    .toLowerCase()
    .replace(/œ/g, "oe")
    .replace(/æ/g, "ae")
    .normalize("NFD")
    .replace(/[\u0300-\u036f'’]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+/, "")
    .slice(0, ADDRESS_LIMITS.max);

/** L'adresse telle qu'elle part à l'API : sans tiret au bout. */
export const toAddress = (typed: string): string =>
  typeAddress(typed).replace(/-+$/, "");

/**
 * Un visiteur recopie l'adresse d'une carte ou d'une affiche, avec des majuscules
 * ou des accents : où l'envoyer. `null` : l'adresse est déjà bien écrite, ou rien
 * ne permet de la corriger sans risquer d'ouvrir le site d'un autre.
 */
export const redirectOf = (
  address: string,
  project?: string,
): string | null => {
  const written = toAddress(address);
  if (!written || written === address || address.length > ADDRESS_LIMITS.max)
    return null;
  return project
    ? portfolioProjectPath(written, project)
    : portfolioSitePath(written);
};
