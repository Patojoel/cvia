import { describe, expect, it } from "vitest";

import { breadcrumbTrail, crumbs, isFoldedOnMobile } from "./breadcrumbs";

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

  it("n'affiche rien sans fil, ni pour un seul maillon", () => {
    expect(breadcrumbTrail([{ handle: undefined }, { handle: {} }])).toEqual(
      [],
    );
    expect(breadcrumbTrail([{ handle: crumbs(page) }])).toEqual([]);
  });

  it("replie sur mobile les maillons entre le premier et le parent direct", () => {
    const folded = [0, 1, 2, 3, 4].map((i) => isFoldedOnMobile(i, 5));

    expect(folded).toEqual([false, true, true, false, false]);
    expect([0, 1].map((i) => isFoldedOnMobile(i, 2))).toEqual([false, false]);
  });
});
