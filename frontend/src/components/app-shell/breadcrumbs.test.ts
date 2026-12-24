import { describe, expect, it } from "vitest";

import { breadcrumbTrail, crumbs } from "./breadcrumbs";

const parent = { titleId: "nav.globalCv", href: "/app/cv" } as const;
const page = { titleId: "crumb.edit" } as const;

describe("Fil d'Ariane de l'AppShell", () => {
  it("lit le fil de la route la plus profonde qui en déclare un", () => {
    const trail = breadcrumbTrail([
      { handle: undefined },
      { handle: crumbs(parent, { titleId: "crumb.layout" }) },
      { handle: crumbs(parent, page) },
    ]);

    expect(trail).toEqual([parent, page]);
  });

  it("un maillon reprend le paramètre de la route", () => {
    const offer = { titleId: "crumb.offer", href: "/app/offers/:offerId" };
    const trail = breadcrumbTrail([
      {
        handle: { crumbs: [offer, page] },
        params: { offerId: "offre-1" },
      },
    ]);

    expect(trail[0]?.href).toBe("/app/offers/offre-1");
  });

  it("n'affiche rien sans fil, ni pour un seul maillon", () => {
    expect(breadcrumbTrail([{ handle: undefined }, { handle: {} }])).toEqual(
      [],
    );
    expect(breadcrumbTrail([{ handle: crumbs(page) }])).toEqual([]);
  });
});
