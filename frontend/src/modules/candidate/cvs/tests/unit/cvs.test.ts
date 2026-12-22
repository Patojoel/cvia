import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { cvsApi } from "../../infra/api/cvsApi";
import { CvsFactory } from "../../infra/repo/factory/CvsFactory";
import {
  aiJobDestination,
  aiJobPollingInterval,
  AI_JOB_POLL_MS,
  type AiJob,
} from "../../models/AiJob";
import {
  addTag,
  cleanCvDocument,
  emptyCvDocument,
  emptyExperience,
  isValidPeriod,
  textToMissions,
  type CvDocument,
} from "../../models/CvDocument";
import {
  cvFileProblem,
  MAX_CV_FILE_BYTES,
  preferredVoiceType,
} from "../../models/cvFiles";
import {
  changedSection,
  editorRequestOf,
  usableUnsavedCv,
} from "../../models/cvEditing";
import {
  applyImprovement,
  canAffordImprovement,
  changedImprovements,
  filledImprovableSections,
  improvableOf,
  improvementCost,
  improvementOffer,
  improvementPhase,
  improvementRows,
  improvementSubject,
  tipSection,
  toggleSection,
} from "../../models/cvImprovement";
import {
  needsAdvice,
  scoreAdvice,
  tipEditorSection,
} from "../../models/cvScore";
import { cvOverviewRows } from "../../models/cvOverview";
import { pointsToCheck } from "../../models/cvReview";
import {
  balanceAfter,
  canAfford,
  canCompose,
  FINISH_STEP,
  firstQuestionOf,
  GUIDED_QUESTIONS,
  nextStep,
  previousStep,
  progressOf,
  resumeStep,
  sectionSummaries,
} from "../../models/guidedFlow";
import type { GlobalCv } from "../../models/GlobalCv";
import { completeCvDraftAsync } from "../../usecases/complete-cv-draft/CompleteCvDraftAsync";
import { deleteGlobalCvAsync } from "../../usecases/delete-global-cv/DeleteGlobalCvAsync";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { requestCvImprovementAsync } from "../../usecases/request-cv-improvement/RequestCvImprovementAsync";
import { rewriteTextAsync } from "../../usecases/rewrite-text/RewriteTextAsync";
import { saveCvDraftAsync } from "../../usecases/save-cv-draft/SaveCvDraftAsync";
import { FakeCvsReadGateway } from "./FakeCvsReadGateway";
import { FakeCvsWriteGateway } from "./FakeCvsWriteGateway";

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

const withName = (name: string): CvDocument => ({
  ...emptyCvDocument(),
  identity: { ...emptyCvDocument().identity, fullName: name },
});

const GLOBAL_CV: GlobalCv = {
  id: "cv-1",
  document: withName("Awa Ngono"),
  version: 0,
  updatedAt: "2026-12-21T10:00:00Z",
  score: { value: 15, tips: ["ADD_SUMMARY"] },
};

function setup() {
  const read = new FakeCvsReadGateway();
  const write = new FakeCvsWriteGateway();
  const { store, dispatch } = createTestStore({
    candidate: { cvs: { cvsReadGateway: read, cvsWriteGateway: write } },
  });
  return { store, dispatch, read, write };
}

