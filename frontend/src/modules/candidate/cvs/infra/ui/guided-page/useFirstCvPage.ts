import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import type { CvTemplate } from "@/modules/candidate/documents/models/CvLayout";
import { saveCvLayoutAsync } from "@/modules/candidate/documents/usecases/save-cv-layout/SaveCvLayoutAsync";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  exactOccupation,
  matchingChoices,
  occupationTitles,
  otherDegrees,
  skillChoices,
  taskChoices,
  toggleChoice,
  withChoice,
} from "../../../models/CvChoices";
import type { CvDocument, CvExperience } from "../../../models/CvDocument";
import {
  addExperience,
  chooseDegree,
  chooseLanguageLevel,
  CREATION_STAGES,
  creationStageIndex,
  languageRows,
  missingAnswer,
  nextCreationStep,
  paperFocus,
  pendingSections,
  previousCreationStep,
  removeExperience,
  resumeCreationStep,
  setYear,
  SKILLS_GOAL,
  skillsLeft,
  toggleStillThere,
  updateEducation,
  updateExperience,
  withoutEmptyExperiences,
  withYears,
  yearOf,
  type CreationStep,
} from "../../../models/firstCvFlow";
import { createGlobalCvAsync } from "../../../usecases/create-global-cv/CreateGlobalCvAsync";
import { cvsErrorMessage } from "../cvsErrorMessage";
import { useCvChoices } from "../first-cv/useCvChoices";
import { useCvDraft } from "../first-cv/useCvDraft";
import { useJobChoices } from "../first-cv/useJobChoices";

/**
 * UC-038 et UC-039 : créer son CV en cinq étapes, gratuitement et sans IA.
 * Après un import (`?check=1`), les mêmes étapes déjà remplies, à vérifier ;
 * venu d'une offre (`?offer=`), la fin y ramène.
 */
