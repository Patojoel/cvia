import { describe, expect, it } from "vitest";

import {
  findProject,
  linkLabel,
  nextProject,
  presentSections,
  projectSlug,
  sitePeriod,
  welcomeSentence,
  whatsappLink,
} from "../../models/PortfolioSite";
import { sampleProject, sampleSite } from "./sampleSites";

const projects = [
  sampleProject({ id: "a", title: "Éto'o : la Robe n° 1 !" }),
  sampleProject({ id: "b", title: "Marché" }),
  sampleProject({ id: "c", title: "marche" }),
  sampleProject({ id: "0198-abcdef123456", title: "  " }),
  sampleProject({ id: "e", title: "Marché 2" }),
];

describe("Adresse d'un projet", () => {
  it("vient de son titre, sans accent ni ponctuation", () => {
    expect(projectSlug(projects, "a")).toBe("etoo-la-robe-n-1");
  });

  it("est unique dans le site, même pour deux titres proches", () => {
    const slugs = projects.map((project) => projectSlug(projects, project.id));

    expect(slugs.slice(1, 3)).toEqual(["marche", "marche-2"]);
    expect(new Set(slugs).size).toBe(projects.length);
  });

  it("reste la même sans titre, quel que soit le rang du projet", () => {
    const untitled = projectSlug(projects, "0198-abcdef123456");

    expect(untitled).toBe("projet-ef123456");
    expect(projectSlug([projects[3]!], "0198-abcdef123456")).toBe(untitled);
  });

  it("retrouve le projet par son adresse, ou rien", () => {
    expect(findProject(projects, "marche-2")?.id).toBe("c");
    expect(findProject(projects, "inconnu")).toBeNull();
  });

  it("donne le projet suivant, en revenant au premier", () => {
    expect(nextProject(projects, "a")?.id).toBe("b");
    expect(nextProject(projects, "e")?.id).toBe("a");
    expect(nextProject([projects[0]!], "a")).toBeNull();
  });
});

describe("Contact et liens", () => {
  it("fait le lien WhatsApp d'un numéro international", () => {
    expect(whatsappLink("+237 6 90-00 (00) 00")).toBe(
      "https://wa.me/237690000000",
    );
    expect(whatsappLink("00237690000000")).toBe("https://wa.me/237690000000");
  });

  it("ne devine pas l'indicatif d'un numéro local", () => {
    expect(whatsappLink("690 00 00 00")).toBeNull();
    expect(whatsappLink("")).toBeNull();
  });

  it("raccourcit un lien et refuse une adresse dangereuse", () => {
    expect(linkLabel("https://www.exemple.cm/a/b?c=1")).toBe("exemple.cm");
    expect(linkLabel("javascript:alert(1)")).toBeNull();
    expect(
      linkLabel("https://un-nom-de-site-vraiment-tres-tres-long.exemple.cm"),
    ).toHaveLength(32);
  });
});

describe("Rubriques", () => {
  it("montre ce qui a un contenu", () => {
    expect(presentSections(sampleSite())).toEqual({
      work: true,
      about: true,
      path: true,
      skills: true,
      links: true,
    });
  });

  it("tait une rubrique cachée, qui arrive vide", () => {
    const hidden = sampleSite({
      intro: " ",
      skills: [],
      experiences: [],
      educations: [],
      links: [],
      projects: [],
    });

    expect(Object.values(presentSections(hidden))).not.toContain(true);
  });

  it("accueille avec la phrase choisie, sinon avec le métier du CV", () => {
    expect(welcomeSentence(sampleSite({ headline: "Bienvenue" }))).toBe(
      "Bienvenue",
    );
    expect(welcomeSentence(sampleSite({ headline: "  " }))).toBe(
      "Couturière et modéliste",
    );
  });
});

describe("Dates du parcours", () => {
  const words = {
    since: (from: string) => `Depuis ${from}`,
    range: (from: string, to: string) => `${from} à ${to}`,
  };

  it("écrit les mois comme le CV", () => {
    expect(sitePeriod("2019", "", words)).toBe("Depuis 2019");
    expect(sitePeriod("2021-03", "2022-01", words)).toBe("03/2021 à 01/2022");
  });

  it("ne garde que ce qui est connu", () => {
    expect(sitePeriod("", "2020", words)).toBe("2020");
    expect(sitePeriod("", "", words)).toBe("");
  });
});
