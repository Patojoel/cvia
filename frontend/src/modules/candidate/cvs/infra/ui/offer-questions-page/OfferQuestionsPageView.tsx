import { ChevronLeftIcon } from "lucide-react";
import { useEffect, useRef } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Empty, EmptyHeader, EmptyTitle } from "@/components/ui/empty";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { ANSWER_LEVELS } from "../../../models/OfferComparison";
import {
  useOfferQuestionsPage,
  type OfferQuestionsPageBehavior,
} from "./useOfferQuestionsPage";

/** UC-068 : répondre aux questions de l'offre, une par écran. */
export function OfferQuestionsPageView() {
  const { formatMessage } = useI18n();
  const page = useOfferQuestionsPage();

  // Une nouvelle question se lit depuis le haut.
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [page.step]);

  if (page.isLoading)
    return (
      <section className="flex flex-1 flex-col gap-4">
        <Skeleton className="h-44 w-full rounded-3xl" />
        <Skeleton className="h-64 w-full rounded-3xl" />
      </section>
    );

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (!page.demand)
    return (
      <Empty>
        <EmptyHeader>
          <EmptyTitle>
            {formatMessage({ id: "tailoring.questions.none" })}
          </EmptyTitle>
        </EmptyHeader>
        <Link to={page.offerHref} className={buttonVariants({ size: "lg" })}>
          {formatMessage({ id: "tailoring.questions.back" })}
        </Link>
      </Empty>
    );

  return (
    <section className="flex flex-1 flex-col md:mx-auto md:w-full md:max-w-2xl md:gap-4">
      {page.title && <AppShellHeaderTitle>{page.title}</AppShellHeaderTitle>}
      <Question page={page} label={page.demand.label} />
      <Answers page={page} />
      <AppShellActionBar>
        <Actions page={page} />
      </AppShellActionBar>
    </section>
  );
}

function Question({
  page,
  label,
}: {
  page: OfferQuestionsPageBehavior;
  label: string;
}) {
  const { formatMessage } = useI18n();
  return (
    <header className="-mx-3 -mt-9 flex flex-col gap-3 bg-highlight px-4 pt-10 pb-11 text-highlight-foreground md:m-0 md:rounded-3xl md:p-6">
      <div className="flex items-center gap-3">
        {page.previous && (
          <button
            type="button"
            onClick={page.previous}
            aria-label={formatMessage({ id: "tailoring.questions.previous" })}
            className="-ml-2 flex size-11 shrink-0 items-center justify-center rounded-full outline-none focus-visible:ring-3 focus-visible:ring-highlight-foreground"
          >
            <ChevronLeftIcon className="size-6" aria-hidden="true" />
          </button>
        )}
        <div aria-hidden="true" className="flex flex-1 gap-1.5">
          {Array.from({ length: page.total }, (_, index) => (
            <span
              key={index}
              className={cn(
                "h-2 flex-1 rounded-full bg-highlight-foreground transition-opacity duration-300",
                index > page.step && "opacity-20",
              )}
            />
          ))}
        </div>
        <p className="flex min-h-11 items-center text-[0.9375rem] font-bold tabular-nums">
          {formatMessage({
            id: "tailoring.questions.position",
            values: { step: page.step + 1, total: page.total },
          })}
        </p>
      </div>
      {/* La clé rejoue l'entrée à chaque question. */}
      <div
        key={page.step}
        aria-live="polite"
        className="flex animate-in flex-col gap-2 duration-300 fade-in slide-in-from-right-6 motion-reduce:animate-none"
      >
        <p className="text-[0.9375rem] font-medium">
          {page.company
            ? formatMessage({
                id: "tailoring.questions.asks",
                values: { company: page.company, demand: label },
              })
            : formatMessage({
                id: "tailoring.questions.asksOffer",
                values: { demand: label },
              })}
        </p>
        <h2 className="text-[1.875rem] leading-[1.1] font-extrabold text-balance">
          {page.question ||
            formatMessage({
              id: "tailoring.questions.default",
              values: { demand: label },
            })}
        </h2>
      </div>
    </header>
  );
}

