/** UC-101 R4 : un lien de projet est une adresse `https` d'un vrai site. */
export interface SafeLink {
  href: string;
  /** Le nom du site, montré au visiteur avant qu'il touche. */
  site: string;
}

const MAX_LINK = 300;
const HAS_SCHEME = /^[a-z][a-z0-9+.-]*:/i;
const IPV4 = /^\d{1,3}(\.\d{1,3}){3}$/;

/** Une adresse tapée sans `https://` le reçoit ; une autre écriture reste telle quelle. */
export const normalizeLink = (value: string): string => {
  const text = value.trim();
  return !text || HAS_SCHEME.test(text) ? text : `https://${text}`;
};

/** `null` : ce lien ne doit jamais être rendu cliquable. */
export const safeLink = (value: string): SafeLink | null => {
  if (!value || value.length > MAX_LINK) return null;
  let url: URL;
  try {
    url = new URL(value);
  } catch {
    return null;
  }
  const host = url.hostname;
  if (
    url.protocol !== "https:" ||
    url.username ||
    url.password ||
    !host.includes(".") ||
    host.startsWith("[") ||
    IPV4.test(host)
  )
    return null;
  return { href: url.href, site: host.replace(/^www\./, "") };
};
