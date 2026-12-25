import { CoinsIcon, FilePenLineIcon, SearchIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar, AppShellHero } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { WorkBagIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { QueryError } from "@/components/ui/query-error";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { JOB_MAX, TOWN_MAX } from "../../../models/JobSearch";
import { ChoiceCard } from "../components/ChoiceCard";
import {
  useSearchFormPage,
  type SearchFormPageBehavior,
} from "./useSearchFormPage";

const WIDE = "w-full md:w-auto md:px-8";

/** UC-096, écran 8 : avec quel CV, quel métier et où ; le prix est sur le bouton. */
export function SearchFormPageView() {
  const { formatMessage } = useI18n();
  const page = useSearchFormPage();

  if (page.isInitialLoading)
    return (
      <PageLoader label={formatMessage({ id: "loading.jobSearchOptions" })} />
    );

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.isClosed || page.hasNoCv)
    return (
      <section className="surface flex flex-col items-center gap-3 p-4 text-center">
        <WorkBagIllustration />
        <p className="max-w-sm">
          {formatMessage({
            id: page.isClosed
              ? "jobSearches.form.closed"
              : "jobSearches.form.noCv",
          })}
        </p>
        <Link
          to={page.isClosed ? page.newOfferHref : page.createCvHref}
          className={buttonVariants({ size: "lg", className: WIDE })}
        >
          {!page.isClosed && <FilePenLineIcon aria-hidden="true" />}
          {formatMessage({
            id: page.isClosed
              ? "jobSearches.form.pasteOffer"
              : "jobSearches.form.createCv",
          })}
        </Link>
      </section>
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHero overlap />
      <SourceCard page={page} />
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
      <p className="px-1 text-sm text-muted-foreground">
        {formatMessage({ id: "jobSearches.form.privacy" })}
      </p>
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <div className="flex w-full flex-col items-center gap-1 md:items-end">
          {page.missing > 0 ? (
            <>
              <p id="search-hint" className="text-center text-sm">
                {formatMessage({
                  id: "jobSearches.form.missing",
                  values: { count: page.missing },
                })}
              </p>
              <Link
                to={page.creditsHref}
                aria-describedby="search-hint"
                className={buttonVariants({ size: "lg", className: WIDE })}
              >
                <CoinsIcon aria-hidden="true" />
                {formatMessage({ id: "cvs.tailor.topUp" })}
              </Link>
            </>
          ) : (
            <>
              <Button
                size="lg"
                className={WIDE}
                disabled={!page.canSubmit}
                pendingLabel={
                  page.sending && formatMessage({ id: "loading.jobSearchSend" })
                }
                aria-describedby="search-hint"
                onClick={page.submit}
              >
                <SearchIcon aria-hidden="true" />
                {formatMessage({
                  id: "jobSearches.form.submit",
                  values: { cost: page.cost },
                })}
              </Button>
              <p
                id="search-hint"
                className="text-center text-xs text-muted-foreground"
              >
                {formatMessage({ id: "jobSearches.form.refund" })}
              </p>
            </>
          )}
        </div>
      </AppShellActionBar>
    </section>
  );
}

function SourceCard({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();

  return (
    <div className="surface flex flex-col gap-3 p-3 md:p-4">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "jobSearches.form.with" })}
      </h2>
      <Tabs
        value={page.source}
        onValueChange={(value) => page.selectSource(String(value))}
      >
        <TabsList>
          <TabsTrigger value="global">
            {formatMessage({ id: "jobSearches.form.globalCv" })}
          </TabsTrigger>
          <TabsTrigger value="tailored">
            {formatMessage({ id: "jobSearches.form.tailoredCv" })}
          </TabsTrigger>
        </TabsList>
      </Tabs>
      {page.source === "tailored" &&
        (page.tailoredCvs.length > 0 ? (
          <Field>
            <FieldLabel htmlFor={id}>
              {formatMessage({ id: "jobSearches.form.whichCv" })}
            </FieldLabel>
            <NativeSelect
              id={id}
              value={page.tailoredCvId}
              onChange={(event) => page.selectTailoredCv(event.target.value)}
            >
              {page.tailoredCvs.map((cv) => (
                <NativeSelectOption key={cv.id} value={cv.id}>
                  {cv.title}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </Field>
        ) : (
          !page.isLoadingCvs && (
            <p role="status" className="text-sm text-muted-foreground">
              {formatMessage({ id: "jobSearches.form.noTailoredCv" })}
            </p>
          )
        ))}
    </div>
  );
}
