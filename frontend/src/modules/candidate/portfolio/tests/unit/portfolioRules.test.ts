import { describe, expect, it } from "vitest";

import {
  encodeWithin,
  fitWithin,
  IMAGE_ATTEMPTS,
} from "../../models/imageResize";
import { safeLink, normalizeLink } from "../../models/links";
import {
  canRequestDescription,
  descriptionPollingInterval,
} from "../../models/ProjectDescription";
import {
  cleanDraft,
  draftProblems,
  emptyDraft,
  isSameDraft,
  PORTFOLIO_TEMPLATES,
} from "../../models/Portfolio";
import { templateLayout } from "../../models/portfolioLayout";

describe("liens des projets (UC-101 R4)", () => {
  it("rend un lien https avec le nom du site", () => {
    expect(safeLink("https://www.github.com/awa/app")).toEqual({
      href: "https://www.github.com/awa/app",
      site: "github.com",
    });
  });

  it.each([
    "http://exemple.com",
    "javascript:alert(1)",
    "data:text/html,x",
    "https://127.0.0.1/x",
    "https://localhost",
    "https://moi:secret@exemple.com",
    "pas un lien",
    "",
  ])("refuse %s", (link) => {
    expect(safeLink(link)).toBeNull();
  });

  it("ajoute https à une adresse tapée sans", () => {
    expect(normalizeLink(" www.exemple.com/a ")).toBe(
      "https://www.exemple.com/a",
    );
    expect(normalizeLink("javascript:alert(1)")).toBe("javascript:alert(1)");
  });
});

describe("réduction d'une image avant l'envoi", () => {
  it("ramène le grand côté à 1 600 px en gardant les proportions", () => {
    expect(fitWithin(4000, 3000, 1600)).toEqual({ width: 1600, height: 1200 });
    expect(fitWithin(3000, 4000, 1600)).toEqual({ width: 1200, height: 1600 });
  });

  it("n'agrandit jamais une petite image", () => {
    expect(fitWithin(640, 480, 1600)).toEqual({ width: 640, height: 480 });
  });

  const blob = (type: string, size: number) =>
    new Blob([new Uint8Array(size)], { type });

  it("garde le WebP s'il passe sous la limite", async () => {
    const result = await encodeWithin(
      async ({ type }) => blob(type, 10),
      IMAGE_ATTEMPTS,
      100,
    );
    expect(result?.type).toBe("image/webp");
  });

  it("se replie sur JPEG quand le téléphone ne sait pas écrire le WebP", async () => {
    const result = await encodeWithin(
      async ({ type }) => blob(type === "image/webp" ? "image/png" : type, 10),
      IMAGE_ATTEMPTS,
      100,
    );
    expect(result?.type).toBe("image/jpeg");
  });

  it("réduit encore tant que le fichier dépasse, sinon renonce", async () => {
    const sizes: number[] = [];
    const result = await encodeWithin(
      async ({ type, maxSide }) => {
        sizes.push(maxSide);
        return blob(type, maxSide > 1000 ? 500 : 50);
      },
      IMAGE_ATTEMPTS,
      100,
    );
    expect(result?.size).toBe(50);
    expect(Math.max(...sizes)).toBe(1600);
    expect(
      await encodeWithin(
        async ({ type }) => blob(type, 500),
        IMAGE_ATTEMPTS,
        100,
      ),
    ).toBeNull();
  });
});

describe("brouillon d'un projet", () => {
  it("nettoie les espaces et les liens vides", () => {
    expect(
      cleanDraft({
        title: "  Site ",
        role: " Chef ",
        description: " Texte ",
        links: ["", " exemple.com "],
      }),
    ).toEqual({
      title: "Site",
      role: "Chef",
      description: "Texte",
      links: ["https://exemple.com/"],
    });
  });

  it("dit ce qui empêche d'enregistrer", () => {
    expect(draftProblems(emptyDraft())).toEqual({
      title: true,
      links: [],
    });
    expect(
      draftProblems({
        ...emptyDraft(),
        title: "A",
        links: ["", "http://a.fr"],
      }),
    ).toEqual({ title: false, links: [1] });
  });

  it("deux brouillons qui disent la même chose sont égaux", () => {
    expect(
      isSameDraft(emptyDraft(), { ...emptyDraft(), title: " ", links: [""] }),
    ).toBe(true);
    expect(isSameDraft(emptyDraft(), { ...emptyDraft(), title: "A" })).toBe(
      false,
    );
  });
});

describe("description par l'assistant (UC-102)", () => {
  it("demande un titre et au moins 30 caractères", () => {
    expect(canRequestDescription("Site", "x".repeat(30))).toBe(true);
    expect(canRequestDescription("Site", "x".repeat(29))).toBe(false);
    expect(canRequestDescription(" ", "x".repeat(30))).toBe(false);
  });

  it("relit tant que le texte s'écrit", () => {
    expect(descriptionPollingInterval(undefined)).toBe(2000);
    expect(descriptionPollingInterval("writing")).toBe(2000);
    expect(descriptionPollingInterval("ready")).toBe(0);
    expect(descriptionPollingInterval("failed")).toBe(0);
  });
});

describe("les six modèles", () => {
  it("ont chacun leur ordre ou leur allure", () => {
    const layouts = PORTFOLIO_TEMPLATES.map((t) =>
      JSON.stringify(templateLayout(t)),
    );
    expect(new Set(layouts).size).toBe(6);
  });

  it("photo et vidéo montre les images d'abord, développeur le rôle et les liens", () => {
    expect(templateLayout("photo_video").order[0]).toBe("images");
    expect(templateLayout("developer").order.slice(0, 2)).toEqual([
      "heading",
      "links",
    ]);
  });
});
