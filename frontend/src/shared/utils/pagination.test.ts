import { describe, expect, it } from "vitest";

import {
  pageLinks,
  paginate,
  readPaging,
  SHORT_PAGE_SIZES,
  writePaging,
} from "./pagination";

const items = Array.from({ length: 23 }, (_, index) => index + 1);

describe("paginate", () => {
  it("coupe la liste et dit ce qui est montré", () => {
    expect(paginate(items, 2, 10)).toEqual({
      items: [11, 12, 13, 14, 15, 16, 17, 18, 19, 20],
      page: 2,
      pageCount: 3,
      from: 11,
      to: 20,
      total: 23,
    });
  });

  it("montre la fin de la liste sur la dernière page", () =>
    expect(paginate(items, 3, 10)).toMatchObject({
      items: [21, 22, 23],
      from: 21,
      to: 23,
    }));

  it("revient à la dernière page quand la demandée n'existe plus", () =>
    expect(paginate(items, 9, 10).page).toBe(3));

  it.each([0, -2, Number.NaN, 1.5])(
    "lit la page « %s » comme la première",
    (page) => expect(paginate(items, page, 10).page).toBe(1),
  );

  it("garde une page, vide, sans rien à montrer", () =>
    expect(paginate([], 1, 10)).toEqual({
      items: [],
      page: 1,
      pageCount: 1,
      from: 0,
      to: 0,
      total: 0,
    }));
});

describe("pageLinks", () => {
  it("montre toutes les pages quand il y en a peu", () =>
    expect(pageLinks(2, 5)).toEqual([1, 2, 3, 4, 5]));

  it("garde la première, la dernière et les voisines", () =>
    expect(pageLinks(6, 12)).toEqual([1, "gap", 5, 6, 7, "gap", 12]));

  it("ne remplace jamais une seule page par des points", () => {
    expect(pageLinks(4, 12)).toEqual([1, 2, 3, 4, 5, "gap", 12]);
    expect(pageLinks(9, 12)).toEqual([1, "gap", 8, 9, 10, 11, 12]);
  });

  it("garde la même largeur au début et à la fin", () => {
    expect(pageLinks(1, 12)).toEqual([1, 2, 3, 4, 5, "gap", 12]);
    expect(pageLinks(12, 12)).toEqual([1, "gap", 8, 9, 10, 11, 12]);
  });
});

describe("La page gardée dans l'adresse", () => {
  const params = new URLSearchParams("step=new&page=3&size=20");

  it("se lit, et une valeur inventée donne la première page", () => {
    expect(readPaging(params)).toEqual({ page: 3, size: 20 });
    expect(readPaging(new URLSearchParams("page=x&size=7"))).toEqual({
      page: 1,
      size: 10,
    });
  });

  it("s'écrit sans toucher au reste, et se tait quand rien n'est choisi", () => {
    expect(writePaging(params, { page: 1, size: 50 }).toString()).toBe(
      "step=new&size=50",
    );
    expect(writePaging(params, { page: 2, size: 10 }).toString()).toBe(
      "step=new&page=2",
    );
  });

  it("deux listes du même écran gardent chacune leur page", () => {
    const both = writePaging(params, { page: 4, size: 50 }, "payments");

    expect(readPaging(both, "payments")).toEqual({ page: 4, size: 50 });
    expect(readPaging(both)).toEqual({ page: 3, size: 20 });
  });

  it("une petite liste a ses propres nombres de lignes", () =>
    expect(
      ["", "size=10", "size=50"].map(
        (query) =>
          readPaging(new URLSearchParams(query), "", SHORT_PAGE_SIZES).size,
      ),
    ).toEqual([5, 10, 5]));
});
