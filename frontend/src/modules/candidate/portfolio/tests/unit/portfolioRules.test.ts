import { describe, expect, it } from "vitest";

import {
  toAddress,
  typeAddress,
} from "@/modules/public/portfolio-site/models/siteAddress";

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
  publishBlocker,
  toggleSection,
  withTemplate,
  type SiteLook,
} from "../../models/Portfolio";
import { addressStatus } from "../../models/siteAddress";
import { withSiteLink } from "../../models/siteCvLink";
import { previewSite } from "../../models/sitePreview";
import { withExamples } from "../../models/examplePhotos";
import { pageAction } from "../../models/pageAction";
import {
  portfolioEntry,
  previousStep,
  readStep,
} from "../../models/portfolioJourney";
import { styleChoice } from "../../models/templateChoice";
import { PortfolioFactory } from "../../infra/repo/factory/PortfolioFactory";
import { aPortfolio } from "./FakePortfolioGateways";
import { emptyCvDocument } from "../../../cvs/models/CvDocument";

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
        year: " 2024 à 2026 ",
        place: " Kribi ",
        links: ["", " exemple.com "],
      }),
    ).toEqual({
      title: "Site",
      role: "Chef",
      description: "Texte",
      year: "2024 à 2026",
      place: "Kribi",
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

const look: SiteLook = {
  template: "kiosque",
  palette: "nuit",
  hiddenSections: ["path"],
};

describe("allure du portfolio (UC-118 R2)", () => {
  it("changer de modèle remet sa couleur de départ", () => {
    expect(withTemplate(look, "fil")).toEqual({
      template: "fil",
      palette: "foret",
      hiddenSections: ["path"],
    });
  });

  it("toucher le modèle déjà pris garde la couleur choisie", () => {
    expect(withTemplate(look, "kiosque")).toBe(look);
  });

  it("une rubrique se cache puis se remontre", () => {
    const hidden = toggleSection(look, "about");
    expect(hidden.hiddenSections).toEqual(["about", "path"]);
    expect(toggleSection(hidden, "about").hiddenSections).toEqual(["path"]);
  });

  it("sans choix enregistré, le modèle conseillé est pris avec sa couleur", () => {
    const never = { ...look, isSaved: false };
    const saved = { ...look, isSaved: true };
    expect(styleChoice(null, never, "Développeur mobile")).toEqual({
      template: "fil",
      palette: "foret",
    });
    expect(styleChoice(null, saved, "Développeur mobile")).toEqual({
      template: "kiosque",
      palette: "nuit",
    });
    const picked = { template: "studio", palette: "craie" } as const;
    expect(styleChoice(picked, saved, "")).toBe(picked);
    expect(styleChoice(null, undefined, "").template).toBe("mosaique");
  });
});

describe("quel écran s'ouvre (UC-116 R1)", () => {
  const project = {
    id: "p1",
    title: "A",
    role: "",
    year: "",
    place: "",
    description: "",
    links: [],
    images: [],
  };
  const site = {
    address: "awa",
    isOnline: false,
    showsPhone: false,
    isListed: false,
  };

  it("le parcours sans réalisation ni mise en ligne, sinon la page", () => {
    expect(portfolioEntry({ projects: [], site: null })).toBe("guided");
    expect(portfolioEntry({ projects: [project], site: null })).toBe("page");
    // Déjà mis en ligne puis retiré et vidé : la page.
    expect(portfolioEntry({ projects: [], site })).toBe("page");
  });

  it("trois étapes, et « Retour » revient d'une (R2)", () => {
    expect(readStep("site")).toBe("site");
    expect(readStep("autre")).toBeNull();
    expect(previousStep("style")).toBeNull();
    expect(previousStep("site")).toBe("projects");
  });

  it("l'action principale de la page suit ce qu'il reste à faire", () => {
    const base = { hasCv: true, projectCount: 1, isOnline: false };
    expect(pageAction({ ...base, hasCv: false })).toBe("cv");
    expect(pageAction({ ...base, projectCount: 0 })).toBe("project");
    expect(pageAction(base)).toBe("publish");
    expect(pageAction({ ...base, isOnline: true })).toBe("share");
  });
});

describe("photos d'exemple (UC-116 R3)", () => {
  const images = [1, 2, 3, 4, 5].map((n) => ({
    id: `example-${n}`,
    url: `e${n}.webp`,
    width: 800,
    height: 534,
  }));

  it("remplissent un portfolio sans réalisation", () => {
    const filled = withExamples([], images, ["A", "B", "C"]);
    expect(filled.isExample).toBe(true);
    expect(filled.projects.flatMap((p) => p.images)).toHaveLength(5);
  });

  it("disparaissent dès la première réalisation", () => {
    const own = withExamples([], images, []).projects.slice(0, 1);
    expect(withExamples(own, images, [])).toEqual({
      projects: own,
      isExample: false,
    });
  });

  it("ne sont jamais dans ce qui est enregistré", () => {
    const command = PortfolioFactory.toSaveCommand(aPortfolio(), "style");
    expect(JSON.stringify(PortfolioFactory.toSaveApi(command))).not.toContain(
      "example",
    );
  });
});

describe("adresse du site (UC-110 R2)", () => {
  it.each([
    ["Éto'o Paul", "etoo-paul"],
    ["  Mireille   Etoa ", "mireille-etoa"],
    ["Sœur_Anne.M", "soeur-anne-m"],
    ["--a--b--", "a-b"],
    ["x".repeat(60), "x".repeat(40)],
  ])("%s donne %s", (typed, address) => {
    expect(toAddress(typed)).toBe(address);
  });

  it("garde le tiret en cours de frappe", () => {
    expect(typeAddress("mireille ")).toBe("mireille-");
    expect(typeAddress("-a")).toBe("a");
  });

  const check = { address: "awa", isFree: false, suggestion: "awa-2" };

  it("dit où en est l'adresse", () => {
    const base = { address: "awa", savedAddress: null, isError: false };
    expect(addressStatus({ ...base, address: "ab", check: undefined })).toEqual(
      { kind: "tooShort" },
    );
    expect(addressStatus({ ...base, savedAddress: "awa", check })).toEqual({
      kind: "current",
    });
    expect(addressStatus({ ...base, check: undefined })).toEqual({
      kind: "checking",
    });
    expect(addressStatus({ ...base, check })).toEqual({
      kind: "taken",
      suggestion: "awa-2",
    });
    // Une adresse réservée au service n'a rien à proposer.
    expect(
      addressStatus({ ...base, check: { ...check, suggestion: "" } }),
    ).toEqual({ kind: "taken", suggestion: null });
    expect(
      addressStatus({ ...base, check: { ...check, isFree: true } }),
    ).toEqual({ kind: "free" });
    expect(addressStatus({ ...base, address: "awa-n", check })).toEqual({
      kind: "checking",
    });
    expect(addressStatus({ ...base, check: undefined, isError: true })).toEqual(
      { kind: "unknown" },
    );
  });
});

describe("mise en ligne", () => {
  it("demande un CV global, puis un projet", () => {
    expect(publishBlocker(false, 0)).toBe("cv");
    expect(publishBlocker(true, 0)).toBe("project");
    expect(publishBlocker(true, 1)).toBeNull();
  });

  const url = "https://cvia.exemple.cm/portfolio/awa";

  it("propose d'ajouter l'adresse au CV", () => {
    expect(withSiteLink([], url)).toEqual([{ url, onCv: true }]);
  });

  it("rien si le lien y est déjà, s'il y en a 8 ou si l'adresse n'est pas https", () => {
    expect(
      withSiteLink(
        [{ url: "https://www.cvia.exemple.cm/portfolio/awa/", onCv: false }],
        url,
      ),
    ).toBeNull();
    const eight = Array.from({ length: 8 }, (_, i) => ({
      url: `https://exemple.cm/${i}`,
      onCv: true,
    }));
    expect(withSiteLink(eight, url)).toBeNull();
    expect(withSiteLink([], "http://localhost:5173/portfolio/awa")).toBeNull();
  });
});

describe("aperçu du site (mêmes règles que l'API)", () => {
  const cv = {
    ...emptyCvDocument(),
    identity: {
      ...emptyCvDocument().identity,
      fullName: "Mireille Etoa",
      headline: "Couturière",
      city: "Douala",
      phone: "+237690000000",
      email: "m@exemple.cm",
      birthDate: "1990-01-01",
      nationality: "camerounaise",
    },
    summary: "Résumé du CV",
    skills: ["Broderie"],
    experiences: [
      {
        title: "Couturière",
        company: "Atelier",
        city: "Douala",
        start: "2019",
        end: "",
        missions: ["secret"],
      },
    ],
    educations: [
      { degree: "CAP", school: "LT", city: "Yaoundé", year: "2015" },
    ],
    links: [
      { url: "https://www.github.com/m", onCv: false },
      { url: "https://cvia.exemple.cm/portfolio/mireille", onCv: true },
    ],
  };
  const preview = (values: Partial<Parameters<typeof previewSite>[0]> = {}) =>
    previewSite({
      look: { ...look, hiddenSections: [] },
      headline: " ",
      intro: "",
      projects: [],
      cv,
      language: "fr",
      photoUrl: null,
      showsPhone: false,
      origin: { host: "cvia.exemple.cm", address: "mireille" },
      ...values,
    });

  it("phrase vide = métier, présentation vide = résumé, téléphone caché", () => {
    const site = preview();
    expect(site.headline).toBe("Couturière");
    expect(site.intro).toBe("Résumé du CV");
    expect(site.identity.phone).toBe("");
    expect(preview({ showsPhone: true }).identity.phone).toBe("+237690000000");
  });

  it("ne montre ni la naissance, ni la nationalité, ni les missions", () => {
    const text = JSON.stringify(preview());
    expect(text).not.toContain("1990-01-01");
    expect(text).not.toContain("camerounaise");
    expect(text).not.toContain("secret");
  });

  it("montre tous les liens sauf celui de ce site, avec le nom connu", () => {
    expect(preview().links).toEqual([
      { url: "https://www.github.com/m", site: "GitHub" },
    ]);
  });

  it("une rubrique cachée arrive vide", () => {
    const site = preview({
      look: { ...look, hiddenSections: ["about", "path", "skills", "links"] },
    });
    expect(site.intro).toBe("");
    expect(site.experiences).toEqual([]);
    expect(site.educations).toEqual([]);
    expect(site.skills).toEqual([]);
    expect(site.links).toEqual([]);
    expect(site.headline).toBe("Couturière");
  });
});
