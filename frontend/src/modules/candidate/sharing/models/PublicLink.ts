/** UC-100 : la page qu'un lien montre. */
export interface PageRef {
  kind: "cv" | "portfolio";
  /** `null` : le CV global, ou le portfolio. */
  tailoredCvId: string | null;
}

export interface PublicLink extends PageRef {
  id: string;
  token: string;
  showsPhone: boolean;
}

export const findLink = (
  links: readonly PublicLink[],
  page: PageRef,
): PublicLink | null =>
  links.find(
    (link) =>
      link.kind === page.kind && link.tailoredCvId === page.tailoredCvId,
  ) ?? null;

export const publicPagePath = (token: string): string =>
  `/p/${encodeURIComponent(token)}`;

export const publicPageUrl = (origin: string, token: string): string =>
  `${origin}${publicPagePath(token)}`;

export const whatsappHref = (text: string, url: string): string =>
  `https://wa.me/?text=${encodeURIComponent(`${text} ${url}`)}`;