describe("Parcours guidé (UC-031)", () => {
  it("l'identité a 4 questions, chaque autre section 1, puis l'écran de fin", () => {
    expect(GUIDED_QUESTIONS).toHaveLength(12);
    expect(progressOf("identity.headline")).toMatchObject({
      sectionNumber: 1,
      sectionCount: 9,
      questionNumber: 2,
      questionCount: 4,
    });
    expect(progressOf("experiences.list")).toMatchObject({
      sectionNumber: 3,
      questionNumber: 1,
      questionCount: 1,
    });
    expect(nextStep("interests.list")).toBe(FINISH_STEP);
    expect(previousStep(FINISH_STEP)).toBe("interests.list");
    expect(previousStep("identity.fullName")).toBeNull();
  });

  it("R2 : le parcours reprend à la question enregistrée, ou au début si elle est inconnue", () => {
    expect(resumeStep("skills.list")).toBe("skills.list");
    expect(resumeStep("finish")).toBe(FINISH_STEP);
    expect(resumeStep("")).toBe("identity.fullName");
    expect(resumeStep("ancienne.question")).toBe("identity.fullName");
    expect(firstQuestionOf("identity")).toBe("identity.fullName");
  });

  it("R3 : une section vide est « passée » sur l'écran de fin", () => {
    const document = { ...withName("Awa"), skills: ["Sage", "Excel"] };
    const summaries = sectionSummaries(document);
    expect(summaries.find((s) => s.section === "skills")).toEqual({
      section: "skills",
      count: 2,
      skipped: false,
    });
    expect(summaries.find((s) => s.section === "projects")).toEqual({
      section: "projects",
      count: 0,
      skipped: true,
    });
  });

  it("on ne crée pas un CV sans nom, ni sans 3 crédits (R7)", () => {
    expect(canCompose(emptyCvDocument())).toBe(false);
    expect(canCompose(withName("Awa"))).toBe(true);
    expect(canAfford(2, 3)).toBe(false);
    expect(canAfford(3, 3)).toBe(true);
    expect(canAfford(undefined, 3)).toBe(false);
  });

  it("R2 : chaque réponse enregistrée relit le brouillon", async () => {
    const { store, dispatch, read, write } = setup();
    await store.dispatch(cvsApi.endpoints.getMyCvDraft.initiate());
    expect(read.calls.draft).toBe(1);

    await dispatch(
      saveCvDraftAsync({
        document: withName("Awa"),
        step: "identity.headline",
      }),
    ).unwrap();
    await settle();

    expect(write.savedDrafts).toHaveLength(1);
    expect(read.calls.draft).toBe(2);
  });

  it("R4 : « Créer mon CV » envoie la clé d'idempotence et rend la tâche", async () => {
    const { dispatch, write } = setup();

    const response = await dispatch(
      completeCvDraftAsync({ idempotencyKey: "key-1" }),
    ).unwrap();

    expect(write.completed).toEqual([{ idempotencyKey: "key-1" }]);
    expect(response.jobId).toBe("job-1");
  });
});

describe("Document de CV", () => {
  it("les missions s'écrivent une par ligne et se nettoient à l'envoi", () => {
    expect(textToMissions("Saisie\n\nTVA")).toEqual(["Saisie", "", "TVA"]);
    const document = {
      ...withName(" Awa "),
      experiences: [
        {
          ...emptyExperience(),
          title: "Comptable",
          missions: ["Saisie ", "", " TVA"],
        },
        emptyExperience(),
      ],
    };
    const clean = cleanCvDocument(document);
    expect(clean.identity.fullName).toBe("Awa");
    expect(clean.experiences).toEqual([
      { ...emptyExperience(), title: "Comptable", missions: ["Saisie", "TVA"] },
    ]);
  });

  it("une étiquette s'ajoute sans doublon ni vide", () => {
    expect(addTag(["Excel"], " excel ")).toEqual(["Excel"]);
    expect(addTag(["Excel"], "  ")).toEqual(["Excel"]);
    expect(addTag(["Excel"], "Sage")).toEqual(["Excel", "Sage"]);
  });

  it("une période s'écrit 2022 ou 2022-01", () => {
    expect(isValidPeriod("2022")).toBe(true);
    expect(isValidPeriod("2022-01")).toBe(true);
    expect(isValidPeriod("")).toBe(true);
    expect(isValidPeriod("2022-13")).toBe(false);
    expect(isValidPeriod("janvier")).toBe(false);
  });
});

describe("Import (UC-034)", () => {
  it("R8 : un fichier vide ou de plus de 10 Mo est signalé avant l'envoi", () => {
    expect(cvFileProblem(0)).toBe("empty");
    expect(cvFileProblem(MAX_CV_FILE_BYTES + 1)).toBe("tooLarge");
    expect(cvFileProblem(412_000)).toBeNull();
  });

  it("E07 : les champs essentiels vides et les postes sans date sont à vérifier", () => {
    const document = {
      ...withName("Awa"),
      summary: "Résumé",
      experiences: [{ ...emptyExperience(), title: "Aide-comptable" }],
    };
    expect(pointsToCheck(document)).toEqual([
      { kind: "identity", field: "headline" },
      { kind: "identity", field: "city" },
      { kind: "experienceStart", index: 0 },
    ]);
  });
});

