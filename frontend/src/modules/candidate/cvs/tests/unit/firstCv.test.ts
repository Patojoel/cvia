import { describe, expect, it } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { cvsApi } from "../../infra/api/cvsApi";
import { identityStatus } from "../../infra/loaders/identityStatus";
import {
  firstChoices,
  matchingChoices,
  occupationOf,
  occupationTitles,
  skillChoices,
  taskChoices,
  toggleChoice,
  withChoice,
  type CvChoices,
  otherDegrees,
  type JobChoices,
} from "../../models/CvChoices";
import {
  emptyCvDocument,
  emptyExperience,
  type CvDocument,
} from "../../models/CvDocument";
import {
  addExperience,
  canLeaveStep,
  chooseDegree,
  chooseLanguageLevel,
  creationStageIndex,
  firstCvProgress,
  isIdentityComplete,
  languageRows,
  missingAnswer,
  pendingSections,
  setYear,
  toggleStillThere,
  nextCreationStep,
  paperFocus,
  previousCreationStep,
  resumeCreationStep,
  resumeWelcomeStep,
  shiftYear,
  skillsLeft,
  welcomeStageIndex,
  withAccountContact,
  withKnownIdentity,
  withoutEmptyExperiences,
  withYears,
} from "../../models/firstCvFlow";
import { createGlobalCvAsync } from "../../usecases/create-global-cv/CreateGlobalCvAsync";
import { FakeCvsReadGateway } from "./FakeCvsReadGateway";
import { FakeCvsWriteGateway } from "./FakeCvsWriteGateway";

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

const CHOICES: CvChoices = {
  occupations: [
    {
      title: "Vendeur",
      feminineTitle: "Vendeuse",
      tasks: ["Tenir la caisse"],
      skills: ["Accueil", "Mobile Money"],
    },
    {
      title: "Comptable",
      feminineTitle: null,
      tasks: ["Saisir les factures"],
      skills: ["Excel", "Sage"],
    },
  ],
  cities: ["Douala", "Yaoundé"],
  degrees: ["BEPC", "BTS"],
  languages: ["Français", "Anglais"],
};

const amina = (change: Partial<CvDocument["identity"]> = {}): CvDocument => ({
  ...emptyCvDocument(),
  identity: {
    ...emptyCvDocument().identity,
    fullName: "Amina Ngo",
    headline: "Comptable",
    city: "Douala",
    phone: "+237699000000",
    ...change,
  },
});

const withWork = (...titles: string[]): CvDocument => ({
  ...amina(),
  experiences: titles.map((title) => ({ ...emptyExperience(), title })),
});

describe("L'identité, demandée une seule fois (UC-038 R1, R2)", () => {
  it("le nom, le métier, la ville et le téléphone suffisent ; l'e-mail est facultatif mais vérifié", () => {
    expect(isIdentityComplete(emptyCvDocument())).toBe(false);
    expect(isIdentityComplete(amina())).toBe(true);
    expect(isIdentityComplete(amina({ phone: "" }))).toBe(false);
    expect(isIdentityComplete(amina({ email: "amina" }))).toBe(false);
    expect(isIdentityComplete(amina({ email: "amina@exemple.com" }))).toBe(
      true,
    );
  });

  it("le numéro et l'adresse du compte remplissent seulement les cases vides", () => {
    const account = { phoneNumber: "+237611111111", email: "a@exemple.com" };
    expect(
      withAccountContact(emptyCvDocument(), account).identity,
    ).toMatchObject({ phone: "+237611111111", email: "a@exemple.com" });
    expect(withAccountContact(amina(), account).identity.phone).toBe(
      "+237699000000",
    );
    expect(withAccountContact(emptyCvDocument(), undefined)).toEqual(
      emptyCvDocument(),
    );
  });

  it("après un import, ce que le candidat a déjà dit l'emporte ; le reste vient du CV lu", () => {
    const read = {
      ...withWork("Caissière"),
      identity: {
        ...amina().identity,
        fullName: "NGO A.",
        phone: "",
        email: "lu@exemple.com",
      },
    };
    const merged = withKnownIdentity(read, amina().identity);
    expect(merged.identity).toMatchObject({
      fullName: "Amina Ngo",
      phone: "+237699000000",
      email: "lu@exemple.com",
    });
    expect(merged.experiences).toHaveLength(1);
  });
});