function Answers({ page }: { page: OfferQuestionsPageBehavior }) {
  const { formatMessage } = useI18n();
  const preview = useRef<HTMLDivElement>(null);
  const previewText = page.preview?.text;

  // R4 : la phrase se lit avant de confirmer, même sur un petit écran.
  useEffect(() => {
    if (previewText)
      preview.current?.scrollIntoView({ block: "nearest", behavior: "smooth" });
  }, [previewText, page.place]);

  return (
    <div className="-mx-3 -mt-7 flex flex-1 flex-col gap-2.5 rounded-t-[2rem] bg-card px-4 pt-5 pb-4 md:m-0 md:rounded-3xl md:p-6">
      <div
        role="radiogroup"
        aria-label={formatMessage({ id: "tailoring.questions.level" })}
        className="flex flex-col gap-2.5"
      >
        {ANSWER_LEVELS.map((level) => (
          <button
            key={level}
            type="button"
            role="radio"
            aria-checked={page.level === level}
            onClick={() => page.chooseLevel(level)}
            className="flex min-h-15.5 flex-col justify-center rounded-[1.25rem] bg-secondary px-4 py-2 text-left text-sm outline-none focus-visible:ring-3 focus-visible:ring-ring aria-checked:bg-primary aria-checked:text-primary-foreground"
          >
            <span className="text-lg leading-tight font-semibold">
              {formatMessage({ id: `tailoring.questions.${level}` })}
            </span>
            {formatMessage({ id: `tailoring.questions.${level}Hint` })}
          </button>
        ))}
      </div>

      {page.level !== null && page.level !== "never" && (
        <div className="flex animate-in flex-col gap-2 pt-1.5 duration-200 fade-in motion-reduce:animate-none">
          <p id="where" className="text-[0.9375rem] font-semibold">
            {formatMessage({ id: "tailoring.questions.where" })}
          </p>
          <div
            role="radiogroup"
            aria-labelledby="where"
            className="flex flex-wrap gap-2"
          >
            {[...page.places, ""].map((place) => (
              <button
                key={place}
                type="button"
                role="radio"
                aria-checked={page.place === place}
                onClick={() => page.choosePlace(place)}
                className="min-h-11 max-w-full truncate rounded-full bg-secondary px-4 text-[0.9375rem] font-semibold outline-none focus-visible:ring-3 focus-visible:ring-ring aria-checked:bg-foreground aria-checked:text-background"
              >
                {place ||
                  formatMessage({ id: "tailoring.questions.elsewhere" })}
              </button>
            ))}
          </div>
        </div>
      )}

      {page.preview && (
        <div
          ref={preview}
          role="status"
          className="flex scroll-mb-24 flex-col gap-1 rounded-[1.25rem] border-2 border-highlight px-4 py-3"
        >
          <p className="text-[0.8125rem] text-muted-foreground">
            {page.preview.place
              ? formatMessage({
                  id: "tailoring.questions.willSay",
                  values: { place: page.preview.place },
                })
              : formatMessage({ id: "tailoring.questions.willAddSkill" })}
          </p>
          <p className="font-semibold">{page.preview.text}</p>
        </div>
      )}

      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription className="flex flex-col items-start gap-2">
            {page.errorMessage}
            {page.isOutdated && (
              <Button variant="outline" onClick={page.reload}>
                {formatMessage({ id: "tailoring.questions.reload" })}
              </Button>
            )}
          </AlertDescription>
        </Alert>
      )}
      <p className="mt-auto pt-2 text-center text-sm text-muted-foreground">
        {formatMessage({ id: "tailoring.questions.promise" })}
      </p>
    </div>
  );
}

function Actions({ page }: { page: OfferQuestionsPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Button
      size="lg"
      className="w-full md:w-auto md:px-8"
      disabled={!page.canContinue || page.busy || page.isOutdated}
      onClick={page.next}
    >
      {page.busy && <Spinner />}
      {formatMessage({
        id: !page.isLast
          ? "tailoring.questions.next"
          : page.willTailor
            ? "tailoring.cta.tailor"
            : "tailoring.questions.save",
      })}
      {page.isLast && page.willTailor && (
        <Pill tone="highlight">
          {formatMessage({ id: "cvs.cost", values: { count: page.cost } })}
        </Pill>
      )}
    </Button>
  );
}