describe("Tâches IA", () => {
  const job = (
    status: AiJob["status"],
    kind: AiJob["kind"] = "cv.import",
  ): AiJob => ({ id: "job-1", kind, status, errorCode: null });

  it("la tâche se relit toutes les 2 s tant qu'elle est en cours", () => {
    expect(aiJobPollingInterval(undefined)).toBe(AI_JOB_POLL_MS);
    expect(aiJobPollingInterval(job("pending"))).toBe(AI_JOB_POLL_MS);
    expect(aiJobPollingInterval(job("failed"))).toBe(0);
  });

  it("réussie, elle mène à la vérification de l'import ou au CV global", () => {
    expect(aiJobDestination(job("succeeded"))).toEqual({
      to: "importReview",
      importId: "job-1",
    });
    expect(aiJobDestination(job("succeeded", "cv.compose"))).toEqual({
      to: "globalCv",
    });
    expect(aiJobDestination(job("failed"))).toBeNull();
  });

  it("une tâche terminée fait relire le solde (débit ou crédits rendus) et le CV", async () => {
    const { store, read } = setup();
    read.globalCv = GLOBAL_CV;
    await store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());
    read.jobs.set("job-1", job("failed"));

    await store.dispatch(cvsApi.endpoints.getMyAiJob.initiate("job-1"));
    await settle();

    expect(read.calls.globalCv).toBe(2);
  });

  it("un genre ou un statut inconnu ne bloque pas l'écran", () => {
    expect(
      CvsFactory.aiJobFromApi({
        id: "j",
        kind: "cv.letter",
        status: "queued",
        errorCode: null,
      }),
    ).toEqual({
      id: "j",
      kind: "other",
      status: "pending",
      errorCode: null,
    });
  });
});

describe("CV global (UC-035, UC-036)", () => {
  it("sans CV global, la lecture répond « introuvable » : l'écran propose de le créer", async () => {
    const { store } = setup();

    const result = await store.dispatch(
      cvsApi.endpoints.getMyGlobalCv.initiate(),
    );

    expect(result.error).toMatchObject({
      kind: "notFound",
      code: "GLOBAL_CV_NOT_FOUND",
    });
  });

  it("R10 : chaque enregistrement fait relire le CV, donc son score", async () => {
    const { store, dispatch, read, write } = setup();
    read.globalCv = GLOBAL_CV;
    await store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());

    const saved = await dispatch(
      editGlobalCvAsync({ document: GLOBAL_CV.document, version: 0 }),
    ).unwrap();
    await settle();

    expect(saved.version).toBe(1);
    expect(write.edits).toHaveLength(1);
    expect(read.calls.globalCv).toBe(2);
  });

  it("UC-037 : supprimer le CV global fait relire le CV, qui devient introuvable", async () => {
    const { store, dispatch, read, write } = setup();
    read.globalCv = GLOBAL_CV;
    await store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());

    read.globalCv = null;
    await dispatch(deleteGlobalCvAsync()).unwrap();
    await settle();

    expect(write.deletions).toBe(1);
    expect(read.calls.globalCv).toBe(2);
    const state = cvsApi.endpoints.getMyGlobalCv.select()(store.getState());
    expect(state.error).toMatchObject({ kind: "notFound" });
  });

  it("un conseil inconnu de ce front devient « other »", () => {
    const cv = CvsFactory.globalCvFromApi({
      ...GLOBAL_CV,
      score: { value: 50, tips: ["ADD_SUMMARY", "NEW_TIP"] },
    });
    expect(cv.score.tips).toEqual(["ADD_SUMMARY", "other"]);
  });
});

describe("Reformulation (UC-032)", () => {
  it("R6 : la proposition est rendue, rien n'est enregistré", async () => {
    const { dispatch, write } = setup();

    const lines = await dispatch(
      rewriteTextAsync({
        text: "je faisais la saisie",
        kind: "missions",
        language: "fr",
      }),
    ).unwrap();

    expect(lines).toEqual(["Ligne proposée."]);
    expect(write.savedDrafts).toHaveLength(0);
    expect(write.edits).toHaveLength(0);
  });
});

describe("Saisie vocale (UC-033)", () => {
  it("préfère l'Ogg, puis le MP4, et ne prend le WebM qu'en dernier", () => {
    expect(preferredVoiceType(() => true)).toBe("audio/ogg;codecs=opus");
    expect(preferredVoiceType((t) => t !== "audio/ogg;codecs=opus")).toBe(
      "audio/mp4",
    );
    expect(preferredVoiceType((t) => t === "audio/webm")).toBe("audio/webm");
  });

  it("laisse le navigateur choisir quand aucun format connu n'est pris en charge", () => {
    expect(preferredVoiceType(() => false)).toBeUndefined();
  });
});

