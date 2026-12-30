import { describe, expect, it } from "vitest";

import { portfolioSiteFrLang } from "@/lib/i18n/lang/portfolio-site/portfolio-site-fr";
import { contrast } from "@/modules/candidate/documents/models/CvStyle";

import {
  readSiteStyle,
  recommendedTemplate,
  SITE_PALETTES,
  SITE_TEMPLATES,
  siteTextPairs,
  TEMPLATE_STYLES,
} from "../../models/siteStyle";

describe("Styles des sites", () => {
  it("donne à chaque modèle sa couleur de départ, son nom et ses métiers", () => {
    expect(
      SITE_TEMPLATES.map((template) => [
        template,
        TEMPLATE_STYLES[template].palette,
      ]),
    ).toEqual([
      ["kiosque", "soleil"],
      ["mosaique", "lagune"],
      ["defile", "hibiscus"],
      ["sommaire", "craie"],
      ["studio", "nuit"],
      ["fil", "foret"],
    ]);
    for (const { nameId, jobsId } of Object.values(TEMPLATE_STYLES)) {
      expect(portfolioSiteFrLang).toHaveProperty([nameId]);
      expect(portfolioSiteFrLang).toHaveProperty([jobsId]);
    }
  });

  it("remplace un choix inconnu par celui qui va à tous", () => {
    expect(readSiteStyle("atelier", "terre")).toEqual({
      template: "mosaique",
      palette: "lagune",
    });
    expect(readSiteStyle("fil", "toString")).toEqual({
      template: "fil",
      palette: "foret",
    });
    expect(readSiteStyle("studio", "soleil")).toEqual({
      template: "studio",
      palette: "soleil",
    });
  });

  it.each(Object.keys(SITE_PALETTES) as (keyof typeof SITE_PALETTES)[])(
    "reste lisible avec la couleur %s (WCAG AA)",
    (palette) => {
      const failures = siteTextPairs(SITE_PALETTES[palette])
        .filter((pair) => contrast(pair.text, pair.background) < pair.minimum)
        .map(
          (pair) =>
            `${pair.use} ${contrast(pair.text, pair.background).toFixed(2)}`,
        );

      expect(failures).toEqual([]);
    },
  );
});

describe("Modèle conseillé d'après le métier", () => {
  it.each([
    ["Couturière et modéliste", "kiosque"],
    ["Fashion designer", "kiosque"],
    ["Menuisier", "kiosque"],
    ["Photographe de mariage", "defile"],
    ["Décoratrice d'intérieur", "defile"],
    ["Designer graphique", "studio"],
    ["Chargée de COMMUNICATION", "studio"],
    ["Web designer", "studio"],
    ["Videographer", "studio"],
    ["Développeuse web", "fil"],
    ["Ingénieur logiciel", "fil"],
    ["Data analyst", "fil"],
    ["Software architect", "fil"],
    ["Comptable", "fil"],
    ["Architecte", "sommaire"],
    ["Ingénieur génie civil", "sommaire"],
    ["Journaliste et rédacteur", "sommaire"],
    ["English teacher", "sommaire"],
    ["Chauffeur", "mosaique"],
    ["", "mosaique"],
  ])("%s : %s", (jobTitle, template) => {
    expect(recommendedTemplate(jobTitle)).toBe(template);
  });
});