export function useFirstCvPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const [params] = useSearchParams();
  const offerId = params.get("offer");
  const isCheck = params.get("check") === "1";

  // 2. Lectures
  const draft = useCvDraft();
  const { choices } = useCvChoices();
  const paper = useCvPaperSettings();

  // 3. État local : l'id reste le même tant que la création n'a pas abouti (R6).
  const [cvId] = useState(generateUuid);
  const [thisYear] = useState(() => new Date().getFullYear());
  const [move, setMove] = useState<{
    step: CreationStep;
    isBack: boolean;
  } | null>(null);
  const [workIndex, setWorkIndex] = useState<number | null>(null);
  const [chosenTemplate, setChosenTemplate] = useState<CvTemplate | null>(null);
  const [isCreating, setIsCreating] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const { document } = draft;
  const step =
    move?.step ??
    (draft.loaded
      ? resumeCreationStep(draft.loaded.step, draft.loaded.document)
      : "work.any");
  const jobs = document?.experiences ?? [];
  const index = workIndex ?? jobs.length - 1;
  const experience = jobs[index];
  const education = document?.educations[0];
  const missing = document ? missingAnswer(step, document, experience) : null;
  const template = chosenTemplate ?? paper.options?.template;

  // UC-093 : le métier recherché tout de suite ; un travail, une fois son écran
  // quitté (pas à chaque lettre). La réponse arrive pendant la question des années.
  const headline = document?.identity.headline ?? "";
  const workTitles = jobs
    .filter((_, at) => step !== "work.job" || at !== index)
    .map((job) => job.title);
  const jobChoices = useJobChoices([headline, ...workTitles]);
  const isSearching = (title: string) =>
    jobChoices.isLoading(title) && !exactOccupation(choices, title);
  const jobDegrees = jobChoices.for(headline)?.degrees ?? [];

  const levels = [
    formatMessage({ id: "firstCv.languages.basic" }),
    formatMessage({ id: "firstCv.languages.good" }),
    formatMessage({ id: "firstCv.languages.veryGood" }),
  ];

  // 5. Actions
  const goTo = (target: CreationStep, next: CvDocument, isBack = false) => {
    setError(null);
    draft.setDocument(next);
    setMove({ step: target, isBack });
    void draft.save(next, target);
  };
  const change = (next: CvDocument) => draft.setDocument(next);
  const changeWork = (next: Partial<CvExperience>) => {
    if (document) change(updateExperience(document, index, next));
  };
  const openWork = (at: number, next: CvDocument) => {
    setWorkIndex(at);
    goTo("work.job", next);
  };

  const finish = async () => {
    if (!document) return;
    setIsCreating(true);
    setError(null);
    // Sans quoi un brouillon en route renaîtrait après la création.
    await draft.whenSaved();
    const result = await dispatch(createGlobalCvAsync({ id: cvId, document }));
    const isThere =
      createGlobalCvAsync.fulfilled.match(result) ||
      result.payload?.code === "GLOBAL_CV_EXISTS";
    if (!isThere) {
      setIsCreating(false);
      setError(result.payload ?? { kind: "unknown" });
      return;
    }
    // Le CV est créé : un modèle non mémorisé se choisit encore plus tard.
    if (template && paper.options)
      await dispatch(
        saveCvLayoutAsync({
          template,
          format: paper.options.format,
          showPhoto: paper.options.showPhoto,
        }),
      );
    void navigate(
      offerId
        ? candidatePaths.cvReadyForOffer(offerId)
        : candidatePaths.cvReady,
      { replace: true },
    );
  };

  const next = () => {
    if (!document) return;
    if (step === "layout.template") {
      void finish();
      return;
    }
    const target = nextCreationStep(step);
    if (!target) return;
    goTo(
      target,
      target === "work.years" && experience
        ? updateExperience(document, index, withYears(experience, thisYear))
        : document,
    );
  };

  const previous = document ? previousCreationStep(step, document) : null;
  const leavesWork = previous === "work.any" || previous === "work.recap";

  // 7. Contrat rendu à la vue
  return {
    isLoading: !document && !draft.isError,
    isError: draft.isError,
    loadError: draft.error,
    isRetrying: draft.isRetrying,
    retry: draft.retry,
    isUnsaved: draft.isUnsaved,
    document,
    step,
    isCheck,
    isFirst: move === null,
    isBack: move?.isBack ?? false,
    stages: CREATION_STAGES,
    stage: creationStageIndex(step),
    paperFocus: paperFocus(step),
    pendingSections: pendingSections(step),
    missing: missing
      ? formatMessage({ id: `firstCv.missing.${missing}` })
      : null,
    isCreating,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    retryAction: error && canRetry(error) ? () => void finish() : undefined,
    next,
    back:
      previous && document
        ? () =>
            goTo(
              previous,
              leavesWork ? withoutEmptyExperiences(document) : document,
              true,
            )
        : undefined,

    work: {
      jobs,
      hasWorked: () => {
        if (!document) return;
        const added = addExperience(document);
        openWork(added.experiences.length - 1, added);
      },
      neverWorked: () =>
        document && goTo("studies.degree", { ...document, experiences: [] }),
      add: () => {
        if (!document) return;
        const added = addExperience(document);
        openWork(added.experiences.length - 1, added);
      },
      fix: (at: number) => document && openWork(at, document),
      remove: (at: number) => {
        if (!document) return;
        const next = removeExperience(document, at);
        if (next.experiences.length === 0) goTo("work.any", next, true);
        else change(next);
      },
      job: experience,
      titles: matchingChoices(
        occupationTitles(choices),
        experience?.title ?? "",
      ),
      change: changeWork,
      isStillThere: !!experience && !experience.end,
      toggleStillThere: () =>
        experience && changeWork(toggleStillThere(experience, thisYear)),
      startYear: yearOf(experience?.start ?? "", thisYear),
      endYear: yearOf(experience?.end ?? "", thisYear),
      setYear: (field: "start" | "end", year: number) =>
        experience && changeWork(setYear(experience, field, year, thisYear)),
      tasks: experience
        ? taskChoices(
            choices,
            experience.title,
            experience.missions,
            jobChoices.for(experience.title),
          )
        : [],
      /** L'assistant cherche les tâches de ce métier. */
      isSearchingTasks: !!experience && isSearching(experience.title),
      toggleTask: (task: string) =>
        experience &&
        changeWork({ missions: toggleChoice(experience.missions, task) }),
      addTask: (task: string) =>
        experience &&
        changeWork({ missions: withChoice(experience.missions, task) }),
    },
    thisYear,

    studies: {
      education,
      others: document?.educations.slice(1).map((e) => e.degree) ?? [],
      job: headline,
      jobDegrees,
      isSearchingDegrees: jobChoices.isLoading(headline),
      otherDegrees: otherDegrees(choices, jobDegrees, education?.degree),
      choose: (degree: string) =>
        document && change(chooseDegree(document, degree, thisYear)),
      /** Un diplôme qui n'est pas dans la liste ; écrit deux fois, il reste. */
      write: (degree: string) =>
        document &&
        education?.degree !== degree &&
        change(chooseDegree(document, degree, thisYear)),
      changeSchool: (school: string) =>
        document && change(updateEducation(document, { school })),
      year: yearOf(education?.year ?? "", thisYear),
      setYear: (year: number) =>
        document && change(updateEducation(document, { year: `${year}` })),
    },

    skills: {
      chosen: document?.skills ?? [],
      choices: document
        ? skillChoices(
            choices,
            [...jobs.map((job) => job.title), headline],
            document.skills,
            jobChoices.for,
          )
        : [],
      isSearching: [headline, ...workTitles].some(isSearching),
      left: document ? skillsLeft(document) : SKILLS_GOAL,
      goal: SKILLS_GOAL,
      toggle: (skill: string) =>
        document &&
        change({ ...document, skills: toggleChoice(document.skills, skill) }),
      add: (skill: string) =>
        document &&
        change({ ...document, skills: withChoice(document.skills, skill) }),
    },

    languages: {
      known: document?.languages ?? [],
      rows: languageRows(
        choices.languages.length > 0
          ? choices.languages
          : [
              formatMessage({ id: "firstCv.languages.french" }),
              formatMessage({ id: "firstCv.languages.english" }),
            ],
        document?.languages ?? [],
      ),
      levels,
      add: (name: string) =>
        document &&
        !document.languages.some((l) => l.name === name) &&
        change(chooseLanguageLevel(document, name, levels[1] ?? "")),
      choose: (name: string, level: string) =>
        document && change(chooseLanguageLevel(document, name, level)),
    },

    layout: {
      paper,
      templates: paper.layout?.templates ?? [],
      template,
      choose: setChosenTemplate,
    },
  };
}

export type FirstCvPageBehavior = ReturnType<typeof useFirstCvPage>;
