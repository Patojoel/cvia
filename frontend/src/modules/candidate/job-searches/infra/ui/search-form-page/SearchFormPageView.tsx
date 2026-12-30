import {
  CalendarDaysIcon,
  ChevronDownIcon,
  FilePenLineIcon,
  FileTextIcon,
  HouseIcon,
  MapIcon,
  MapPinIcon,
  SearchIcon,
} from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { AppShellActionBar, AppShellHero } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { WorkBagIllustration } from "@/components/illustrations";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@/components/ui/collapsible";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { SelectOptions } from "@/components/ui/select";
import { QueryError } from "@/components/ui/query-error";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Switch } from "@/components/ui/switch";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";
import { ChoiceChips } from "@/modules/candidate/cvs/infra/ui/first-cv/components/ChoiceChips";

import { JOB_MAX } from "../../../models/JobSearch";
import { SearchableList } from "../components/SearchableList";
import { CityPicker } from "./components/CityPicker";
import { PeriodPicker } from "./components/PeriodPicker";
import { PickerRow } from "./components/PickerRow";
import {
  useSearchFormPage,
  type SearchFormPageBehavior,
} from "./useSearchFormPage";

const WIDE = "w-full md:w-auto md:px-8";

/** UC-112 : métier, lieu, période et nombre d'offres ; le prix est sur le bouton. */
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
      <div className="surface flex flex-col divide-y">
        <JobRow page={page} />
        <PlaceRows page={page} />
        <PickerRow
          icon={CalendarDaysIcon}
          label={formatMessage({ id: "jobSearches.period.title" })}
          title={formatMessage({ id: "jobSearches.period.title" })}
          value={page.period.value}
          open={page.period.isOpen}
          onOpenChange={page.period.setOpen}
        >
          <PeriodPicker period={page.period} />
        </PickerRow>
        <SourceRow page={page} />
      </div>
      <OffersChoice page={page} />
      <p className="px-1 text-sm text-muted-foreground">
        {formatMessage({ id: "jobSearches.form.privacy" })}
      </p>
      <ActionError message={page.errorMessage} onRetry={page.retrySubmit} />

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
              <TopUpAction className={WIDE} aria-describedby="search-hint" />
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
                {formatMessage({ id: "jobSearches.form.submit" })}
                <CreditPrice cost={page.cost} />
              </Button>
              <p
                id="search-hint"
                className="text-center text-xs text-muted-foreground"
              >
                {formatMessage({ id: "jobSearches.form.payFound" })}
              </p>
            </>
          )}
        </div>
      </AppShellActionBar>
    </section>
  );
}

