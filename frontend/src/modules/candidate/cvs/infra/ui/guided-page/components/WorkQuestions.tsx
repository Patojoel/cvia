import { PencilIcon, PlusIcon, Trash2Icon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import {
  GraduationIllustration,
  WorkBagIllustration,
} from "@/components/illustrations";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { paperPeriod } from "@/modules/candidate/documents/models/CvPaper";

import { TextField } from "../../cv-editor/fields";
import { AddOwnAnswer } from "../../first-cv/components/AddOwnAnswer";
import { ChoiceChips } from "../../first-cv/components/ChoiceChips";
import { OptionCard } from "../../first-cv/components/OptionCard";
import { PickOrWrite } from "../../first-cv/components/PickOrWrite";
import { QuestionFrame } from "../../first-cv/components/QuestionFrame";
import { YearStepper } from "../../first-cv/components/YearStepper";
import type { FirstCvPageBehavior } from "../useFirstCvPage";

type QuestionProps = { page: FirstCvPageBehavior };

const frameOf = ({ isFirst, isBack }: FirstCvPageBehavior) => ({
  isFirst,
  isBack,
});

export function WorkAnyQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.work.any.title" })}
      hint={formatMessage({ id: "firstCv.work.any.hint" })}
    >
      <OptionCard
        Illustration={WorkBagIllustration}
        title={formatMessage({ id: "firstCv.work.any.yes" })}
        hint={formatMessage({ id: "firstCv.work.any.yesHint" })}
        onClick={page.work.hasWorked}
      />
      <OptionCard
        Illustration={GraduationIllustration}
        title={formatMessage({ id: "firstCv.work.any.no" })}
        hint={formatMessage({ id: "firstCv.work.any.noHint" })}
        onClick={page.work.neverWorked}
      />
    </QuestionFrame>
  );
}

export function WorkJobQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { job, titles, change } = page.work;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.work.job.title" })}
      hint={formatMessage({ id: "firstCv.work.job.hint" })}
    >
      <PickOrWrite
        groupLabel={formatMessage({ id: "firstCv.stage.work" })}
        fieldLabel={formatMessage({ id: "firstCv.work.job.label" })}
        placeholder={formatMessage({ id: "firstCv.work.job.placeholder" })}
        value={job?.title ?? ""}
        choices={titles}
        limit={6}
        onChange={(title) => change({ title })}
      />
      <TextField
        label={formatMessage({ id: "firstCv.work.job.company" })}
        placeholder={formatMessage({
          id: "firstCv.work.job.companyPlaceholder",
        })}
        value={job?.company ?? ""}
        onChange={(company) => change({ company })}
      />
    </QuestionFrame>
  );
}

export function WorkYearsQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { work, thisYear } = page;
  const still = formatMessage({ id: "firstCv.work.years.still" });
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.work.years.title" })}
      hint={formatMessage({ id: "firstCv.work.years.hint" })}
    >
      <YearStepper
        label={formatMessage({ id: "firstCv.work.years.start" })}
        year={work.startYear}
        lastYear={thisYear}
        onChange={(year) => work.setYear("start", year)}
      />
      {!work.isStillThere && (
        <YearStepper
          label={formatMessage({ id: "firstCv.work.years.end" })}
          year={work.endYear}
          firstYear={work.startYear}
          lastYear={thisYear}
          onChange={(year) => work.setYear("end", year)}
        />
      )}
      <ChoiceChips
        label={still}
        choices={[still]}
        chosen={work.isStillThere ? [still] : []}
        onToggle={work.toggleStillThere}
        isList
      />
    </QuestionFrame>
  );
}

export function WorkTasksQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { work } = page;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({ id: "firstCv.work.tasks.title" })}
      hint={formatMessage({ id: "firstCv.work.tasks.hint" })}
    >
      {work.isSearchingTasks && (
        <BlockLoader
          label={formatMessage({
            id: "loading.jobTasks",
            values: { job: work.job?.title ?? "" },
          })}
        />
      )}
      <ChoiceChips
        label={formatMessage({ id: "firstCv.work.tasks.title" })}
        choices={work.tasks}
        chosen={work.job?.missions ?? []}
        onToggle={work.toggleTask}
        isList
      />
      <AddOwnAnswer
        label={formatMessage({ id: "firstCv.work.tasks.other" })}
        placeholder={formatMessage({
          id: "firstCv.work.tasks.otherPlaceholder",
        })}
        onAdd={work.addTask}
      />
    </QuestionFrame>
  );
}

export function WorkRecapQuestion({ page }: QuestionProps) {
  const { formatMessage } = useI18n();
  const { work, isCheck } = page;
  return (
    <QuestionFrame
      {...frameOf(page)}
      title={formatMessage({
        id: isCheck
          ? "firstCv.work.recap.checkTitle"
          : "firstCv.work.recap.title",
      })}
      hint={formatMessage({
        id: isCheck ? "firstCv.fromImport" : "firstCv.work.recap.hint",
      })}
    >
      <ul className="flex flex-col gap-3">
        {work.jobs.map((job, index) => {
          const title =
            job.title || formatMessage({ id: "firstCv.work.recap.untitled" });
          return (
            <li key={index} className="surface flex flex-col gap-2 p-3">
              <div>
                <h3 className="text-base leading-tight">
                  {[title, job.company].filter(Boolean).join(", ")}
                </h3>
                <p className="mt-1 text-sm text-muted-foreground">
                  {[
                    paperPeriod(
                      job.start,
                      job.end,
                      formatMessage({ id: "firstCv.work.recap.present" }),
                    ),
                    formatMessage({
                      id: "firstCv.work.recap.tasks",
                      values: { count: job.missions.length },
                    }),
                  ]
                    .filter(Boolean)
                    .join(", ")}
                </p>
              </div>
              <div className="flex gap-2">
                <Button
                  type="button"
                  variant="secondary"
                  onClick={() => work.fix(index)}
                >
                  <PencilIcon aria-hidden="true" />
                  {formatMessage({ id: "firstCv.work.recap.fix" })}
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  aria-label={formatMessage({
                    id: "firstCv.work.recap.remove",
                    values: { title },
                  })}
                  onClick={() => work.remove(index)}
                >
                  <Trash2Icon aria-hidden="true" />
                </Button>
              </div>
            </li>
          );
        })}
      </ul>
      <Button type="button" variant="outline" size="lg" onClick={work.add}>
        <PlusIcon aria-hidden="true" />
        {formatMessage({ id: "firstCv.work.recap.add" })}
      </Button>
    </QuestionFrame>
  );
}