describe("Éditeur avec aperçu", () => {
  const base = withName("Awa Ngono");

  it("encadre dans l'aperçu la section que la frappe a changée", () => {
    expect(changedSection(base, { ...base, summary: "Nouveau" })).toBe(
      "summary",
    );
    expect(
      changedSection(base, {
        ...base,
        identity: { ...base.identity, fullName: "Awa N." },
      }),
    ).toBe("header");
    expect(
      changedSection(base, {
        ...base,
        identity: { ...base.identity, nationality: "Camerounaise" },
      }),
    ).toBe("personalDetails");
    expect(changedSection(base, { ...base, skills: ["Sage"] })).toBe("skills");
    expect(changedSection(base, base)).toBeNull();
  });

  it("la copie gardée sur le téléphone ne se reprend que sur la même version", () => {
    const stored = { version: 3, document: base };
    expect(usableUnsavedCv(stored, 3)).toBe(base);
    expect(usableUnsavedCv(stored, 4)).toBeNull();
    expect(usableUnsavedCv(null, 3)).toBeNull();
  });
});

describe("CV global enregistré (E08)", () => {
  it("résume chaque section remplie sur une ligne, les sections vides n'apparaissent pas", () => {
    const cv: CvDocument = {
      ...withName("Awa Ngono"),
      experiences: [
        {
          title: "Comptable",
          company: "Orange",
          city: "",
          start: "2022",
          end: "",
          missions: [],
        },
        {
          title: "Aide-comptable",
          company: "Mbarga",
          city: "",
          start: "2020",
          end: "2022",
          missions: [],
        },
      ],
      skills: ["Sage", "Excel", "", "TVA", "Paie"],
      languages: [
        { name: "Anglais", level: "B2" },
        { name: "Français", level: "" },
      ],
    };

    expect(cvOverviewRows(cv)).toEqual([
      { section: "experiences", count: 2, detail: "Comptable, Orange" },
      { section: "skills", count: 4, detail: "Sage, Excel, TVA" },
      { section: "languages", count: 2, detail: "Anglais B2, Français" },
    ]);
  });
});

