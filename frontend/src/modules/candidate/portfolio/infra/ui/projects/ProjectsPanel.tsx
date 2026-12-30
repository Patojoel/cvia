import { ImagesIcon, PencilIcon, PlusIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { EXAMPLE_IMAGES } from "../exampleImages";
import { PhotoInput } from "./PhotoInput";
import { usePhotoInput, type ProjectsBehavior } from "./useProjects";

/** Les réalisations en cartes ; vide, une grande zone pour la première. */
export function ProjectsPanel({ projects }: { projects: ProjectsBehavior }) {
  const { formatMessage } = useI18n();
  const [input, pick] = usePhotoInput();

  return (
    <>
      <PhotoInput ref={input} onFiles={projects.add} />
      {projects.projects.length === 0 ? (
        <div className="flex flex-col items-center gap-2">
          <button
            type="button"
            onClick={pick}
            className="group flex min-h-96 w-full flex-col items-center justify-center gap-3 rounded-3xl border-2 border-dashed border-primary/45 bg-card px-4 py-6 text-center outline-none focus-visible:ring-3 focus-visible:ring-ring"
          >
            <span aria-hidden="true" className="relative mb-2 block h-36 w-52">
              {["-rotate-9 -translate-x-11", "", "rotate-9 translate-x-11"].map(
                (turn, index) => (
                  <img
                    key={index}
                    src={EXAMPLE_IMAGES[index]!.url}
                    alt=""
                    className={cn(
                      "absolute top-1 left-12 h-32 w-28 rounded-xl border-4 border-card object-cover shadow-lg",
                      turn,
                    )}
                  />
                ),
              )}
            </span>
            <span className="font-heading text-xl font-semibold text-balance">
              {formatMessage({ id: "portfolio.projects.emptyTitle" })}
            </span>
            <span className="text-muted-foreground">
              {formatMessage({ id: "portfolio.projects.emptyText" })}
            </span>
            <span className="mt-2 inline-flex min-h-12.5 items-center gap-2 rounded-full bg-primary px-5 font-semibold text-primary-foreground">
              <ImagesIcon className="size-5" aria-hidden="true" />
              {formatMessage({ id: "portfolio.photos.choose" })}
            </span>
          </button>
          <Button
            type="button"
            variant="ghost"
            onClick={() => projects.add([])}
          >
            {formatMessage({ id: "portfolio.projects.addWithoutPhoto" })}
          </Button>
        </div>
      ) : (
        <ul className="grid grid-cols-2 gap-3 md:grid-cols-3">
          {projects.projects.map((project) => (
            <li key={project.id}>
              <button
                type="button"
                onClick={() => projects.edit(project.id)}
                className={cn(
                  "surface flex h-full w-full flex-col overflow-hidden text-left outline-none focus-visible:ring-3 focus-visible:ring-ring",
                  projects.highlighted === project.id &&
                    "ring-3 ring-primary motion-safe:animate-in motion-safe:zoom-in-90",
                )}
              >
                {project.images[0] ? (
                  <img
                    src={project.images[0].url}
                    alt=""
                    loading="lazy"
                    className="aspect-4/3 w-full bg-muted object-cover"
                  />
                ) : (
                  <span className="flex aspect-4/3 w-full items-center justify-center bg-muted">
                    <ImagesIcon
                      className="size-6 text-muted-foreground"
                      aria-hidden="true"
                    />
                  </span>
                )}
                <span className="flex w-full items-center gap-2 p-3">
                  <span className="flex min-w-0 flex-1 flex-col">
                    <span className="line-clamp-2 font-semibold wrap-anywhere">
                      {project.title}
                    </span>
                    <span className="text-xs text-muted-foreground">
                      {formatMessage({
                        id: "portfolio.photos.count",
                        values: { count: project.images.length },
                      })}
                    </span>
                  </span>
                  <PencilIcon
                    className="size-5 shrink-0 text-primary"
                    aria-hidden="true"
                  />
                </span>
              </button>
            </li>
          ))}
          {projects.canAdd && (
            <li className="flex flex-col gap-1">
              <button
                type="button"
                onClick={pick}
                className="flex min-h-40 w-full flex-1 flex-col items-center justify-center gap-2 rounded-2xl border-2 border-dashed border-primary/45 p-3 text-center font-semibold text-primary outline-none focus-visible:ring-3 focus-visible:ring-ring"
              >
                <PlusIcon className="size-7" aria-hidden="true" />
                {formatMessage({ id: "portfolio.projects.add" })}
              </button>
              <Button
                type="button"
                variant="ghost"
                onClick={() => projects.add([])}
              >
                {formatMessage({ id: "portfolio.projects.withoutPhoto" })}
              </Button>
            </li>
          )}
        </ul>
      )}
      {projects.projects.length > 0 && !projects.canAdd && (
        <p className="text-sm">
          {formatMessage({ id: "portfolio.projects.full" })}
        </p>
      )}
    </>
  );
}
