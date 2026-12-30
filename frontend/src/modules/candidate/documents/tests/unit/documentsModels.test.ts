import { describe, expect, it } from "vitest";

import {
  cvFileName,
  defaultCvLanguage,
  formatAllowsPhoto,
  photoShown,
} from "../../models/CvLayout";
import { emptyCvDocument } from "../../../cvs/models/CvDocument";
import { paperContent, paperPeriod, paperTheme } from "../../models/CvPaper";
import {
  colorRefusal,
  contrast,
  CV_FONTS,
  DEFAULT_CV_STYLE,
  isCustomColor,
  isDefaultStyle,
  oneOf,
  MIN_ACCENT_CONTRAST,
  MIN_TEXT_CONTRAST,
  readableSuggestion,
  unreadableColor,
} from "../../models/CvStyle";
import {
  canAffordRetouch,
  cropRect,
  dragCrop,
  INITIAL_CROP,
  zoomCrop,
} from "../../models/CvPhoto";

describe("Formats (UC-045 R2)", () => {
  it("le Canada et les États-Unis n'affichent jamais la photo", () => {
    expect(formatAllowsPhoto("canada")).toBe(false);
    expect(formatAllowsPhoto("usa")).toBe(false);
    expect(formatAllowsPhoto("africa_fr")).toBe(true);
    expect(photoShown({ format: "usa", showPhoto: true }, true)).toBe(false);
  });

  it("la photo n'apparaît que si elle existe et que le candidat la veut", () => {
    expect(photoShown({ format: "france", showPhoto: true }, true)).toBe(true);
    expect(photoShown({ format: "france", showPhoto: false }, true)).toBe(
      false,
    );
    expect(photoShown({ format: "france", showPhoto: true }, false)).toBe(
      false,
    );
  });

  it("R6 : la langue des titres suit celle de l'application", () => {
    expect(defaultCvLanguage("En")).toBe("en");
    expect(defaultCvLanguage("Fr")).toBe("fr");
  });
});

describe("Nom du fichier (UC-042)", () => {
  it("garde lettres et chiffres sans accents, comme l'API", () => {
    expect(cvFileName("Awa Ngono", "pdf")).toBe("Awa_Ngono_CV.pdf");
    expect(cvFileName("Éloïse N'Diaye-Kamga", "docx")).toBe(
      "Eloise_N_Diaye_Kamga_CV.docx",
    );
    expect(cvFileName("  ", "pdf")).toBe("CV.pdf");
  });
});

describe("Recadrage (UC-040 R1)", () => {
  const landscape = { width: 1200, height: 800 };

  it("sans réglage, le plus grand carré centré", () => {
    expect(cropRect(landscape, INITIAL_CROP)).toEqual({
      sx: 200,
      sy: 0,
      size: 800,
    });
  });

  it("agrandir réduit le carré, qui reste dans l'image", () => {
    const rect = cropRect(landscape, zoomCrop(INITIAL_CROP, 2));
    expect(rect.size).toBe(400);
    expect(rect.sx).toBe(400);
    expect(rect.sy).toBe(200);
    expect(zoomCrop(INITIAL_CROP, 10).zoom).toBe(3);
  });

  it("glisser vers la droite montre la gauche de l'image, sans en sortir", () => {
    const moved = dragCrop(landscape, INITIAL_CROP, 100, 0, 300);
    const rect = cropRect(landscape, moved);
    expect(rect.sx).toBeLessThan(200);
    const far = dragCrop(landscape, INITIAL_CROP, 10_000, 0, 300);
    expect(cropRect(landscape, far).sx).toBe(0);
    expect(far.panY).toBe(0);
  });
});

describe("Retouche (UC-046)", () => {
  it("coûte 3 crédits : un solde plus bas propose de recharger", () => {
    expect(canAffordRetouch(3)).toBe(true);
    expect(canAffordRetouch(2)).toBe(false);
    expect(canAffordRetouch(undefined)).toBe(false);
  });
});