describe("Amélioration par l'IA (UC-047)", () => {
  const cv: CvDocument = {
    ...withName("Awa Ngono"),
    summary: "Comptable organisee.",
    skills: ["excel", "sage"],
  };
  const proposal: CvDocument = {
    ...cv,
    summary: "Comptable rigoureuse et organisée.",
    skills: ["Excel", "Sage"],
  };

  it("R2 : une section coûte 1 crédit, plusieurs sections 2 crédits", () => {
    expect(improvementCost(["summary"])).toBe(1);
    expect(improvementCost(["summary", "skills", "interests"])).toBe(2);
    expect(canAffordImprovement(1, ["summary", "skills"])).toBe(false);
    expect(canAffordImprovement(undefined, ["summary"])).toBe(true);
  });

  it("R1, R10 : expériences et diplômes ne s'améliorent pas, une section vide non plus", () => {
    expect(improvableOf("experiences")).toBeNull();
    expect(improvableOf("educations")).toBeNull();
    expect(improvableOf("identity")).toBe("headline");
    expect(filledImprovableSections(cv)).toEqual(["summary", "skills"]);
  });

  it("le conseil « allonger le résumé » propose d'améliorer le résumé", () => {
    expect(tipSection("LENGTHEN_SUMMARY")).toBe("summary");
    expect(tipSection("ADD_EXPERIENCE")).toBeNull();
  });

  it("R6 : Garder ne reprend que les sections choisies, le reste ne bouge pas", () => {
    expect(changedImprovements(cv, proposal, ["summary", "skills"])).toEqual([
      "summary",
      "skills",
    ]);

    const kept = applyImprovement(cv, proposal, ["summary"]);

    expect(kept.summary).toBe("Comptable rigoureuse et organisée.");
    expect(kept.skills).toEqual(["excel", "sage"]);
    expect(kept.identity.fullName).toBe("Awa Ngono");
  });

  it("l'éditeur s'ouvre sur les sections demandées, les inconnues sont ignorées", () => {
    expect(
      editorRequestOf({
        open: ["skills", "x"],
        improve: ["summary", "experiences"],
      }),
    ).toEqual({ open: ["skills"], improve: ["summary"] });
    expect(editorRequestOf({ improve: ["experiences"] })).toEqual({
      open: [],
      improve: null,
    });
    expect(editorRequestOf(null)).toEqual({ open: [], improve: null });
  });

  it("la carte d'amélioration propose les sections remplies, sauf si elle est repoussée", () => {
    expect(improvementOffer(cv, false)).toEqual({
      sections: ["summary", "skills"],
      credits: 2,
    });
    expect(improvementOffer(cv, true)).toBeNull();
    expect(improvementOffer(withName("Awa"), false)).toBeNull();
  });

  it("la feuille améliore une section, ou tout le CV", () => {
    expect(improvementSubject(["summary"])).toBe("summary");
    expect(improvementSubject(["summary", "skills"])).toBe("wholeCv");
  });

  it("la feuille passe du réglage à l'attente, puis au résultat ou à l'échec", () => {
    const base = {
      opened: true,
      requested: false,
      failed: false,
      hasProposal: false,
    };
    expect(improvementPhase({ ...base, opened: false })).toBe("closed");
    expect(improvementPhase(base)).toBe("configure");
    expect(improvementPhase({ ...base, requested: true })).toBe("waiting");
    expect(improvementPhase({ ...base, requested: true, failed: true })).toBe(
      "failed",
    );
    expect(
      improvementPhase({ ...base, requested: true, hasProposal: true }),
    ).toBe("result");
  });

  it("R6 : chaque section changée est gardée, sauf celles écartées", () => {
    const rows = improvementRows(
      cv,
      proposal,
      ["summary", "skills"],
      ["skills"],
    );

    expect(rows.map((r) => [r.section, r.kept])).toEqual([
      ["summary", true],
      ["skills", false],
    ]);
    expect(rows[0]?.after).toBe("Comptable rigoureuse et organisée.");
    expect(toggleSection(["skills"], "skills")).toEqual([]);
    expect(toggleSection([], "summary")).toEqual(["summary"]);
  });

  it("R4 : la demande envoie la clé d'idempotence et rend la tâche et son coût", async () => {
    const { dispatch, write } = setup();

    const response = await dispatch(
      requestCvImprovementAsync({
        sections: ["summary"],
        tone: "formal",
        instruction: "",
        language: "fr",
        idempotencyKey: "key-improve",
      }),
    ).unwrap();

    expect(write.improvements[0]?.idempotencyKey).toBe("key-improve");
    expect(response).toEqual({ jobId: "job-improve-1", credits: 1 });
  });

  it("R9 : les deux propositions se lisent ; une proposition absente est introuvable", async () => {
    const { store, read } = setup();
    read.improvements.set("job-1", {
      id: "job-1",
      sections: ["summary"],
      proposals: [proposal, cv],
    });

    const found = await store.dispatch(
      cvsApi.endpoints.getMyCvImprovement.initiate("job-1"),
    );
    const missing = await store.dispatch(
      cvsApi.endpoints.getMyCvImprovement.initiate("job-2"),
    );

    expect(found.data?.proposals).toHaveLength(2);
    expect(missing.error).toMatchObject({ code: "CV_IMPROVEMENT_NOT_FOUND" });
  });
});

describe("Conseils du score (UC-035)", () => {
  const cv: CvDocument = { ...withName("Awa Ngono"), summary: "Comptable." };

  it("les conseils s'affichent tant que le score n'est pas de 100", () => {
    expect(needsAdvice({ value: 80, tips: ["ADD_SKILLS"] })).toBe(true);
    expect(needsAdvice({ value: 100, tips: ["ADD_SKILLS"] })).toBe(false);
    expect(needsAdvice({ value: 80, tips: [] })).toBe(false);
  });

  it("chaque conseil ouvre la section de l'éditeur qui le corrige", () => {
    expect(tipEditorSection("QUANTIFY_ACHIEVEMENT")).toBe("experiences");
    expect(tipEditorSection("ADD_LANGUAGE_LEVEL")).toBe("languages");
    expect(tipEditorSection("other")).toBeNull();
  });

  it("un conseil sur une section déjà écrite propose aussi l'amélioration par l'IA", () => {
    expect(
      scoreAdvice({ value: 60, tips: ["LENGTHEN_SUMMARY", "ADD_SKILLS"] }, cv),
    ).toEqual([
      {
        tip: "LENGTHEN_SUMMARY",
        editSection: "summary",
        improve: { section: "summary", credits: 1 },
      },
      { tip: "ADD_SKILLS", editSection: "skills", improve: null },
    ]);
  });

  it("le solde après achat ne descend pas sous zéro", () => {
    expect(balanceAfter(5, 3)).toBe(2);
    expect(balanceAfter(1, 3)).toBe(0);
    expect(balanceAfter(undefined, 3)).toBeUndefined();
  });
});
