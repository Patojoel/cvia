import { CheckIcon, PlusIcon, Trash2Icon, XIcon } from "lucide-react";
import { useId } from "react";
import { Link, useParams } from "react-router-dom";

import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { QueryError } from "@/components/ui/query-error";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PORTFOLIO_LIMITS, type ProjectDraft } from "../../../models/Portfolio";
import { DescriptionAssistant } from "./components/DescriptionAssistant";
import { ProjectImages } from "./components/ProjectImages";
import { useProjectPage, type ProjectPageBehavior } from "./useProjectPage";

/** UC-101, UC-102 : un projet du portfolio. */
export function ProjectPageView() {
  const { projectId = "" } = useParams();
  return <Project key={projectId} projectId={projectId} />;
}

function Project({ projectId }: { projectId: string }) {
  const { formatMessage } = useI18n();
  const page = useProjectPage(projectId);

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.portfolio" })} />;
  if (page.isError || !page.form)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isFull)
    return (
      <section className="surface flex flex-col gap-3 p-3">
        <p>{formatMessage({ id: "portfolio.projects.full" })}</p>
        <Link
          to={page.backHref}
          className={buttonVariants({ size: "lg", variant: "outline" })}
        >
          {formatMessage({ id: "portfolio.title" })}
        </Link>
      </section>
    );

  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <AppShellHeaderTitle>
        {page.form.draft.title ||
          formatMessage({ id: "portfolio.project.new" })}
      </AppShellHeaderTitle>
      <ProjectFields page={page} />
      {page.isSaved ? (
        <ProjectImages projectId={page.projectId} images={page.images} />
      ) : (
        <p className="surface p-3">
          {formatMessage({ id: "portfolio.images.saveFirst" })}
        </p>
      )}
      {page.isSaved && (
        <Button
          type="button"
          variant="ghost"
          className="text-destructive"
          onClick={page.askDelete}
        >
          <Trash2Icon aria-hidden="true" />
          {formatMessage({ id: "portfolio.project.delete" })}
        </Button>
      )}
      <p className="text-center text-xs text-muted-foreground">
        {formatMessage({ id: "portfolio.project.draftKept" })}
      </p>

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-1 md:w-80">
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
          {page.justSaved && (
            <p role="status" className="text-center text-sm">
              {formatMessage({ id: "portfolio.project.saved" })}
            </p>
          )}
          <Button
            type="button"
            size="lg"
            className="w-full"
            disabled={page.isSaved && !page.isChanged}
            pendingLabel={
              page.isSaving && formatMessage({ id: "loading.save" })
            }
            onClick={page.save}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.project.save" })}
          </Button>
        </div>
      </AppShellActionBar>

      <Sheet open={page.isAsking} onOpenChange={page.setAsking}>
        <SheetContent side="bottom" className="mx-auto max-w-lg rounded-t-2xl">
          <SheetHeader className="px-3">
            <SheetTitle>
              {formatMessage({ id: "portfolio.project.deleteTitle" })}
            </SheetTitle>
            <SheetDescription>
              {formatMessage({ id: "portfolio.project.deleteText" })}
            </SheetDescription>
          </SheetHeader>
          <div className="flex flex-col gap-3 px-3 pb-6">
            {page.errorMessage && (
              <Alert variant="destructive">
                <AlertDescription>{page.errorMessage}</AlertDescription>
              </Alert>
            )}
            <Button
              type="button"
              size="lg"
              variant="destructive"
              pendingLabel={
                page.isDeleting && formatMessage({ id: "loading.delete" })
              }
              onClick={page.remove}
            >
              <Trash2Icon aria-hidden="true" />
              {formatMessage({ id: "portfolio.project.deleteConfirm" })}
            </Button>
            <Button
              type="button"
              size="lg"
              variant="outline"
              onClick={() => page.setAsking(false)}
            >
              {formatMessage({ id: "portfolio.project.keep" })}
            </Button>
          </div>
        </SheetContent>
      </Sheet>
    </section>
  );
}

function ProjectFields({ page }: { page: ProjectPageBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();
  const form = page.form!;
  const { draft } = form;
  const change = (patch: Partial<ProjectDraft>) =>
    page.update({ draft: { ...draft, ...patch } });

  return (
    <div className="surface flex flex-col gap-3 p-3">
      <Field invalid={page.problems.title}>
        <FieldLabel htmlFor={`${id}-title`}>
          {formatMessage({ id: "portfolio.project.title" })}
        </FieldLabel>
        <Input
          id={`${id}-title`}
          value={draft.title}
          maxLength={PORTFOLIO_LIMITS.title}
          aria-invalid={page.problems.title}
          onChange={(event) => change({ title: event.target.value })}
        />
        {page.problems.title && (
          <FieldError>
            {formatMessage({ id: "portfolio.project.titleRequired" })}
          </FieldError>
        )}
      </Field>
      <Field>
        <FieldLabel htmlFor={`${id}-role`}>
          {formatMessage({ id: "portfolio.project.role" })}
        </FieldLabel>
        <Input
          id={`${id}-role`}
          value={draft.role}
          maxLength={PORTFOLIO_LIMITS.role}
          onChange={(event) => change({ role: event.target.value })}
        />
      </Field>
      <Field>
        <FieldLabel htmlFor={`${id}-description`}>
          {formatMessage({ id: "portfolio.project.description" })}
        </FieldLabel>
        <Textarea
          id={`${id}-description`}
          value={draft.description}
          maxLength={PORTFOLIO_LIMITS.description}
          onChange={(event) => change({ description: event.target.value })}
        />
      </Field>
      <DescriptionAssistant form={form} update={page.update} />

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-1 font-medium">
          {formatMessage({ id: "portfolio.project.links" })}
        </legend>
        <p id={`${id}-links`} className="text-xs text-muted-foreground">
          {formatMessage({ id: "portfolio.project.linkHint" })}
        </p>
        {draft.links.map((link, index) => {
          const invalid = page.problems.links.includes(index);
          return (
            <Field key={index} invalid={invalid}>
              <div className="flex gap-2">
                <Input
                  type="url"
                  inputMode="url"
                  autoCapitalize="none"
                  value={link}
                  maxLength={PORTFOLIO_LIMITS.link}
                  aria-label={formatMessage({
                    id: "portfolio.project.link",
                    values: { number: index + 1 },
                  })}
                  aria-describedby={`${id}-links`}
                  aria-invalid={invalid}
                  onChange={(event) =>
                    change({
                      links: draft.links.map((value, i) =>
                        i === index ? event.target.value : value,
                      ),
                    })
                  }
                />
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="size-12 shrink-0"
                  aria-label={formatMessage({
                    id: "portfolio.project.removeLink",
                    values: { number: index + 1 },
                  })}
                  onClick={() =>
                    change({
                      links: draft.links.filter((_, i) => i !== index),
                    })
                  }
                >
                  <XIcon aria-hidden="true" />
                </Button>
              </div>
              {invalid && (
                <FieldError>
                  {formatMessage({ id: "portfolio.project.linkInvalid" })}
                </FieldError>
              )}
            </Field>
          );
        })}
        {page.canAddLink && (
          <Button
            type="button"
            variant="outline"
            onClick={() => change({ links: [...draft.links, ""] })}
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.project.addLink" })}
          </Button>
        )}
      </fieldset>
    </div>
  );
}