describe("Aperçu en direct (copie des règles du PDF)", () => {
  const cv = {
    identity: {
      fullName: "Awa Ngono",
      headline: "Assistante comptable",
      city: "Douala",
      phone: "+237699887766",
      email: "",
      birthDate: "1998-04-12",
      nationality: "Camerounaise",
      maritalStatus: "",
    },
    summary: "Trois ans en cabinet.",
    experiences: [
      {
        title: "Comptable",
        company: "Orange",
        city: "Douala",
        start: "2022-03",
        end: "",
        missions: ["Clôture", " "],
      },
    ],
    educations: [],
    skills: ["Sage", ""],
    languages: [{ name: "Anglais", level: "B2" }],
    projects: [],
    volunteering: [],
    interests: [],
    referees: [
      {
        name: "M. Ebode",
        role: "Chef comptable",
        organization: "Orange",
        contact: "699",
      },
    ],
    links: [],
  };
  const keys = (format: "africa_fr" | "africa_en" | "usa" | "canada") =>
    paperContent(cv, {
      format,
      showPhoto: true,
      hasPhoto: true,
      language: "fr",
    }).sections.map((s) => s.key);

  it("une section vide n'apparaît pas, une ligne vide non plus", () => {
    const content = paperContent(cv, {
      format: "france",
      showPhoto: true,
      hasPhoto: true,
      language: "fr",
    });
    expect(content.sections.map((s) => s.key)).toEqual([
      "summary",
      "experiences",
      "skills",
      "languages",
    ]);
    expect(content.sections[1]?.entries[0]?.bullets).toEqual(["Clôture"]);
    expect(content.sections[2]?.items).toEqual(["Sage"]);
    expect(content.contact).toEqual(["+237699887766", "Douala"]);
  });

  it("R2 : informations personnelles en Afrique francophone, référents en Afrique anglophone", () => {
    expect(keys("africa_fr")).toContain("personalDetails");
    expect(keys("africa_fr")).not.toContain("referees");
    expect(keys("africa_en")).toContain("referees");
    expect(keys("africa_en")).not.toContain("personalDetails");
  });

  it("aux États-Unis, « Résumé » et jamais de photo ; titres dans la langue du CV", () => {
    const usa = paperContent(cv, {
      format: "usa",
      showPhoto: true,
      hasPhoto: true,
      language: "en",
    });
    expect(usa.sections[0]?.title).toBe("Summary");
    expect(usa.showsPhoto).toBe(false);
    expect(
      paperContent(cv, {
        format: "canada",
        showPhoto: true,
        hasPhoto: true,
        language: "fr",
      }).showsPhoto,
    ).toBe(false);
  });

  it("une période s'écrit 03/2022 - aujourd'hui", () => {
    expect(paperPeriod("2022-03", "", "aujourd'hui")).toBe(
      "03/2022 - aujourd'hui",
    );
    expect(paperPeriod("2020", "2021-06", "present")).toBe("2020 - 06/2021");
    expect(paperPeriod("", "", "present")).toBe("");
  });
});

