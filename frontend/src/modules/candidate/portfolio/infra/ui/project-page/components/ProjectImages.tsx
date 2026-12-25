import { ImagePlusIcon, Trash2Icon } from "lucide-react";
import { useId, useRef } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { MascotFace } from "@/components/mascot";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { PortfolioImage } from "../../../../models/Portfolio";
import { useImageUploads } from "../useImageUploads";

/** UC-101 R5 : les images d'un projet enregistré, chacune avec son état d'envoi. */
export function ProjectImages({
  projectId,
  images,
}: {
  projectId: string;
  images: PortfolioImage[];
}) {
  const { formatMessage } = useI18n();
  const uploads = useImageUploads(projectId, images);
  const input = useRef<HTMLInputElement>(null);
  const hintId = useId();

  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "portfolio.images.heading" })}
      </h2>
      <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3">
        {uploads.saved.map((image, index) => (
          <li key={image.id} className="flex flex-col gap-1">
            <img
              src={image.url}
              alt={formatMessage({
                id: "portfolio.images.item",
                values: { number: index + 1 },
              })}
              loading="lazy"
              className="aspect-square w-full rounded-xl border object-cover"
            />
            <Button
              type="button"
              variant="ghost"
              aria-label={formatMessage({
                id: "portfolio.images.remove",
                values: { number: index + 1 },
              })}
              pendingLabel={
                uploads.deleting === image.id &&
                formatMessage({ id: "loading.delete" })
              }
              onClick={() => uploads.remove(image.id)}
            >
              <Trash2Icon aria-hidden="true" />
            </Button>
          </li>
        ))}
        {uploads.pending.map((item) => (
          <li key={item.id} className="flex flex-col gap-1">
            {item.previewUrl ? (
              <img
                src={item.previewUrl}
                alt=""
                className="aspect-square w-full rounded-xl border object-cover opacity-70"
              />
            ) : (
              <span className="aspect-square w-full rounded-xl border bg-muted" />
            )}
            {item.status === "failed" ? (
              <>
                <p role="alert" className="text-center text-xs">
                  {formatMessage({ id: "portfolio.images.failed" })}
                </p>
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => uploads.retry(item)}
                >
                  {formatMessage({ id: "portfolio.images.retry" })}
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  onClick={() => uploads.discard(item.id)}
                >
                  {formatMessage({ id: "portfolio.images.discard" })}
                </Button>
              </>
            ) : (
              <p
                role="status"
                className="flex items-center justify-center gap-1 text-xs"
              >
                {item.status === "waiting" ? (
                  formatMessage({ id: "portfolio.images.waiting" })
                ) : (
                  <>
                    <MascotFace />
                    {formatMessage({ id: "loading.imageSend" })}
                  </>
                )}
              </p>
            )}
          </li>
        ))}
      </ul>
      {uploads.notice && (
        <p role="status">
          {formatMessage({ id: `portfolio.images.${uploads.notice}` })}
        </p>
      )}
      {uploads.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{uploads.errorMessage}</AlertDescription>
        </Alert>
      )}
      <input
        ref={input}
        type="file"
        accept="image/*"
        multiple
        className="hidden"
        onChange={(event) => {
          uploads.add(Array.from(event.target.files ?? []));
          event.target.value = "";
        }}
      />
      <Button
        type="button"
        size="lg"
        variant="outline"
        disabled={!uploads.canAdd}
        aria-describedby={hintId}
        onClick={() => input.current?.click()}
      >
        <ImagePlusIcon aria-hidden="true" />
        {formatMessage({ id: "portfolio.images.add" })}
      </Button>
      <p id={hintId} className="text-center text-xs text-muted-foreground">
        {formatMessage({ id: "portfolio.images.hint" })}
      </p>
    </section>
  );
}
