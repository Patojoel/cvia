import { BellIcon } from "lucide-react";
import { useId } from "react";
import { Link, useParams } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { DailyAlertIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { QueryError } from "@/components/ui/query-error";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { ChoiceCard } from "@/modules/candidate/job-searches/infra/ui/components/ChoiceCard";
import {
  JOB_MAX,
  TOWN_MAX,
} from "@/modules/candidate/job-searches/models/JobSearch";

import { useAlertFormPage } from "./useAlertFormPage";

const WIDE = "w-full md:w-auto md:px-8";

export function AlertFormPageView() {
  const { alertId } = useParams();
  // Une autre alerte repart d'un formulaire neuf.
  return <AlertForm key={alertId ?? "new"} />;
}

/** UC-103 : le métier, la ville, le contrat et la proximité ; gratuit. */
function AlertForm() {
  const { formatMessage } = useI18n();
  const page = useAlertFormPage();
  const ids = { contract: useId(), level: useId(), hint: useId() };

  if (page.isInitialLoading)
    return <PageLoader label={formatMessage({ id: "loading.alertForm" })} />;

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.blocked)
    return (
      <section className="surface flex flex-col items-center gap-3 p-4 text-center">
        <DailyAlertIllustration />
        <p className="max-w-sm">
          {formatMessage({
            id:
              page.blocked === "noCv"
                ? "alerts.noCv"
                : page.blocked === "full"
                  ? "alerts.mine.full"
                  : "alerts.errors.JOB_ALERT_NOT_FOUND",
            values: { max: page.maxAlerts },
          })}
        </p>
        <Link
          to={page.blocked === "noCv" ? page.createCvHref : page.alertsHref}
          className={buttonVariants({ size: "lg", className: WIDE })}
        >
          {formatMessage({
            id:
              page.blocked === "noCv"
                ? "jobSearches.form.createCv"
                : "alerts.form.back",
          })}
        </Link>
      </section>
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <ChoiceCard
        title={formatMessage({ id: "jobSearches.form.job" })}
        choices={page.jobs}
        chosen={page.chosenJobs}
        onPick={page.pickJob}
        label={formatMessage({ id: "jobSearches.form.otherJob" })}
        placeholder={formatMessage({ id: "jobSearches.form.jobExample" })}
        value={page.writtenJob}
        onChange={page.setWrittenJob}
        maxLength={JOB_MAX}
      />
      <ChoiceCard
        title={formatMessage({ id: "jobSearches.form.where" })}
        choices={page.townChoices}
        chosen={page.chosenTowns}
        onPick={page.pickTown}
        label={formatMessage({ id: "jobSearches.form.otherTown" })}
        placeholder={formatMessage({ id: "jobSearches.form.townExample" })}
        value={page.writtenTown}
        onChange={page.setWrittenTown}
        maxLength={TOWN_MAX}
      />
      <div className="surface flex flex-col gap-3 p-3 md:p-4">
        <Field>
          <FieldLabel htmlFor={ids.contract}>
            {formatMessage({ id: "alerts.form.contract" })}
          </FieldLabel>
          <NativeSelect
            id={ids.contract}
            value={page.contractType}
            onChange={(event) => page.selectContract(event.target.value)}
          >
            {page.contracts.map((contract) => (
              <NativeSelectOption key={contract} value={contract}>
                {formatMessage({
                  id: `alerts.contracts.${contract || "any"}`,
                })}
              </NativeSelectOption>
            ))}
          </NativeSelect>
        </Field>
      </div>
      <div className="surface flex flex-col gap-2 p-3 md:p-4">
        <h2 id={ids.level} className="text-base font-semibold">
          {formatMessage({ id: "alerts.form.level" })}
        </h2>
        <RadioGroup
          aria-labelledby={ids.level}
          aria-describedby={ids.hint}
          value={page.minLevel}
          onValueChange={page.selectLevel}
        >
          {page.levels.map((level) => (
            <label key={level} className="flex min-h-11 items-center gap-3">
              <RadioGroupItem value={level} />
              <span>
                {formatMessage({ id: `alerts.form.levels.${level}` })}
              </span>
            </label>
          ))}
        </RadioGroup>
        <p id={ids.hint} className="text-sm text-muted-foreground">
          {formatMessage({ id: "alerts.form.levelHint" })}
        </p>
      </div>
      <p className="px-1 text-sm text-muted-foreground">
        {formatMessage({ id: "jobSearches.form.privacy" })}
      </p>
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <Button
          size="lg"
          className={WIDE}
          disabled={!page.canSubmit}
          pendingLabel={
            page.sending && formatMessage({ id: "loading.alertSave" })
          }
          onClick={page.submit}
        >
          <BellIcon aria-hidden="true" />
          {formatMessage({
            id: page.isEditing ? "alerts.form.save" : "alerts.form.create",
          })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
