import { BlockLoader, PaperLoader } from "@/components/feedback/Loaders";
import { Progress } from "@/components/ui/progress";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { cn } from "@/shared/lib/utils";

import { TextField } from "../../cv-editor/fields";
import { AddOwnAnswer } from "../../first-cv/components/AddOwnAnswer";
import { ChoiceChips } from "../../first-cv/components/ChoiceChips";
import { QuestionFrame } from "../../first-cv/components/QuestionFrame";
import { YearStepper } from "../../first-cv/components/YearStepper";
import type { FirstCvPageBehavior } from "../useFirstCvPage";

type QuestionProps = { page: FirstCvPageBehavior };

const frameOf = ({ isFirst, isBack }: FirstCvPageBehavior) => ({
  isFirst,
  isBack,
});

export function StudiesQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { studies, isCheck, thisYear } = page;
  const { education } = studies;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.studies.title" })}
      hint={formatMessage({
        id:
          isCheck && education ? "firstCv.fromImport" : "firstCv.studies.hint",
      })}
    >
      {studies.isSearchingDegrees && (
        <BlockLoader label={formatMessage({ id: "loading.jobDegrees" })} />
      )}
      {studies.jobDegrees.length > 0 && (
        <>
          <h3 className="text-[0.9375rem]">
            {formatMessage({
              id: "firstCv.studies.forJob",
              values: { job: studies.job },
            })}
          </h3>
          <ChoiceChips
            label={formatMessage({
              id: "firstCv.studies.forJob",
              values: { job: studies.job },
            })}
            choices={studies.jobDegrees}
            chosen={education ? [education.degree] : []}
            onToggle={studies.choose}
          />
          <h3 className="pt-1 text-[0.9375rem]">
            {formatMessage({ id: "firstCv.studies.all" })}
          </h3>
        </>
      )}
      <ChoiceChips
        label={formatMessage({ id: "firstCv.studies.title" })}
        choices={studies.otherDegrees}
        chosen={education ? [education.degree] : []}
        limit={studies.jobDegrees.length > 0 ? 5 : 12}
        onToggle={studies.choose}
      />
      <AddOwnAnswer
        label={formatMessage({ id: "firstCv.studies.other" })}
        placeholder={formatMessage({ id: "firstCv.studies.otherPlaceholder" })}
        onAdd={studies.write}
      />
      {education && (
        <>
          <TextField
            label={formatMessage({ id: "firstCv.studies.school" })}
            placeholder={formatMessage({
              id: "firstCv.studies.schoolPlaceholder",
            })}
            value={education.school}
            onChange={studies.changeSchool}
          />
          <YearStepper
            label={formatMessage({ id: "firstCv.studies.year" })}
            year={studies.year}
            lastYear={thisYear}
            onChange={studies.setYear}
          />
        </>
      )}
      {studies.others.length > 0 && (
        <p className="text-sm text-muted-foreground">
          {formatMessage({
            id: "firstCv.studies.others",
            values: { list: studies.others.join(", ") },
          })}
        </p>
      )}
    </QuestionFrame>
  );
}

export function SkillsQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { skills } = page;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.skills.title" })}
      hint={
        skills.left > 0
          ? formatMessage({
              id: "firstCv.skills.left",
              values: { count: skills.left },
            })
          : formatMessage({ id: "firstCv.skills.enough" })
      }
    >
      <Progress
        value={((skills.goal - skills.left) / skills.goal) * 100}
        tone={skills.left === 0 ? "success" : "primary"}
        aria-label={formatMessage({ id: "firstCv.skills.progress" })}
      />
      {skills.isSearching && (
        <BlockLoader label={formatMessage({ id: "loading.jobSkills" })} />
      )}
      <ChoiceChips
        label={formatMessage({ id: "firstCv.skills.title" })}
        choices={skills.choices}
        chosen={skills.chosen}
        limit={12}
        onToggle={skills.toggle}
      />
      <AddOwnAnswer
        label={formatMessage({ id: "firstCv.skills.other" })}
        placeholder={formatMessage({ id: "firstCv.skills.otherPlaceholder" })}
        onAdd={skills.add}
      />
    </QuestionFrame>
  );
}

export function LanguagesQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { languages } = page;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.languages.title" })}
      hint={formatMessage({ id: "firstCv.languages.hint" })}
    >
      {languages.rows.map(({ name, level }) => (
        <div
          key={name}
          role="group"
          aria-label={name}
          className="surface flex flex-col gap-2 p-3"
        >
          <p className="flex justify-between gap-2 font-semibold">
            {name}
            {level && !languages.levels.includes(level) && (
              <span className="text-sm font-normal text-muted-foreground">
                {level}
              </span>
            )}
          </p>
          <div className="grid grid-cols-3 gap-1.5">
            {languages.levels.map((option) => (
              <button
                key={option}
                type="button"
                aria-pressed={level === option}
                onClick={() => languages.choose(name, option)}
                className={cn(
                  "min-h-11 rounded-xl px-1 text-sm font-medium outline-none transition-colors focus-visible:ring-3 focus-visible:ring-ring/40",
                  level === option
                    ? "bg-primary text-primary-foreground"
                    : "bg-muted",
                )}
              >
                {option}
              </button>
            ))}
          </div>
        </div>
      ))}
      <AddOwnAnswer
        label={formatMessage({ id: "firstCv.languages.other" })}
        placeholder={formatMessage({
          id: "firstCv.languages.otherPlaceholder",
        })}
        onAdd={languages.add}
      />
    </QuestionFrame>
  );
}

export function TemplateQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { paper, templates, template, choose } = page.layout;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.layout.title" })}
      hint={formatMessage({ id: "firstCv.layout.hint" })}
    >
      <div
        role="group"
        aria-label={formatMessage({ id: "firstCv.layout.title" })}
        className="grid grid-cols-2 gap-3 md:grid-cols-4"
      >
        {!paper.options && <PaperLoader />}
        {paper.options &&
          templates.map((option) => {
            const name = formatMessage({ id: `documents.templates.${option}` });
            const isChosen = option === template;
            return (
              <button
                key={option}
                type="button"
                aria-pressed={isChosen}
                onClick={() => choose(option)}
                className={cn(
                  "surface flex flex-col gap-2 p-2 text-center text-sm font-semibold ring-inset outline-none focus-visible:ring-3 focus-visible:ring-ring/40",
                  isChosen && "ring-3 ring-primary",
                )}
              >
                <CvPaper
                  document={page.document!}
                  options={{ ...paper.options!, template: option }}
                  style={paper.style}
                  photoVersion={paper.photoVersion}
                  label={name}
                  className="rounded-lg"
                />
                {name}
              </button>
            );
          })}
      </div>
    </QuestionFrame>
  );
}
