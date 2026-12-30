import { describe, expect, it } from "vitest";

import { CvsFactory } from "../../infra/repo/factory/CvsFactory";
import { paperContent } from "../../../documents/models/CvPaper";
import { changedSection, usableUnsavedCv } from "../../models/cvEditing";
import {
  cleanCvDocument,
  emptyCvDocument,
  type CvDocument,
  type CvLink,
} from "../../models/CvDocument";
import {
  askedLinksOf,
  cleanLinks,
  emptyLink,
  hasLinkProblem,
  linkProblem,
  linkSiteOf,
  MAX_CV_LINKS,
  shownLink,
} from "../../models/cvLinks";
import { addToGlobal, globalAdditions } from "../../models/globalAdditions";

const link = (url: string, onCv = true): CvLink => ({ url, onCv });
const cvWith = (...links: CvLink[]): CvDocument => ({
  ...emptyCvDocument(),
  links,
});

describe("Liens professionnels (UC-108)", () => {
  it.each([
    ["https://www.linkedin.com/in/awa", "linkedin"],
    ["https://cm.linkedin.com/in/awa", "linkedin"],
    ["github.com/awa", "github"],
    ["https://gitlab.com/awa", "gitlab"],
    ["https://www.behance.net/awa", "behance"],
    ["https://dribbble.com/awa", "dribbble"],
    ["https://youtu.be/abc", "youtube"],
    ["https://instagram.com/awa", "instagram"],
    ["https://facebook.com/awa", "facebook"],
    ["https://twitter.com/awa", "x"],
    ["https://x.com/awa", "x"],
    ["https://www.tiktok.com/@awa", "tiktok"],
    ["https://awa.cm", "website"],
    ["https://github.com.exemple.cm", "website"],
    ["https://netflix.com", "website"],
  ])("R2 : %s est reconnu comme %s", (url, site) => {
    expect(linkSiteOf(url)).toBe(site);
  });

  it("R2 : une adresse en cours de saisie n'est pas encore un site", () => {
    expect(linkSiteOf("")).toBeNull();
    expect(linkSiteOf("linkedin")).toBeNull();
    expect(linkSiteOf("javascript:alert(1)")).toBeNull();
  });

  it("R3 : un nouveau lien est montré sur les CV", () => {
    expect(emptyLink()).toEqual({ url: "", onCv: true });
  });

  it("R1 : une adresse refusée ou déjà donnée se signale, une ligne vide non", () => {
    const links = [
      link("linkedin.com/in/awa"),
      link(""),
      link("http://awa.cm"),
      link("https://192.168.1.1"),
      link("https://www.linkedin.com/in/Awa/"),
    ];
    expect(links.map((_, index) => linkProblem(links, index))).toEqual([
      null,
      null,
      "invalid",
      "invalid",
      "duplicate",
    ]);
    expect(hasLinkProblem(links)).toBe(true);
    expect(hasLinkProblem([link("linkedin.com/in/awa"), link("")])).toBe(false);
  });

  it("R1 : ce qui part à l'API : https complété, ni vide, ni refusé, ni doublon, 8 au plus", () => {
    expect(
      cleanLinks([
        link(" linkedin.com/in/awa ", false),
        link(""),
        link("javascript:alert(1)"),
        link("https://www.linkedin.com/in/awa/"),
        link("github.com/awa"),
      ]),
    ).toEqual([
      { url: "https://linkedin.com/in/awa", onCv: false },
      { url: "https://github.com/awa", onCv: true },
    ]);
    const many = Array.from({ length: 10 }, (_, i) => link(`awa${i}.cm`));
    expect(cleanLinks(many)).toHaveLength(MAX_CV_LINKS);
    expect(cleanCvDocument(cvWith(link("awa.cm"))).links).toEqual([
      { url: "https://awa.cm/", onCv: true },
    ]);
  });

  it("R7 : un lien s'écrit court", () => {
    expect(shownLink("https://www.linkedin.com/in/awa-sall/")).toBe(
      "linkedin.com/in/awa-sall",
    );
    expect(shownLink("https://awa.cm/")).toBe("awa.cm");
  });

  it("R7 : l'aperçu montre les liens allumés, sous le contact", () => {
    const cv = cvWith(
      link("linkedin.com/in/awa"),
      link("https://github.com/awa", false),
      link("en cours"),
    );
    cv.identity.phone = "+237699887766";
    const { contact, links } = paperContent(cv, {
      format: "france",
      showPhoto: false,
      hasPhoto: false,
      language: "fr",
    });
    expect(contact).toEqual(["+237699887766"]);
    expect(links).toEqual([
      { text: "linkedin.com/in/awa", href: "https://linkedin.com/in/awa" },
    ]);
  });

  it("changer un lien encadre l'en-tête de l'aperçu", () => {
    const before = cvWith();
    expect(changedSection(before, { ...before, links: [emptyLink()] })).toBe(
      "header",
    );
  });

  it("S5 : une copie du téléphone d'avant les liens se reprend sans lien", () => {
    const old: Partial<CvDocument> = { ...cvWith(), summary: "Comptable" };
    delete old.links;
    const copy = usableUnsavedCv(
      { version: 3, document: old as CvDocument },
      3,
    );
    expect(copy?.summary).toBe("Comptable");
    expect(copy?.links).toEqual([]);
  });

  it("R6 : seuls les liens demandés que l'écran connaît se disent", () => {
    expect(askedLinksOf(["github", "portfolio", "mastodon"])).toEqual([
      "github",
      "portfolio",
    ]);
    expect(askedLinksOf(undefined)).toEqual([]);
  });

  it("UC-066 : un lien ajouté au CV adapté peut remonter au CV global", () => {
    const global = cvWith(link("https://linkedin.com/in/awa", false));
    const tailored = cvWith(
      link("https://www.linkedin.com/in/awa/"),
      link("https://github.com/awa"),
    );
    const additions = globalAdditions(global, tailored);
    expect(additions).toEqual([
      {
        key: "links:github.com/awa",
        section: "links",
        label: "github.com/awa",
      },
    ]);
    expect(
      addToGlobal(global, tailored, [additions[0]?.key ?? ""]).links,
    ).toEqual([
      { url: "https://linkedin.com/in/awa", onCv: false },
      { url: "https://github.com/awa", onCv: true },
    ]);
  });

  it("UC-066 : aucun lien ne se propose quand le CV global en a déjà 8", () => {
    const full = cvWith(
      ...Array.from({ length: MAX_CV_LINKS }, (_, i) =>
        link(`https://awa${i}.cm/`),
      ),
    );
    expect(globalAdditions(full, cvWith(link("https://new.cm/")))).toEqual([]);
  });

  it("S5 : un CV enregistré avant les liens se lit sans lien", () => {
    const old = CvsFactory.toDocumentApi(cvWith());
    delete old.links;
    expect(CvsFactory.documentFromApi(old).links).toEqual([]);
  });

  it("les liens vont à l'API et en reviennent avec leur interrupteur", () => {
    const sent = CvsFactory.toDocumentApi(
      cvWith(link("github.com/awa", false)),
    );
    expect(sent.links).toEqual([
      { url: "https://github.com/awa", onCv: false },
    ]);
    expect(CvsFactory.documentFromApi(sent).links).toEqual(sent.links);
  });
});
