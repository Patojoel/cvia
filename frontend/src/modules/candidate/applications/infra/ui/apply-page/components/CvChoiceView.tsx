import { CoinsIcon, FilePenLineIcon, FilePlusIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { PageLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar, AppShellHero } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
} from "@/components/ui/empty";
import { Pill } from "@/components/ui/pill";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  scoreTone,
  type TailorLanguage,
} from "../../../../../cvs/models/TailoredCv";
import { CvPapers } from "./CvPapers";
import {
  GLOBAL_CHOICE,
  NEW_CHOICE,
  useCvChoice,
  type CvChoiceBehavior,
} from "./useCvChoice";

const wideAction = "w-full md:w-auto md:px-8";

/** Premier temps : les CV en éventail, et celui qui part. */
export function CvChoiceView({
  offerId,
  offerLanguage,
}: {
  offerId: string;
  offerLanguage: TailorLanguage;
}) {
  const { formatMessage } = useI18n();
  const choice = useCvChoice(offerId, offerLanguage);
  const titleId = useId();

  if (choice.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.cvs" })} />;

  if (choice.hasNoCv)
    return (
      <>
        <Empty className="surface">
          <EmptyHeader>
            <EmptyMedia>
              <TailorCvIllustration />
            </EmptyMedia>
            <EmptyDescription>
              {formatMessage({ id: "applications.choice.noCv" })}
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
        <AppShellActionBar>
          <Link
            to={choice.guidedHref}
            className={buttonVariants({ size: "lg", className: wideAction })}
          >
            <FilePlusIcon aria-hidden="true" />
            {formatMessage({ id: "applications.choice.createCv" })}
          </Link>
        </AppShellActionBar>
      </>
    );

  return (
    <>
      <AppShellHero className="md:rounded-3xl md:bg-header md:p-6 md:text-header-foreground">
        <h2
          id={titleId}
          className="text-[1.75rem] leading-tight font-bold text-inherit"
        >
          {formatMessage({ id: "applications.choice.title" })}
        </h2>
        <CvPapers papers={choice.papers} />
      </AppShellHero>

      <RadioGroup
        aria-labelledby={titleId}
        value={choice.selected}
        onValueChange={(value) => choice.select(String(value))}
        className="gap-2.5 md:grid-cols-2"
      >
        {choice.adapted.map((option) => (
          <Option
            key={option.value}
            value={option.value}
            title={option.title}
            hint={option.hint}
          >
            {option.score === null && (
              <Pill>{formatMessage({ id: "score.soon" })}</Pill>
            )}
            {typeof option.score === "number" && (
              <Pill tone={scoreTone(option.score)}>
                {formatMessage({
                  id: "cvs.score",
                  values: { score: option.score },
                })}
              </Pill>
            )}
          </Option>
        ))}
        {choice.newCost !== null && (
          <Option
            value={NEW_CHOICE}
            title={formatMessage({ id: "applications.choice.adapted" })}
            hint={formatMessage({ id: "applications.choice.adaptedNew" })}
          >
            <Pill tone="highlight">
              {formatMessage({
                id: "cvs.cost",
                values: { count: choice.newCost },
              })}
            </Pill>
          </Option>
        )}
        <Option
          value={GLOBAL_CHOICE}
          title={formatMessage({ id: "applications.choice.global" })}
          hint={formatMessage({ id: "applications.choice.globalHint" })}
        >
          <Pill tone="success">
            {formatMessage({ id: "applications.choice.free" })}
          </Pill>
        </Option>
      </RadioGroup>

      {choice.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{choice.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <ChoiceAction choice={choice} />
      </AppShellActionBar>
    </>
  );
}

function Option({
  value,
  title,
  hint,
  children,
}: {
  value: string;
  title: string;
  hint: string;
  children: React.ReactNode;
}) {
  return (
    <label className="surface flex min-h-18 cursor-pointer items-center gap-3 border-2 border-transparent p-3 has-focus-visible:ring-3 has-focus-visible:ring-ring/40 has-data-checked:border-primary">
      <RadioGroupItem value={value} />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="line-clamp-2 leading-tight font-semibold">
          {title}
        </span>
        <span className="text-[0.8125rem] text-muted-foreground">{hint}</span>
      </span>
      {children}
    </label>
  );
}

/** Le bouton dit ce qui se passe et ce que cela coûte. */
function ChoiceAction({ choice }: { choice: CvChoiceBehavior }) {
  const { formatMessage } = useI18n();
  switch (choice.action) {
    case "topUp":
      return (
        <div className="flex w-full flex-col gap-1 md:items-end">
          <Link
            to={choice.creditsHref}
            className={buttonVariants({ size: "lg", className: wideAction })}
          >
            <CoinsIcon aria-hidden="true" />
            {formatMessage({ id: "applications.choice.topUp" })}
          </Link>
          <p className="text-center text-xs text-muted-foreground">
            {formatMessage({
              id: "applications.choice.notEnough",
              values: { balance: choice.balance ?? 0, cost: choice.cost },
            })}
          </p>
        </div>
      );
    case "adapt":
      return (
        <Button
          pendingLabel={
            choice.isAdapting && formatMessage({ id: "loading.adapt" })
          }
          size="lg"
          className={wideAction}
          disabled={choice.isAdapting}
          onClick={choice.adapt}
        >
          <FilePenLineIcon aria-hidden="true" />
          {formatMessage({ id: "applications.choice.adapt" })}
          <Pill tone="highlight">
            {formatMessage({
              id: "cvs.cost",
              values: { count: choice.cost },
            })}
          </Pill>
        </Button>
      );
    default:
      return (
        <Button size="lg" className={wideAction} onClick={choice.go}>
          {formatMessage({ id: `applications.choice.${choice.action}` })}
        </Button>
      );
  }
}