describe("Reprendre au même endroit (UC-038 R3)", () => {
  it("la bienvenue reprend à l'étape atteinte, ou à la première réponse qui manque", () => {
    expect(resumeWelcomeStep("", emptyCvDocument())).toBe("identity.name");
    expect(resumeWelcomeStep("identity.photo", amina())).toBe("identity.photo");
    expect(resumeWelcomeStep("identity.photo", amina({ city: "" }))).toBe(
      "identity.contact",
    );
    // Ancien parcours : l'identité est là, il ne reste qu'à choisir la suite.
    expect(resumeWelcomeStep("skills.list", amina())).toBe("identity.next");
  });

  it("la création reprend à l'étape atteinte ; une étape de l'ancien parcours, au travail", () => {
    expect(resumeCreationStep("skills.list", amina())).toBe("skills.list");
    expect(resumeCreationStep("work.tasks", amina())).toBe("work.any");
    expect(resumeCreationStep("work.tasks", withWork("Comptable"))).toBe(
      "work.tasks",
    );
    expect(resumeCreationStep("projects.list", withWork("Comptable"))).toBe(
      "work.recap",
    );
    expect(resumeCreationStep("identity.next", amina())).toBe("work.any");
  });
});

describe("Avancer et revenir (UC-038)", () => {
  it("seules les réponses obligatoires retiennent le candidat", () => {
    expect(canLeaveStep("identity.name", emptyCvDocument(), undefined)).toBe(
      false,
    );
    expect(canLeaveStep("identity.photo", emptyCvDocument(), undefined)).toBe(
      true,
    );
    expect(canLeaveStep("work.job", amina(), emptyExperience())).toBe(false);
    expect(canLeaveStep("work.tasks", amina(), emptyExperience())).toBe(true);
    expect(canLeaveStep("skills.list", amina(), undefined)).toBe(true);
  });

  it("R9 : sans travail, « Retour » depuis les études saute les écrans du travail", () => {
    expect(previousCreationStep("studies.degree", amina())).toBe("work.any");
    expect(previousCreationStep("studies.degree", withWork("Comptable"))).toBe(
      "work.recap",
    );
    expect(previousCreationStep("work.any", amina())).toBeNull();
    expect(previousCreationStep("work.job", withWork("A", "B"))).toBe(
      "work.recap",
    );
    expect(nextCreationStep("work.recap")).toBe("studies.degree");
    expect(nextCreationStep("layout.template")).toBeNull();
  });

  it("les étapes numérotées se cochent, l'aperçu montre la partie en cours", () => {
    expect(welcomeStageIndex("identity.contact")).toBe(2);
    expect(welcomeStageIndex("identity.next")).toBe(4);
    expect(creationStageIndex("work.years")).toBe(0);
    expect(creationStageIndex("languages.list")).toBe(3);
    expect(paperFocus("work.tasks")).toBe("experiences");
    expect(paperFocus("identity.contact")).toBe("contact");
  });
});

describe("Le travail, les études, les atouts, les langues", () => {
  it("un travail abandonné en route ne laisse pas de ligne vide", () => {
    const started = addExperience(withWork("Comptable"));
    expect(started.experiences).toHaveLength(2);
    expect(withoutEmptyExperiences(started).experiences).toHaveLength(1);
  });

  it("les années se règlent avec plus et moins, la fin jamais avant le début ni après cette année", () => {
    const job = withYears(emptyExperience(), 2026);
    expect(job).toMatchObject({ start: "2024", end: "2026" });
    expect(shiftYear(job, "end", 1, 2026).end).toBe("2026");
    const later = shiftYear({ ...job, end: "2024" }, "start", 1, 2026);
    expect(later).toMatchObject({ start: "2025", end: "2025" });
    expect(shiftYear({ ...job, end: "2024" }, "end", -1, 2026).end).toBe(
      "2024",
    );
    // « J'y travaille encore » : la fin reste vide.
    expect(shiftYear({ ...job, end: "" }, "start", 1, 2026).end).toBe("");
    const imported = { ...emptyExperience(), start: "2019-04", end: "" };
    expect(withYears(imported, 2026)).toBe(imported);
  });

  it("toucher deux fois le même diplôme ou le même niveau le retire", () => {
    const once = chooseDegree(amina(), "BTS", 2026);
    expect(once.educations).toMatchObject([{ degree: "BTS", year: "2026" }]);
    expect(chooseDegree(once, "BEPC", 2026).educations).toMatchObject([
      { degree: "BEPC", year: "2026" },
    ]);
    expect(chooseDegree(once, "BTS", 2026).educations).toEqual([]);

    const french = chooseLanguageLevel(amina(), "Français", "Bien");
    expect(
      chooseLanguageLevel(french, "Français", "Très bien").languages,
    ).toEqual([{ name: "Français", level: "Très bien" }]);
    expect(chooseLanguageLevel(french, "Français", "Bien").languages).toEqual(
      [],
    );
    expect(skillsLeft({ ...amina(), skills: ["Excel"] })).toBe(3);
  });
});