describe("Apparence du CV (UC-048)", () => {
  it("R3 : le contraste suit WCAG, de 1 à 21", () => {
    expect(contrast("#000000", "#FFFFFF")).toBeCloseTo(21, 1);
    expect(contrast("#777777", "#FFFFFF")).toBeCloseTo(4.48, 2);
  });

  it("R3 : un texte jaune clair sur fond blanc est refusé, l'écran propose un jaune foncé lisible", () => {
    const style = { ...DEFAULT_CV_STYLE, textColor: "#FDE047" };

    expect(unreadableColor(style)).toBe("textColor");
    const suggestion = readableSuggestion(style, "textColor");
    expect(contrast(suggestion, "#FFFFFF")).toBeGreaterThanOrEqual(
      MIN_TEXT_CONTRAST,
    );
    expect(unreadableColor({ ...style, textColor: suggestion })).toBeNull();
  });

  it("R3 : un fond sombre avec le texte noir du modèle demande de changer le fond", () => {
    const style = { ...DEFAULT_CV_STYLE, background: "#1F2937" };

    expect(unreadableColor(style)).toBe("background");
    const lighter = readableSuggestion(style, "background");
    expect(unreadableColor({ ...style, background: lighter })).toBeNull();
  });

  it("R3 : une couleur principale pâle est refusée, puis corrigée", () => {
    const style = { ...DEFAULT_CV_STYLE, accent: "#93C5FD" };

    expect(unreadableColor(style)).toBe("accent");
    expect(
      contrast(readableSuggestion(style, "accent"), "#FFFFFF"),
    ).toBeGreaterThanOrEqual(MIN_ACCENT_CONTRAST);
  });

  it("R6 : les couleurs choisies passent avant celles du modèle, et restent en changeant de modèle", () => {
    const style = {
      ...DEFAULT_CV_STYLE,
      accent: "#1E3A8A",
      textSize: "large",
      spacing: "airy",
      photoShape: "round",
    } as const;

    expect(paperTheme("modern").accent).toBe("#0F4C5C");
    expect(paperTheme("modern", style).accent).toBe("#1E3A8A");
    expect(paperTheme("classic", style).accent).toBe("#1E3A8A");
    expect(paperTheme("classic", style).bodySize).toBe(11);
    expect(paperTheme("classic", style).spacing).toBeCloseTo(12.15);
    expect(paperTheme("classic", style).roundPhoto).toBe(true);
  });

  it("une couleur principale pâle garde un texte sombre dans la colonne du modèle « moderne »", () => {
    const theme = paperTheme("modern", {
      ...DEFAULT_CV_STYLE,
      accent: "#FBBF24",
      textColor: "#F9FAFB",
      background: "#111827",
    });
    expect(theme.onAccent).toBe("#111827");
  });
});

describe("Réglages de l'apparence (UC-048)", () => {
  it("une valeur inconnue n'est pas retenue", () => {
    expect(oneOf(CV_FONTS, "inter")).toBe("inter");
    expect(oneOf(CV_FONTS, "comic")).toBeNull();
  });

  it("R6 : l'apparence des modèles se reconnaît", () => {
    expect(isDefaultStyle(DEFAULT_CV_STYLE)).toBe(true);
    expect(isDefaultStyle({ ...DEFAULT_CV_STYLE, font: "inter" })).toBe(false);
  });

  it("une couleur hors palette est personnalisée", () => {
    expect(isCustomColor("accent", "#123457")).toBe(true);
    expect(isCustomColor("accent", null)).toBe(false);
  });

  it("R3 : une couleur illisible est refusée avec une proposition lisible", () => {
    expect(colorRefusal(DEFAULT_CV_STYLE)).toBeNull();
    const refusal = colorRefusal({
      ...DEFAULT_CV_STYLE,
      textColor: "#FAFAFA",
    });
    expect(refusal?.role).toBe("textColor");
    expect(
      contrast(refusal?.suggestion ?? "", "#FFFFFF"),
    ).toBeGreaterThanOrEqual(MIN_TEXT_CONTRAST);
  });
});

describe("Format Europass (UC-099)", () => {
  const cv = {
    ...emptyCvDocument(),
    identity: {
      ...emptyCvDocument().identity,
      birthDate: "1995-03-12",
      nationality: "Camerounaise",
      maritalStatus: "Mariée",
    },
    summary: "Comptable",
    experiences: [
      {
        title: "Comptable",
        company: "Sotrac",
        city: "",
        start: "",
        end: "",
        missions: [],
      },
    ],
    educations: [{ degree: "BTS", school: "", city: "", year: "2016" }],
    skills: ["Paie"],
    languages: [{ name: "Anglais", level: "B2" }],
    referees: [{ name: "M. Ndi", role: "", organization: "", contact: "" }],
  };
  const content = paperContent(cv, {
    format: "europass",
    showPhoto: true,
    hasPhoto: true,
    language: "fr",
  });

  it("suit l'ordre et les titres du PDF", () => {
    expect(content.sections.map((section) => section.title)).toEqual([
      "Informations personnelles",
      "À propos de moi",
      "Expérience professionnelle",
      "Formation",
      "Compétences linguistiques",
      "Compétences",
    ]);
  });

  it("montre la naissance et la nationalité, jamais la situation familiale", () => {
    expect(content.sections[0]?.items).toEqual([
      "Date de naissance : 12 mars 1995",
      "Nationalité : Camerounaise",
    ]);
    expect(content.showsPhoto).toBe(true);
  });
});
