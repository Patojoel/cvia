import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";

import { portfolioSiteEnLang } from "@/lib/i18n/lang/portfolio-site/portfolio-site-en";
import { portfolioSiteFrLang } from "@/lib/i18n/lang/portfolio-site/portfolio-site-fr";

import type { PortfolioSite as Site } from "../../models/PortfolioSite";
import { SITE_TEMPLATES } from "../../models/siteStyle";
import { SiteProject } from "../../infra/ui/project/SiteProject";
import type { SiteNavigation } from "../../infra/ui/site/navigation";
import { PortfolioSite } from "../../infra/ui/site/PortfolioSite";
import { sampleProject, sampleSite } from "./sampleSites";

const navigation: SiteNavigation = {
  homeHref: "/portfolio/mireille-etoa",
  projectHref: (slug) => `/portfolio/mireille-etoa/${slug}`,
};

const render = (site: Site) =>
  renderToStaticMarkup(createElement(PortfolioSite, { site, navigation }));

const renderProject = (site: Site, slug: string) =>
  renderToStaticMarkup(createElement(SiteProject, { site, slug, navigation }));

const bare = sampleSite({
  photoUrl: null,
  intro: "",
  headline: "",
  skills: [],
  experiences: [],
  educations: [],
  links: [],
  projects: [
    sampleProject({
      images: [],
      description: "",
      role: "",
      year: "",
      place: "",
    }),
  ],
});

describe.each(SITE_TEMPLATES)("Modèle %s", (template) => {
  it("montre ses rubriques et de vrais liens vers les projets", () => {
    const html = render(sampleSite({ template }));

    for (const section of ["work", "about", "path", "links", "contact"])
      expect(html).toContain(`data-section="${section}"`);
    expect(html).toContain(
      'href="/portfolio/mireille-etoa/robe-de-mariee-dentelle-et-wax"',
    );
    expect(html).toContain('href="https://wa.me/237690000000"');
    expect(html).toContain('href="mailto:mireille@exemple.cm"');
    expect(html).toContain('lang="fr"');
  });

  it("ne met aucune photo de réalisation dans l'accueil (UC-118 R3)", () => {
    const html = render(sampleSite({ template }));

    const work = html.indexOf('data-section="work"');
    expect(html.slice(0, work)).not.toContain("/images/dress.webp");
    expect(html.slice(0, work)).toContain("Mireille Etoa");
  });

  it("réserve la place de chaque photo et montre entière celle qui serait trop coupée (R4)", () => {
    const html = render(sampleSite({ template }));

    expect(html).toMatch(/width="1600" height="1067"/);
    // Défilé donne à chaque photo un cadre à sa forme : rien à couper.
    expect(html.includes("ps-pic--whole")).toBe(template !== "defile");
  });

  it("garde tout visible sans animation (R5)", () => {
    expect(render(sampleSite({ template }))).not.toContain("data-live");
  });

  it("reste propre sans photo, sans image et rubriques cachées", () => {
    const html = render({ ...bare, template });

    expect(html).not.toContain("<img");
    for (const section of ["about", "path", "links"]) {
      expect(html).not.toContain(`data-section="${section}"`);
      expect(html).not.toContain(`href="#${section}"`);
    }
    expect(html).not.toContain("<p></p>");
  });
});

describe("Textes du site", () => {
  it("suivent la langue du CV", () => {
    const html = render(sampleSite({ language: "en" }));

    expect(html).toContain('lang="en"');
    expect(html).toContain("Message me on WhatsApp");
    expect(html).toContain("Since 2019");
  });

  it("existent en anglais comme en français", () => {
    expect(Object.keys(portfolioSiteEnLang).sort()).toEqual(
      Object.keys(portfolioSiteFrLang).sort(),
    );
  });

  it("appellent par téléphone un numéro sans indicatif", () => {
    const site = sampleSite();
    const html = render({
      ...site,
      identity: { ...site.identity, phone: "690 00 00 00" },
    });

    expect(html).toContain('href="tel:690000000"');
    expect(html).not.toContain("wa.me");
  });
});

describe("Page d'un projet", () => {
  const slug = "robe-de-mariee-dentelle-et-wax";

  it("montre la fiche, les images et le projet suivant", () => {
    const html = renderProject(sampleSite(), slug);

    expect(html).toContain("Mariage à Kribi");
    expect(html.match(/<img/g)).toHaveLength(2);
    expect(html).toContain("Réalisation suivante");
    expect(html).toContain("uniformes-dune-ecole-primaire");
  });

  it("n'a ni ligne vide ni projet suivant quand il est seul", () => {
    const html = renderProject(bare, slug);

    expect(html).not.toContain("<img");
    expect(html).not.toContain("Réalisation suivante");
  });

  it("ne rend jamais cliquable un lien dangereux", () => {
    const site = sampleSite({
      projects: [
        sampleProject({ links: ["javascript:alert(1)", "https://exemple.cm"] }),
      ],
    });
    const html = renderProject(site, slug);

    expect(html).not.toContain("javascript:");
    expect(html).toContain('href="https://exemple.cm/"');
  });
});