describe("Les réponses proposées (UC-039)", () => {
  it("chaque forme d'un métier a son bouton", () => {
    expect(occupationTitles(CHOICES)).toEqual([
      "Vendeur",
      "Vendeuse",
      "Comptable",
    ]);
  });

  it("un métier écrit à la main retrouve ses tâches, sans tenir compte des accents ni des majuscules", () => {
    expect(occupationOf(CHOICES, " VENDEUSE ")?.title).toBe("Vendeur");
    expect(occupationOf(CHOICES, "Aide-comptable")?.title).toBe("Comptable");
    expect(occupationOf(CHOICES, "Pilote")).toBeUndefined();
    expect(occupationOf(CHOICES, "")).toBeUndefined();
  });

  it("R8 : les propositions viennent du métier, les réponses ajoutées restent visibles", () => {
    expect(taskChoices(CHOICES, "Comptable", ["Former un stagiaire"])).toEqual([
      "Saisir les factures",
      "Former un stagiaire",
    ]);
    expect(
      skillChoices(CHOICES, ["Vendeuse", "Comptable"], ["Excel", "Sérieux"]),
    ).toEqual(["Accueil", "Mobile Money", "Excel", "Sage", "Sérieux"]);
    expect(toggleChoice(["Excel"], "Excel")).toEqual([]);
    expect(toggleChoice([], "Excel")).toEqual(["Excel"]);
  });

  it("écrire réduit la liste ; la réponse choisie reste toujours visible", () => {
    const cities = ["Douala", "Yaoundé", "Bafoussam"];
    expect(matchingChoices(cities, "yao")).toEqual(["Yaoundé"]);
    expect(matchingChoices(cities, "Kribi")).toEqual(cities);
    expect(matchingChoices(cities, "Douala")).toEqual(cities);
    expect(firstChoices(cities, 1, ["Bafoussam"])).toEqual([
      "Douala",
      "Bafoussam",
    ]);
  });
});

describe("Des choix qui suivent le métier (UC-093)", () => {
  const medical: JobChoices = {
    tasks: ["Accueillir les patients", "Prendre les rendez-vous"],
    skills: ["Vocabulaire médical", "Excel"],
    degrees: ["BTS Secrétariat médical", "Licence"],
  };

  it("R2 : un métier écrit a ses tâches, pas celles du métier le plus proche", () => {
    expect(taskChoices(CHOICES, "Aide-comptable", [], medical)).toEqual(
      medical.tasks,
    );
  });

  it("un métier préparé garde ses réponses en tête ; celles de l'assistant s'ajoutent sans doublon", () => {
    const suggested = {
      ...medical,
      tasks: ["saisir les FACTURES", "Préparer la paie"],
    };
    expect(taskChoices(CHOICES, "comptable", [], suggested)).toEqual([
      "Saisir les factures",
      "Préparer la paie",
    ]);
  });

  it("R7 : sans réponse de l'assistant, les choix préparés les plus proches", () => {
    expect(taskChoices(CHOICES, "Aide-comptable", [], undefined)).toEqual([
      "Saisir les factures",
    ]);
    expect(
      taskChoices(CHOICES, "Pilote", ["Voler"], {
        tasks: [],
        skills: [],
        degrees: [],
      }),
    ).toEqual(["Voler"]);
  });

  it("R2 : les atouts viennent de chaque métier exercé, puis du métier recherché", () => {
    expect(
      skillChoices(
        CHOICES,
        ["Secrétaire médicale", "Vendeuse"],
        ["Écoute"],
        (title) => (title === "Secrétaire médicale" ? medical : undefined),
      ),
    ).toEqual([
      "Vocabulaire médical",
      "Excel",
      "Accueil",
      "Mobile Money",
      "Écoute",
    ]);
  });

  it("les diplômes du pays ne répètent pas ceux du métier ; un diplôme écrit reste visible", () => {
    const choices = { ...CHOICES, degrees: ["BTS", "Licence", "Master"] };
    expect(otherDegrees(choices, medical.degrees, "Brevet de pilote")).toEqual([
      "Brevet de pilote",
      "BTS",
      "Master",
    ]);
    expect(otherDegrees(choices, medical.degrees, "Licence")).toEqual([
      "BTS",
      "Master",
    ]);
    expect(otherDegrees(choices, [], undefined)).toEqual(choices.degrees);
  });

  it("un métier ne se demande qu'une fois", async () => {
    const read = new FakeCvsReadGateway();
    read.jobChoices.set("Logisticien", medical);
    const { store } = createTestStore({
      candidate: { cvs: { cvsReadGateway: read } },
    });
    const ask = () =>
      store.dispatch(
        cvsApi.endpoints.getJobChoices.initiate({
          title: "Logisticien",
          language: "fr",
        }),
      );

    await ask();
    const again = await ask();

    expect(again.data).toEqual(medical);
    expect(read.jobsAsked).toEqual(["Logisticien"]);
  });
});

