import { PlusIcon, XIcon } from "lucide-react";
import { useEffect, useRef } from "react";

import { MascotFace } from "@/components/mascot";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { PhotoInput } from "./PhotoInput";
import type { ProjectFormBehavior } from "./useProjectForm";
import { usePhotoInput } from "./useProjects";

/** Une photo pas encore envoyée, lue depuis le téléphone. */
function FileImage({ file }: { file: File }) {
  const ref = useRef<HTMLImageElement>(null);
  useEffect(() => {
    const url = URL.createObjectURL(file);
    if (ref.current) ref.current.src = url;
    return () => URL.revokeObjectURL(url);
  }, [file]);
  return <img ref={ref} alt="" className="size-26 rounded-xl object-cover" />;
}

const removeClassName =
  "absolute top-0 right-0 flex size-11 items-start justify-end p-1 outline-none [&>span]:flex [&>span]:size-7 [&>span]:items-center [&>span]:justify-center [&>span]:rounded-full [&>span]:bg-black/70 [&>span]:text-white focus-visible:[&>span]:ring-3 focus-visible:[&>span]:ring-ring";

/** La bande des photos : retirer, ajouter, renvoyer. */
export function PhotoStrip({ project }: { project: ProjectFormBehavior }) {
  const { formatMessage } = useI18n();
  const [input, pick] = usePhotoInput();
  const remove = (number: number) =>
    formatMessage({ id: "portfolio.photos.remove", values: { number } });

  return (
    <div className="flex flex-col gap-1">
      <PhotoInput ref={input} onFiles={project.addPhotos} />
      <ul
        aria-label={formatMessage({ id: "portfolio.photos.title" })}
        className="flex items-start gap-2 overflow-x-auto pb-1"
      >
        {project.saved.map((image, index) => (
          <li key={image.id} className="relative shrink-0">
            <img
              src={image.url}
              alt={formatMessage({
                id: "portfolio.photos.item",
                values: { number: index + 1 },
              })}
              className="size-26 rounded-xl object-cover"
            />
            {project.deleting === image.id ? (
              <MascotFace className="absolute inset-0 m-auto" />
            ) : (
              <button
                type="button"
                aria-label={remove(index + 1)}
                disabled={project.isBusy}
                className={removeClassName}
                onClick={() => project.removeImage(image.id)}
              >
                <span>
                  <XIcon className="size-4" aria-hidden="true" />
                </span>
              </button>
            )}
          </li>
        ))}
        {project.pending.map((photo, index) => (
          <li key={photo.id} className="flex w-26 shrink-0 flex-col gap-1">
            <div className="relative">
              <FileImage file={photo.file} />
              {photo.status === "sending" ? (
                <MascotFace className="absolute inset-0 m-auto" />
              ) : (
                <button
                  type="button"
                  aria-label={remove(project.saved.length + index + 1)}
                  disabled={project.isBusy}
                  className={removeClassName}
                  onClick={() => project.discardPhoto(photo.id)}
                >
                  <span>
                    <XIcon className="size-4" aria-hidden="true" />
                  </span>
                </button>
              )}
            </div>
            {photo.status === "failed" && (
              <>
                <p role="alert" className="text-center text-xs">
                  {formatMessage({ id: "portfolio.photos.failed" })}
                </p>
                <Button
                  type="button"
                  variant="outline"
                  disabled={project.isBusy}
                  onClick={() => project.retryPhoto(photo)}
                >
                  {formatMessage({ id: "portfolio.photos.retry" })}
                </Button>
              </>
            )}
          </li>
        ))}
        {project.canAddPhoto && (
          <li className="shrink-0">
            <button
              type="button"
              onClick={pick}
              className="flex size-26 flex-col items-center justify-center gap-1 rounded-xl border-2 border-dashed border-primary/45 p-1 text-center text-xs font-semibold text-primary outline-none focus-visible:ring-3 focus-visible:ring-ring"
            >
              <PlusIcon className="size-6" aria-hidden="true" />
              {formatMessage({ id: "portfolio.photos.add" })}
            </button>
          </li>
        )}
      </ul>
      <p className="text-xs text-muted-foreground">
        {formatMessage({
          id: project.notice
            ? `portfolio.photos.${project.notice}`
            : "portfolio.photos.hint",
        })}
      </p>
    </div>
  );
}