function JobRow({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();

  return (
    <div className="flex flex-col gap-3 p-3 md:p-4">
      <Field>
        <FieldLabel htmlFor={id}>
          {formatMessage({ id: "jobSearches.form.job" })}
        </FieldLabel>
        <Input
          id={id}
          value={page.job}
          maxLength={JOB_MAX}
          autoComplete="off"
          placeholder={formatMessage({ id: "jobSearches.form.jobExample" })}
          onChange={(event) => page.writeJob(event.target.value)}
        />
      </Field>
      <ChoiceChips
        label={formatMessage({ id: "jobSearches.form.cvJobs" })}
        choices={page.otherJobs}
        chosen={[]}
        onToggle={page.writeJob}
      />
    </div>
  );
}

function PlaceRows({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const ids = { remote: useId(), hint: useId() };
  const { place } = page;

  return (
    <>
      <PickerRow
        icon={MapIcon}
        label={formatMessage({ id: "jobSearches.form.country" })}
        title={formatMessage({ id: "jobSearches.form.country" })}
        value={place.countryLabel}
        open={place.isCountryOpen}
        onOpenChange={place.setCountryOpen}
      >
        <SearchableList
          searchLabel={formatMessage({ id: "jobSearches.form.searchCountry" })}
          emptyText={formatMessage({ id: "jobSearches.form.noCountryFound" })}
          groups={place.countryGroups}
          value={place.countryValue}
          onPick={place.pickCountry}
        />
      </PickerRow>
      {place.hasTown && (
        <PickerRow
          icon={MapPinIcon}
          label={formatMessage({ id: "jobSearches.form.town" })}
          title={formatMessage({ id: "jobSearches.form.town" })}
          value={place.townLabel}
          open={place.isTownOpen}
          onOpenChange={place.setTownOpen}
        >
          <CityPicker place={place} />
        </PickerRow>
      )}
      <div className="flex min-h-14 items-center gap-3 px-3 py-2 md:px-4">
        <HouseIcon
          className="size-5 shrink-0 text-primary"
          aria-hidden="true"
        />
        <span className="flex min-w-0 flex-1 flex-col">
          <label htmlFor={ids.remote} className="font-semibold">
            {formatMessage({ id: "jobSearches.form.remote" })}
          </label>
          <span id={ids.hint} className="text-xs text-muted-foreground">
            {formatMessage({ id: "jobSearches.form.remoteHint" })}
          </span>
        </span>
        <Switch
          id={ids.remote}
          aria-describedby={ids.hint}
          checked={place.isRemote}
          onCheckedChange={place.setRemote}
        />
      </div>
    </>
  );
}

/** Le CV de départ : secondaire, replié. */
function SourceRow({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();

  return (
    <Collapsible defaultOpen={page.isSourceOpenAtStart}>
      <CollapsibleTrigger className="group flex min-h-14 w-full items-center gap-3 px-3 py-2 text-left outline-none focus-visible:bg-muted md:px-4">
        <FileTextIcon
          className="size-5 shrink-0 text-primary"
          aria-hidden="true"
        />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="text-xs text-muted-foreground">
            {formatMessage({ id: "jobSearches.form.with" })}
          </span>
          <span className="text-base font-semibold">{page.sourceLabel}</span>
        </span>
        <ChevronDownIcon
          className="size-5 shrink-0 group-data-panel-open:rotate-180"
          aria-hidden="true"
        />
      </CollapsibleTrigger>
      <CollapsibleContent className="flex flex-col gap-3 px-3 pb-3 md:px-4">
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
              <SelectOptions
                id={id}
                value={page.tailoredCvId}
                onChange={page.selectTailoredCv}
                options={page.tailoredCvs.map((cv) => ({
                  value: cv.id,
                  label: cv.title,
                }))}
              />
            </Field>
          ) : (
            !page.isLoadingCvs && (
              <p role="status" className="text-sm text-muted-foreground">
                {formatMessage({ id: "jobSearches.form.noTailoredCv" })}
              </p>
            )
          ))}
      </CollapsibleContent>
    </Collapsible>
  );
}

/** R1 : combien d'offres, avec le prix écrit à côté. */
function OffersChoice({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const titleId = useId();

  return (
    <div className="surface flex flex-col gap-2 p-3 md:p-4">
      <h2 id={titleId} className="text-base font-semibold">
        {formatMessage({ id: "jobSearches.form.howMany" })}
      </h2>
      <RadioGroup
        aria-labelledby={titleId}
        value={page.offers}
        onValueChange={(value) => page.place.setOffers(Number(value))}
        className="grid grid-cols-2 gap-2"
      >
        {page.prices.map((price) => (
          <label
            key={price.offers}
            className="flex min-h-18 cursor-pointer flex-col items-start justify-center gap-1.5 rounded-xl border-[1.5px] border-input px-2.5 py-2 *:data-[slot=pill]:max-w-full *:data-[slot=pill]:py-1.5 *:data-[slot=pill]:leading-tight *:data-[slot=pill]:whitespace-normal has-data-checked:border-primary has-data-checked:bg-secondary"
          >
            <span className="flex items-center gap-2 font-semibold">
              <RadioGroupItem value={price.offers} />
              {formatMessage({
                id: "jobSearches.form.offers",
                values: { count: price.offers },
              })}
            </span>
            <CreditPrice cost={price.credits} />
          </label>
        ))}
      </RadioGroup>
    </div>
  );
}