describe("Créer son CV, gratuit (UC-038 R4, R6)", () => {
  function setup() {
    const read = new FakeCvsReadGateway();
    const write = new FakeCvsWriteGateway();
    const { store, dispatch } = createTestStore({
      candidate: { cvs: { cvsReadGateway: read, cvsWriteGateway: write } },
    });
    return { store, dispatch, read, write };
  }

  it("envoie l'id du front et fait relire le CV", async () => {
    const { store, dispatch, read, write } = setup();
    await store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());

    await dispatch(
      createGlobalCvAsync({ id: "cv-1", document: amina() }),
    ).unwrap();
    await settle();

    expect(write.created).toEqual([{ id: "cv-1", document: amina() }]);
    expect(read.calls.globalCv).toBe(2);
  });

  it("R7 : les réponses proposées se lisent dans la langue du CV", async () => {
    const { store, read } = setup();
    read.choices = CHOICES;

    const result = await store.dispatch(
      cvsApi.endpoints.getMyCvChoices.initiate("fr"),
    );

    expect(result.data).toEqual(CHOICES);
    expect(read.choiceLanguages).toEqual(["fr"]);
  });

  it("R1 : la bienvenue s'ouvre sans CV ni identité, jamais avec un CV ou une lecture en échec", async () => {
    const newcomer = setup();
    expect(await identityStatus(newcomer.store)).toBe("missing");

    const known = setup();
    known.read.draft = { document: amina(), step: "", updatedAt: null };
    expect(await identityStatus(known.store)).toBe("known");

    const withCv = setup();
    withCv.read.globalCv = {
      id: "cv-1",
      document: emptyCvDocument(),
      version: 0,
      updatedAt: "2026-12-24T10:00:00Z",
      score: { value: 0, tips: [] },
    };
    expect(await identityStatus(withCv.store)).toBe("known");
    expect(withCv.read.calls.draft).toBe(0);

    const offline = setup();
    offline.read.getMyGlobalCv = async () => {
      throw new HttpException({ status: 503, message: "Unavailable" });
    };
    expect(await identityStatus(offline.store)).toBe("unknown");
  });
});

describe("Aider à continuer (UC-038 R1, R9)", () => {
  it("dit quelle réponse manque, une seule à la fois", () => {
    const empty = emptyCvDocument();
    expect(missingAnswer("identity.name", empty, undefined)).toBe("name");
    expect(missingAnswer("identity.contact", empty, undefined)).toBe("city");
    const contact = {
      ...empty,
      identity: { ...empty.identity, city: "Kribi", phone: "12", email: "a@" },
    };
    expect(missingAnswer("identity.contact", contact, undefined)).toBe("phone");
    contact.identity.phone = "699000000";
    expect(missingAnswer("identity.contact", contact, undefined)).toBe("email");
    contact.identity.email = "";
    expect(missingAnswer("identity.contact", contact, undefined)).toBeNull();
    expect(missingAnswer("work.job", empty, emptyExperience())).toBe("workJob");
    expect(missingAnswer("skills.list", empty, undefined)).toBeNull();
  });

  it("l'aperçu n'attend plus les parties déjà passées", () => {
    expect(pendingSections("identity.name")).toContain("experiences");
    expect(pendingSections("studies.degree")).toEqual([
      "educations",
      "skills",
      "languages",
    ]);
    expect(pendingSections("layout.template")).toEqual([]);
  });

  it("une année se choisit aussi dans la liste ; « J'y travaille encore » vide la fin", () => {
    const job = { ...emptyExperience(), start: "2020", end: "2022" };
    expect(setYear(job, "start", 2021, 2026).start).toBe("2021");
    expect(toggleStillThere(job, 2026).end).toBe("");
    expect(toggleStillThere({ ...job, end: "" }, 2026).end).toBe("2026");
  });

  it("ses propres mots s'ajoutent une seule fois, ses langues après celles du pays", () => {
    expect(withChoice(["Accueil"], " Accueil ")).toEqual(["Accueil"]);
    expect(
      languageRows(["Français"], [{ name: "Duala", level: "Bien" }]),
    ).toEqual([
      { name: "Français", level: "" },
      { name: "Duala", level: "Bien" },
    ]);
  });

  it("l'accueil montre l'avancement (R11)", () => {
    expect(firstCvProgress("identity.next")).toBe(30);
    expect(firstCvProgress("layout.template")).toBeGreaterThan(90);
  });
});
