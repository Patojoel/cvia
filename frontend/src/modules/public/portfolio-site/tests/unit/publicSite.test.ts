import { describe, expect, it } from "vitest";

import { FakeAuthReadGateway } from "@/modules/auth/tests/unit/FakeAuthGateways";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { portfolioSiteApi } from "../../infra/api/portfolioSiteApi";
import {
  PortfolioSiteFactory,
  type PublicPortfolioApiDto,
} from "../../infra/repo/factory/PortfolioSiteFactory";
import { redirectOf } from "../../models/siteAddress";
import { isOwnSiteLink, linkSiteName, siteTitle } from "../../models/siteLinks";
import { addNoIndexMeta } from "../../models/siteMeta";
import { FakePortfolioSiteReadGateway } from "./FakePortfolioSiteReadGateway";

const dto = (
  values: Partial<PublicPortfolioApiDto> = {},
): PublicPortfolioApiDto => ({
  language: "en",
  hasPhoto: true,
  isListed: false,
  template: "sommaire",
  palette: "nuit",
  identity: {
    fullName: "Awa Ngono",
    headline: "Journaliste",
    city: "Douala",
    phone: "",
    email: "awa@exemple.cm",
  },
  headline: "Des reportages",
  intro: "",
  skills: ["Enquête"],
  experiences: [],
  educations: [],
  links: [
    { url: "https://www.linkedin.com/in/awa", site: "linkedin" },
    { url: "https://cvia.exemple.cm/portfolio/awa-ngono/", site: "website" },
    { url: "https://awa.exemple.org", site: "website" },
  ],
  projects: [
    {
      id: "p1",
      title: "Marché",
      role: "",
      year: "2025",
      place: "Douala",
      description: "",
      links: ["https://cvia.exemple.cm/portfolio/awa-ngono/marche"],
      images: [{ id: "i1", width: 1600, height: 1067 }],
    },
  ],
  ...values,
});

const origin = { address: "awa-ngono", host: "cvia.exemple.cm" };

describe("liens d'un site", () => {
  it.each([
    ["linkedin", "LinkedIn"],
    ["github", "GitHub"],
    ["x", "X"],
    ["website", ""],
    ["autre.cm", ""],
  ])("le site %s se nomme « %s »", (code, name) => {
    expect(linkSiteName(code)).toBe(name);
  });

  it.each([
    ["https://cvia.exemple.cm/portfolio/awa-ngono", true],
    ["https://www.cvia.exemple.cm/portfolio/Awa-Ngono/", true],
    ["https://cvia.exemple.cm/portfolio/awa-ngono/marche", true],
    ["https://cvia.exemple.cm/portfolio/awa-ngono-2", false],
    ["https://autre.cm/portfolio/awa-ngono", false],
    ["pas un lien", false],
  ])("%s mène à ce site : %s", (url, isOwn) => {
    expect(isOwnSiteLink(url, origin)).toBe(isOwn);
  });

  it("titre la page du nom et du métier", () => {
    expect(siteTitle("Awa Ngono", "Journaliste")).toBe(
      "Awa Ngono, Journaliste",
    );
    expect(siteTitle("Awa Ngono", " ")).toBe("Awa Ngono");
    expect(siteTitle("École de six classes", "Awa Ngono")).toBe(
      "École de six classes, Awa Ngono",
    );
  });
});

describe("adresse tapée à la main (UC-110)", () => {
  it.each([
    ["Mireille-Etoa", undefined, "/portfolio/mireille-etoa"],
    ["mireille étoa", undefined, "/portfolio/mireille-etoa"],
    ["MIREILLE-ETOA", "ma-boutique", "/portfolio/mireille-etoa/ma-boutique"],
  ])("%s mène à la bonne adresse", (address, project, path) => {
    expect(redirectOf(address, project)).toBe(path);
  });

  it("ne touche ni une bonne adresse, ni une adresse impossible", () => {
    expect(redirectOf("mireille-etoa")).toBeNull();
    expect(redirectOf("!!!")).toBeNull();
    // Coupée à 40 caractères, elle mènerait chez quelqu'un d'autre.
    expect(redirectOf("A".repeat(41))).toBeNull();
  });
});

describe("site public : conversion", () => {
  const site = PortfolioSiteFactory.fromApi(dto(), origin);

  it("compose les adresses de la photo et des images", () => {
    expect(site.photoUrl).toMatch(/\/public\/portfolios\/awa-ngono\/photo$/);
    expect(site.projects[0]!.images[0]!.url).toMatch(
      /\/public\/portfolios\/awa-ngono\/images\/i1$/,
    );
  });

  it("nomme les sites connus et retire les liens vers ce même site", () => {
    expect(site.links).toEqual([
      { url: "https://www.linkedin.com/in/awa", site: "LinkedIn" },
      { url: "https://awa.exemple.org", site: "" },
    ]);
    expect(site.projects[0]!.links).toEqual([]);
  });

  it("sans photo, aucune adresse ; une langue inconnue devient le français", () => {
    const bare = PortfolioSiteFactory.fromApi(
      dto({ hasPhoto: false, language: "de" }),
      origin,
    );
    expect(bare.photoUrl).toBeNull();
    expect(bare.language).toBe("fr");
  });
});

describe("site public : lecture sans session", () => {
  it("lit le site par son adresse sans lire le compte", async () => {
    const read = new FakePortfolioSiteReadGateway();
    const auth = new FakeAuthReadGateway();
    const { store } = createTestStore({
      auth: { authReadGateway: auth },
      public: { portfolioSite: { portfolioSiteReadGateway: read } },
    });

    const result = await store.dispatch(
      portfolioSiteApi.endpoints.getPortfolioSite.initiate("awa-ngono"),
    );

    expect(result.data?.identity.fullName).toBe("Mireille Etoa");
    expect(read.addresses).toEqual(["awa-ngono"]);
    expect(auth.meCalls).toBe(0);
  });

  it("une adresse inconnue répond « introuvable »", async () => {
    const read = new FakePortfolioSiteReadGateway();
    read.failure = new HttpException({ status: 404, message: "" });
    const { store } = createTestStore({
      public: { portfolioSite: { portfolioSiteReadGateway: read } },
    });

    const result = await store.dispatch(
      portfolioSiteApi.endpoints.getPortfolioSite.initiate("x"),
    );

    expect(result.error).toMatchObject({ kind: "notFound" });
  });
});

describe("site public : moteurs de recherche", () => {
  it("pose noindex puis le retire", () => {
    const head: { name: string; content: string }[] = [];
    const remove = addNoIndexMeta({
      createElement: () => {
        const meta = {
          name: "",
          content: "",
          remove: () => void head.splice(head.indexOf(meta), 1),
        };
        return meta;
      },
      head: { append: (meta: (typeof head)[number]) => void head.push(meta) },
    });
    expect(head.map((m) => [m.name, m.content])).toEqual([
      ["robots", "noindex"],
    ]);
    remove();
    expect(head).toEqual([]);
  });
});
