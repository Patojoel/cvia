import { Link } from "react-router-dom";

import { AppShellActionBar, AppShellHero } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Empty, EmptyHeader, EmptyTitle } from "@/components/ui/empty";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { cn } from "@/shared/lib/utils";

import { CHANGE_GROUPS } from "../../../models/Tailoring";
import {
  useTailoringChangesPage,
  type ChangeLine,
} from "./useTailoringChangesPage";

/** UC-069 R10, R11 : relire chaque changement et garder l'ancien texte si on préfère. */
export function TailoringChangesPageView() {
  const { formatMessage } = useI18n();
  const page = useTailoringChangesPage();

  if (page.isLoading)
    return (
      <section className="flex flex-1 flex-col gap-3">
        <Skeleton className="h-11 w-full rounded-full" />
        <Skeleton className="h-36 w-full rounded-2xl" />
        <Skeleton className="h-36 w-full rounded-2xl" />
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

  if (page.isEmpty)
    return (
      <Empty>
        <EmptyHeader>
          <EmptyTitle>
            {formatMessage({ id: "tailoring.changes.empty" })}
          </EmptyTitle>
        </EmptyHeader>
        <Link to={page.cvHref} className={buttonVariants({ size: "lg" })}>
          {formatMessage({ id: "tailoring.live.see" })}
        </Link>
      </Empty>
    );

  const { paper } = page;
  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHero>
        <Tabs
          value={page.group}
          onValueChange={(value) => page.selectGroup(String(value))}
        >
          <TabsList
            aria-label={formatMessage({ id: "tailoring.changes.title" })}
            className="max-md:bg-header-muted"
          >
            {CHANGE_GROUPS.map((group) => (
              <TabsTrigger
                key={group}
                value={group}
                className="px-1 max-md:font-semibold max-md:text-header-foreground max-md:data-active:text-foreground"
              >
                {formatMessage({ id: `tailoring.tab.${group}` })}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>
      </AppShellHero>

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 md:items-start">
        <div className="rounded-3xl bg-secondary p-6 max-md:hidden">
          {paper.document && paper.options ? (
            <CvPaper
              document={paper.document}
              options={paper.options}
              style={paper.style}
              photoVersion={paper.photoVersion}
              label={formatMessage({ id: "cvs.tailored.previewLabel" })}
            />
          ) : (
            <Skeleton className="aspect-[595/842] w-full" />
          )}
        </div>

        <div className="flex min-w-0 flex-col gap-2.5">
          {page.blocks.length === 0 && (
            <p className="surface p-4 text-sm text-muted-foreground">
              {formatMessage({ id: "tailoring.changes.none" })}
            </p>
          )}
          {page.blocks.map((block) => (
            <div key={block.entry} className="flex flex-col gap-2.5">
              {block.place && (
                <h2 className="px-0.5 pt-1 text-base">{block.place}</h2>
              )}
              {block.lines.map((line) => (
                <ChangeCard key={line.key} line={line} />
              ))}
            </div>
          ))}
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
        </div>
      </div>

      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={page.saving}
          onClick={page.save}
        >
          {page.saving && <Spinner />}
          {page.keptCount === 0
            ? formatMessage({ id: "tailoring.changes.ok" })
            : formatMessage({
                id: "tailoring.changes.save",
                values: { count: page.keptCount },
              })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}

function ChangeCard({ line }: { line: ChangeLine }) {
  const { formatMessage } = useI18n();
  const { change, isRefused } = line;
  const before = change.before.filter(Boolean).join(", ");
  const isAdded = change.section === "mission" && before === "";
  const now = isRefused
    ? before ||
      formatMessage({
        id: isAdded ? "tailoring.changes.removed" : "tailoring.changes.emptied",
      })
    : change.after.join(", ");

  return (
    <article
      aria-label={formatMessage({
        id: `tailoring.changes.section.${change.section}`,
      })}
      className="surface flex flex-col gap-2 p-3.5"
    >
      <p
        className={cn(
          "text-sm text-muted-foreground",
          !isRefused && before && "line-through",
        )}
      >
        {isRefused
          ? formatMessage({ id: "tailoring.changes.youKeep" })
          : before ||
            formatMessage({
              id: isAdded
                ? "tailoring.changes.wasAbsent"
                : "tailoring.changes.wasEmpty",
            })}
      </p>
      <p
        className={cn(
          "font-semibold",
          change.section === "summary" ? "text-[0.9375rem]" : "text-lg",
          "leading-snug",
        )}
      >
        <span
          className={cn(
            "rounded-sm box-decoration-clone px-1",
            isRefused ? "bg-muted" : "bg-highlight text-highlight-foreground",
          )}
        >
          {now}
        </span>
      </p>
      <div className="flex items-center justify-between gap-3">
        <p className="min-w-0 text-[0.8125rem] text-muted-foreground">
          <Reason line={line} />
        </p>
        <Button
          variant="secondary"
          aria-pressed={isRefused}
          onClick={line.toggle}
        >
          {formatMessage({
            id: isRefused
              ? "tailoring.changes.restore"
              : isAdded
                ? "tailoring.changes.remove"
                : "tailoring.changes.keep",
          })}
        </Button>
      </div>
    </article>
  );
}

function Reason({ line }: { line: ChangeLine }) {
  const { formatMessage } = useI18n();
  const { reason } = line;
  if (reason.kind === "demand")
    return formatMessage({
      id: "tailoring.changes.reason.demand",
      values: { demand: reason.demand },
    });
  if (reason.kind === "answer")
    return formatMessage({
      id:
        reason.level === "often"
          ? "tailoring.changes.reason.often"
          : "tailoring.changes.reason.some",
    });
  return formatMessage({ id: `tailoring.changes.reason.${reason.kind}` });
}
