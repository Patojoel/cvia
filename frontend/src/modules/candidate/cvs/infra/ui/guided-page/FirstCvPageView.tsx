import { Alert, AlertDescription } from "@/components/ui/alert";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  FirstCvLayout,
  FirstCvSkeleton,
} from "../first-cv/components/FirstCvLayout";
import { StepActions } from "../first-cv/components/StepActions";
import {
  LanguagesQuestion,
  SkillsQuestion,
  StudiesQuestion,
  TemplateQuestion,
} from "./components/AboutYouQuestions";
import {
  WorkAnyQuestion,
  WorkJobQuestion,
  WorkRecapQuestion,
  WorkTasksQuestion,
  WorkYearsQuestion,
} from "./components/WorkQuestions";
import { useFirstCvPage, type FirstCvPageBehavior } from "./useFirstCvPage";

const QUESTIONS = {
  "work.any": WorkAnyQuestion,
  "work.job": WorkJobQuestion,
  "work.years": WorkYearsQuestion,
  "work.tasks": WorkTasksQuestion,
  "work.recap": WorkRecapQuestion,
  "studies.degree": StudiesQuestion,
  "skills.list": SkillsQuestion,
  "languages.list": LanguagesQuestion,
  "layout.template": TemplateQuestion,
} as const;

/** Rien de coché à une étape facultative : le bouton dit qu'on la passe. */
const isEmptyStep = (page: FirstCvPageBehavior): boolean =>
  (page.step === "work.tasks" && page.work.job?.missions.length === 0) ||
  (page.step === "skills.list" && page.skills.chosen.length === 0) ||
  (page.step === "languages.list" && page.languages.known.length === 0);

/** UC-038 : créer son CV, une question par écran, ou vérifier celui qui vient d'être lu. */
export function FirstCvPageView() {
  const { formatMessage } = useI18n();
  const page = useFirstCvPage();

  if (page.isError)
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isLoading || !page.document) return <FirstCvSkeleton />;

  const Question = QUESTIONS[page.step];
  const label = formatMessage({
    id:
      page.step === "layout.template"
        ? "firstCv.layout.finish"
        : page.step === "studies.degree" && !page.studies.education
          ? "firstCv.studies.none"
          : isEmptyStep(page)
            ? "firstCv.skip"
            : page.isCheck && page.step === "work.recap"
              ? "firstCv.confirm"
              : "firstCv.continue",
  });

  return (
    <FirstCvLayout
      title={formatMessage({ id: "firstCv.createTitle" })}
      stages={page.stages}
      stage={page.stage}
      isUnsaved={page.isUnsaved}
      quitHref={page.quitHref}
      paper={
        page.step === "layout.template"
          ? null
          : {
              document: page.document,
              focus: page.paperFocus,
              pending: page.pendingSections,
            }
      }
      actions={
        page.step === "work.any" ? null : (
          <StepActions
            label={label}
            missing={page.missing}
            pending={page.isCreating}
            onContinue={page.next}
            onBack={page.back}
          />
        )
      }
    >
      <Question key={page.step} page={page} />
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}
    </FirstCvLayout>
  );
}
