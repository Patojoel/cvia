import { PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellHero } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { SendApplicationIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { ApplicationStage } from "../../../models/Application";
import { DateBlock } from "../components/DateBlock";
import { StageBar } from "../components/StageBar";
import {
  useApplicationsPage,
  type ApplicationsPageBehavior,
} from "./useApplicationsPage";

const focusClassName =
  "outline-none focus-visible:ring-3 focus-visible:ring-ring/50";

/** UC-091 : mes candidatures, de l'entretien à venir à la réponse reçue. */
export function ApplicationsPageView() {
  const page = useApplicationsPage();

  if (page.isLoading)
    return (
      <section className="flex flex-col gap-3">
        <Skeleton className="h-28 rounded-2xl" />
        <Skeleton className="h-24 rounded-2xl" />
        <Skeleton className="h-24 rounded-2xl" />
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
  if (page.isEmpty) return <NoApplication href={page.newOfferHref} />;

  return (
    <Busy busy={page.isBusy} className="flex flex-col gap-3 md:gap-4">
      <MonthHero page={page} />
      {page.interviews.length > 0 && (
        <ul className="grid gap-3 md:grid-cols-2">
          {page.interviews.map((interview) => (
            <li key={interview.id}>
              <InterviewCard interview={interview} />
            </li>
          ))}
        </ul>
      )}
      <ToSend items={page.toSend} />
      <Sent items={page.sent} />
    </Busy>
  );
}

/** Le chiffre du mois, en très grand : l'effort fourni se voit. */
function MonthHero({ page }: { page: ApplicationsPageBehavior }) {
  const { formatMessage, formatNumber } = useI18n();
  return (
    <AppShellHero
      overlap={page.interviews.length > 0}
      className="md:rounded-3xl md:bg-header md:px-6 md:py-5 md:text-header-foreground"
    >
      <p className="flex items-end gap-3.5">
        <span className="text-[5.5rem] leading-[0.8] font-extrabold tracking-tighter text-highlight tabular-nums">
          {formatNumber(page.sentThisMonth)}
        </span>
        <span className="flex flex-col pb-0.5 text-lg leading-tight font-semibold">
          <span>
            {formatMessage({
              id: "applications.list.sentThisMonth",
              values: { count: page.sentThisMonth },
            })}
          </span>
          {page.interviewCount > 0 && (
            <span>
              {formatMessage({
                id: "applications.list.interviews",
                values: { count: page.interviewCount },
              })}
            </span>
          )}
        </span>
      </p>
    </AppShellHero>
  );
}

function InterviewCard({
  interview,
}: {
  interview: ApplicationsPageBehavior["interviews"][number];
}) {
  const { formatMessage } = useI18n();
  return (
    <Link
      to={interview.href}
      className={cn(
        "flex items-center gap-3.5 rounded-3xl bg-highlight p-3.5 text-highlight-foreground",
        focusClassName,
      )}
    >
      <DateBlock
        date={interview.date}
        className="bg-highlight-foreground text-white"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-lg leading-tight font-bold">
          {formatMessage({
            id: "applications.list.interviewAt",
            values: { time: interview.time },
          })}
        </span>
        <span className="line-clamp-2 leading-snug font-medium">
          {interview.title}
        </span>
        {interview.company && (
          <span className="truncate text-sm">{interview.company}</span>
        )}
      </span>
    </Link>
  );
}

function ToSend({ items }: { items: ApplicationsPageBehavior["toSend"] }) {
  const { formatMessage } = useI18n();
  if (items.length === 0) return null;
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "applications.list.toSend" })}
      </h2>
      <ul className="grid gap-2.5 md:grid-cols-2">
        {items.map((item) => (
          <li
            key={item.id}
            className="surface flex items-center gap-3 px-3.5 py-3"
          >
            <span className="flex min-w-0 flex-1 flex-col">
              <span className="line-clamp-2 text-[1.0625rem] leading-tight font-semibold">
                {item.title}
              </span>
              {item.company && (
                <span className="truncate text-sm text-muted-foreground">
                  {item.company}
                </span>
              )}
              <span
                className={cn(
                  "text-sm",
                  item.deadline?.isPressing
                    ? "font-semibold text-destructive"
                    : "text-muted-foreground",
                )}
              >
                {item.deadline?.text ??
                  formatMessage({ id: "applications.list.cvReady" })}
              </span>
            </span>
            <Link
              to={item.href}
              className={buttonVariants({ className: "font-semibold" })}
            >
              {formatMessage({ id: "applications.list.send" })}
              <span className="sr-only">, {item.title}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}

const stageTone: Record<ApplicationStage, "info" | "neutral" | "success"> = {
  sent: "info",
  interview: "info",
  refused: "neutral",
  accepted: "success",
};

function Sent({ items }: { items: ApplicationsPageBehavior["sent"] }) {
  const { formatMessage } = useI18n();
  if (items.length === 0) return null;
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "applications.list.sent" })}
      </h2>
      <ul className="grid gap-2.5 md:grid-cols-2">
        {items.map((item) => (
          <li
            key={item.id}
            className="surface relative flex items-center gap-3 px-3.5 py-3 has-[a:hover]:bg-muted/60"
          >
            <span className="flex min-w-0 flex-1 flex-col gap-2.5">
              <span className="flex items-start gap-2">
                <span className="flex min-w-0 flex-1 flex-col">
                  <Link
                    to={item.href}
                    className="line-clamp-2 rounded-sm text-[1.0625rem] leading-tight font-semibold outline-none after:absolute after:inset-0 after:rounded-[1.125rem] focus-visible:after:ring-3 focus-visible:after:ring-ring/50"
                  >
                    {item.title}
                  </Link>
                  <span className="text-sm text-muted-foreground">
                    {item.line}
                  </span>
                </span>
                {item.stage !== "sent" && (
                  <Pill tone={stageTone[item.stage]}>
                    {formatMessage({ id: `applications.stage.${item.stage}` })}
                  </Pill>
                )}
              </span>
              {!item.followUpHref && <StageBar stage={item.stage} />}
            </span>
            {item.followUpHref && (
              <Link
                to={item.followUpHref}
                className={cn(
                  "relative inline-flex min-h-11 shrink-0 items-center rounded-full bg-highlight px-4 text-sm font-bold text-highlight-foreground",
                  focusClassName,
                )}
              >
                {formatMessage({ id: "applications.list.followUp" })}
                <span className="sr-only">, {item.title}</span>
              </Link>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}

function NoApplication({ href }: { href: string }) {
  const { formatMessage } = useI18n();
  return (
    <Empty className="surface px-4 py-8">
      <EmptyHeader>
        <EmptyMedia>
          <SendApplicationIllustration />
        </EmptyMedia>
        <EmptyTitle>
          {formatMessage({ id: "applications.list.emptyTitle" })}
        </EmptyTitle>
        <EmptyDescription>
          {formatMessage({ id: "applications.list.emptyText" })}
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link
          to={href}
          className={buttonVariants({ size: "lg", className: "w-full" })}
        >
          <PlusIcon aria-hidden="true" />
          {formatMessage({ id: "applications.list.emptyAction" })}
        </Link>
      </EmptyContent>
    </Empty>
  );
}
