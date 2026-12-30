import { CheckIcon, Trash2Icon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { Modal, ModalActions } from "@/components/ui/modal";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { DrawnCheck } from "../components/DrawnCheck";
import { PhotoStrip } from "./PhotoStrip";
import { ProjectFormFields } from "./ProjectFormFields";
import { useProjectForm, type ProjectFormBehavior } from "./useProjectForm";
import type { ProjectsBehavior } from "./useProjects";

/** La fenêtre « Une réalisation », par-dessus la page ou le parcours. */
export function ProjectWindow({ projects }: { projects: ProjectsBehavior }) {
  const { formatMessage } = useI18n();
  const { form } = projects;
  return (
    <Modal
      open={form !== null}
      onClose={projects.close}
      title={formatMessage({ id: "portfolio.project.window" })}
    >
      {form && (
        <Content
          key={form.projectId}
          projects={projects}
          projectId={form.projectId}
          files={form.files}
        />
      )}
    </Modal>
  );
}

function Content({
  projects,
  projectId,
  files,
}: {
  projects: ProjectsBehavior;
  projectId: string;
  files: File[];
}) {
  const project = useProjectForm({
    userId: projects.userId,
    projectId,
    project: projects.projects.find((item) => item.id === projectId) ?? null,
    files,
    onDone: projects.done,
    onClose: projects.close,
  });

  return (
    <>
      <PhotoStrip project={project} />
      <ProjectFormFields project={project} />
      <Actions project={project} />
    </>
  );
}

function Actions({ project }: { project: ProjectFormBehavior }) {
  const { formatMessage } = useI18n();
  const { phase } = project;

  if (project.isAsking)
    return (
      <div className="surface flex flex-col gap-2 p-3">
        <h3 className="font-semibold">
          {formatMessage({ id: "portfolio.project.deleteTitle" })}
        </h3>
        <p className="text-sm">
          {formatMessage({ id: "portfolio.project.deleteText" })}
        </p>
        <ActionError message={project.errorMessage} onRetry={project.retry} />
        <Button
          type="button"
          size="lg"
          variant="destructive"
          pendingLabel={
            project.isDeleting && formatMessage({ id: "loading.delete" })
          }
          onClick={project.remove}
        >
          <Trash2Icon aria-hidden="true" />
          {formatMessage({ id: "portfolio.project.deleteConfirm" })}
        </Button>
        <Button
          type="button"
          size="lg"
          variant="outline"
          autoFocus
          onClick={project.keep}
        >
          {formatMessage({ id: "portfolio.project.keep" })}
        </Button>
      </div>
    );

  const pending =
    phase.kind === "saving"
      ? formatMessage({ id: "loading.portfolioProject" })
      : phase.kind === "sending"
        ? formatMessage({
            id: "loading.photoProgress",
            values: { number: phase.number, total: phase.total },
          })
        : null;

  return (
    <>
      {!project.isNew && (
        <Button
          type="button"
          variant="ghost"
          className="shrink-0 text-destructive"
          disabled={project.isBusy}
          onClick={project.askDelete}
        >
          <Trash2Icon aria-hidden="true" />
          {formatMessage({ id: "portfolio.project.delete" })}
        </Button>
      )}
      <ModalActions>
        <ActionError message={project.errorMessage} onRetry={project.retry} />
        {project.hasFailed && project.isSaved && !project.isBusy && (
          <p role="status" className="text-sm font-medium">
            {formatMessage({ id: "portfolio.project.savedButPhotos" })}
          </p>
        )}
        <Button
          type="button"
          size="lg"
          pendingLabel={pending}
          disabled={phase.kind === "done"}
          onClick={
            project.hasFailed && project.isSaved
              ? project.finishWithout
              : project.submit
          }
        >
          {phase.kind === "done" ? <DrawnCheck /> : <CheckIcon aria-hidden />}
          {formatMessage({
            id:
              phase.kind === "done"
                ? "portfolio.project.done"
                : project.hasFailed && project.isSaved
                  ? "portfolio.project.finishWithout"
                  : project.isNew
                    ? "portfolio.project.add"
                    : "portfolio.project.save",
          })}
        </Button>
      </ModalActions>
    </>
  );
}
