import { ChevronRightIcon, ImagesIcon, PlusIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { WorkBagIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { ShareLinkView } from "../../../../sharing/infra/ui/share-link/ShareLinkView";
import {
  PORTFOLIO_LIMITS,
  PORTFOLIO_TEMPLATES,
} from "../../../models/Portfolio";
import {
  usePortfolioPage,
  type PortfolioPageBehavior,
} from "./usePortfolioPage";

type Props = { page: PortfolioPageBehavior };

/** E23, UC-101 : le portfolio, ses projets et son lien public. */
export function PortfolioPageView() {
  const { formatMessage } = useI18n();
  const page = usePortfolioPage();
  const reasonId = useId();

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.portfolio" })} />;
  if (page.isError || !page.portfolio)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  const count = page.portfolio.projects.length;
  const reason = page.needsCv
    ? "portfolio.needCv"
    : count === 0
      ? "portfolio.share.needProject"
      : null;

  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <div className="surface flex flex-col gap-1 p-3">
        <h2 className="text-lg font-semibold">
          {formatMessage({ id: "portfolio.intro.heading" })}
        </h2>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "portfolio.intro.text" })}
        </p>
      </div>

      {page.needsCv && (
        <Alert>
          <AlertDescription className="flex flex-col items-start gap-2">
            {formatMessage({ id: "portfolio.needCv" })}
            <Link
              to={page.cvHref}
              className={buttonVariants({ variant: "outline" })}
            >
              {formatMessage({ id: "portfolio.needCvAction" })}
            </Link>
          </AlertDescription>
        </Alert>
      )}
      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <Projects page={page} />
      <TemplatePicker page={page} />
      <About page={page} />

      {page.hasLink !== null && (
        <p className="px-1 text-center text-sm text-muted-foreground">
          {formatMessage({
            id: page.hasLink ? "portfolio.link.open" : "portfolio.link.none",
          })}
        </p>
      )}

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-1 md:w-80">
          <ShareLinkView
            page={{ kind: "portfolio", tailoredCvId: null }}
            variant="default"
            label={formatMessage({ id: "portfolio.share" })}
            disabled={reason !== null}
            describedBy={reason ? reasonId : undefined}
          />
          {reason && (
            <p id={reasonId} className="text-center text-xs">
              {formatMessage({ id: reason })}
            </p>
          )}
        </div>
      </AppShellActionBar>
    </section>
  );
}

function Projects({ page }: Props) {
  const { formatMessage } = useI18n();
  const projects = page.portfolio?.projects ?? [];
  const add = (
    <Button
      type="button"
      size="lg"
      variant="outline"
      className="w-full"
      disabled={!page.canAdd}
      onClick={page.addProject}
    >
      <PlusIcon aria-hidden="true" />
      {formatMessage({ id: "portfolio.projects.add" })}
    </Button>
  );

  if (projects.length === 0)
    return (
      <Empty className="surface px-3 py-4">
        <EmptyHeader>
          <EmptyMedia>
            <WorkBagIllustration />
          </EmptyMedia>
          <EmptyTitle>
            {formatMessage({ id: "portfolio.projects.emptyTitle" })}
          </EmptyTitle>
          <EmptyDescription>
            {formatMessage({ id: "portfolio.projects.emptyText" })}
          </EmptyDescription>
        </EmptyHeader>
        {add}
      </Empty>
    );

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between px-1">
        <h2 className="text-base font-semibold">
          {formatMessage({ id: "portfolio.projects.heading" })}
        </h2>
        <Pill>
          {formatMessage({
            id: "portfolio.count",
            values: { count: projects.length, max: page.maxProjects },
          })}
        </Pill>
      </div>
      <ListGroup>
        {projects.map((project) => (
          <li key={project.id} className="not-last:border-b">
            <Link
              to={candidatePaths.portfolioProject(project.id)}
              className={cn(listRowClassName, "hover:bg-muted/60")}
            >
              <ImagesIcon
                className="size-5 shrink-0 text-muted-foreground"
                aria-hidden="true"
              />
              <span className="flex min-w-0 flex-1 flex-col">
                <span className="truncate text-sm font-medium">
                  {project.title}
                </span>
                <span className="truncate text-xs text-muted-foreground">
                  {formatMessage({
                    id: "portfolio.projects.images",
                    values: { count: project.images.length },
                  })}
                </span>
              </span>
              <ChevronRightIcon
                className="size-5 shrink-0 text-muted-foreground"
                aria-hidden="true"
              />
            </Link>
          </li>
        ))}
      </ListGroup>
      {add}
      {!page.canAdd && (
        <p className="text-center text-xs text-muted-foreground">
          {formatMessage({ id: "portfolio.projects.full" })}
        </p>
      )}
    </div>
  );
}

function TemplatePicker({ page }: Props) {
  const { formatMessage } = useI18n();
  const hintId = useId();
  return (
    <fieldset className="surface flex flex-col gap-2 p-3">
      <legend className="sr-only">
        {formatMessage({ id: "portfolio.template.heading" })}
      </legend>
      <h2 aria-hidden="true" className="text-base font-semibold">
        {formatMessage({ id: "portfolio.template.heading" })}
      </h2>
      <div className="grid grid-cols-2 gap-2">
        {PORTFOLIO_TEMPLATES.map((template) => (
          <Button
            key={template}
            type="button"
            variant={page.template === template ? "default" : "outline"}
            className="h-auto min-h-11 whitespace-normal"
            aria-pressed={page.template === template}
            aria-describedby={page.template === template ? hintId : undefined}
            onClick={() => page.chooseTemplate(template)}
          >
            {formatMessage({ id: `portfolio.template.${template}` })}
          </Button>
        ))}
      </div>
      <p id={hintId} className="text-xs text-muted-foreground">
        {formatMessage({ id: `portfolio.template.${page.template}Hint` })}
      </p>
    </fieldset>
  );
}

function About({ page }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  return (
    <div className="surface flex flex-col gap-2 p-3">
      <label htmlFor={id} className="font-semibold">
        {formatMessage({ id: "portfolio.about.label" })}
      </label>
      <Textarea
        id={id}
        value={page.intro}
        maxLength={PORTFOLIO_LIMITS.intro}
        aria-describedby={`${id}-hint`}
        onChange={(event) => page.changeIntro(event.target.value)}
      />
      <p id={`${id}-hint`} className="text-xs text-muted-foreground">
        {formatMessage({ id: "portfolio.about.hint" })}
      </p>
      {page.isIntroChanged && (
        <Button
          type="button"
          size="lg"
          variant="outline"
          pendingLabel={
            page.isSavingIntro && formatMessage({ id: "loading.save" })
          }
          onClick={page.saveIntro}
        >
          {formatMessage({ id: "portfolio.about.save" })}
        </Button>
      )}
    </div>
  );
}
