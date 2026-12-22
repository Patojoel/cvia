import {
  BrushIcon,
  CameraIcon,
  CheckIcon,
  ImagesIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { useRef } from "react";

import { AppShellActionBar } from "@/components/app-shell";
import { PortraitPhotoIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CvPhotoImage } from "../components/CvPhotoImage";
import { PhotoCropper } from "./components/PhotoCropper";
import { usePhotoPage } from "./usePhotoPage";

const ACCEPT = "image/jpeg,image/png,image/webp";

/** UC-040 : la photo du CV, recadrée sur le téléphone ; la retouche (UC-046) part d'ici. */
export function PhotoPageView() {
  const { formatMessage } = useI18n();
  const page = usePhotoPage();
  const camera = useRef<HTMLInputElement>(null);
  const gallery = useRef<HTMLInputElement>(null);

  if (page.isError) {
    return (
      <QueryError
        error={page.queryError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  const pickers = (
    <>
      <input
        ref={camera}
        type="file"
        accept={ACCEPT}
        capture="user"
        className="sr-only"
        tabIndex={-1}
        onChange={(event) => {
          page.pick(event.target.files?.[0]);
          event.target.value = "";
        }}
      />
      <input
        ref={gallery}
        type="file"
        accept={ACCEPT}
        className="sr-only"
        tabIndex={-1}
        onChange={(event) => {
          page.pick(event.target.files?.[0]);
          event.target.value = "";
        }}
      />
      <div className="grid grid-cols-2 gap-3">
        <Button
          type="button"
          variant="outline"
          size="lg"
          onClick={() => camera.current?.click()}
        >
          <CameraIcon aria-hidden="true" />
          {formatMessage({ id: "documents.photo.camera" })}
        </Button>
        <Button
          type="button"
          variant="outline"
          size="lg"
          onClick={() => gallery.current?.click()}
        >
          <ImagesIcon aria-hidden="true" />
          {formatMessage({ id: "documents.photo.gallery" })}
        </Button>
      </div>
    </>
  );

  const error = page.errorMessage && (
    <Alert variant="destructive">
      <AlertDescription>{page.errorMessage}</AlertDescription>
    </Alert>
  );

  if (page.cropper) {
    return (
      <section className="flex flex-col gap-4">
        <div className="flex flex-col gap-2">
          <h1 className="text-xl">
            {formatMessage({ id: "documents.photo.heading" })}
          </h1>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "documents.photo.intro" })}
          </p>
        </div>
        <PhotoCropper
          source={page.cropper.source}
          crop={page.cropper.crop}
          onDrag={page.cropper.drag}
          onZoom={page.cropper.zoom}
        />
        {pickers}
        {error}
        <AppShellActionBar>
          <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
            <Button
              type="button"
              size="lg"
              className="w-full md:w-auto md:px-8"
              disabled={page.pending}
              onClick={page.save}
            >
              <CheckIcon aria-hidden="true" />
              {formatMessage({ id: "documents.photo.save" })}
            </Button>
            <Button
              type="button"
              size="lg"
              variant="ghost"
              className="w-full md:w-auto"
              disabled={page.pending}
              onClick={page.cropper.cancel}
            >
              <XIcon aria-hidden="true" />
              {formatMessage({ id: "documents.photo.cancel" })}
            </Button>
          </div>
        </AppShellActionBar>
      </section>
    );
  }

  return (
    <section className="flex flex-col gap-4">
      <h1 className="text-xl">
        {formatMessage({ id: "documents.photo.title" })}
      </h1>

      {page.isLoading ? (
        <Skeleton className="mx-auto aspect-square w-full max-w-xs rounded-2xl" />
      ) : page.photo && page.photoVersion ? (
        <>
          <CvPhotoImage
            variant="current"
            version={page.photoVersion}
            alt={formatMessage({ id: "documents.photo.current" })}
            className="mx-auto w-full max-w-xs rounded-2xl border"
          />
          {pickers}
          <ListGroup>
            <ListRow
              icon={BrushIcon}
              title={formatMessage({ id: "documents.photo.retouch" })}
              description={formatMessage({
                id: "documents.photo.retouchHint",
                values: { cost: page.retouchCost },
              })}
              onClick={page.retouch}
            />
            <ListRow
              icon={Trash2Icon}
              tone="destructive"
              title={formatMessage({ id: "documents.photo.remove" })}
              disabled={page.pending}
              onClick={page.remove}
            />
          </ListGroup>
        </>
      ) : (
        <div className="flex flex-col items-center gap-3 rounded-xl border bg-card px-4 py-4 text-center">
          <PortraitPhotoIllustration />
          <h2 className="text-lg font-medium">
            {formatMessage({ id: "documents.photo.emptyTitle" })}
          </h2>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "documents.photo.intro" })}
          </p>
          <div className="w-full">{pickers}</div>
        </div>
      )}

      <p className="text-center text-xs text-muted-foreground">
        {formatMessage({ id: "documents.photo.formats" })}
      </p>
      {error}
    </section>
  );
}
