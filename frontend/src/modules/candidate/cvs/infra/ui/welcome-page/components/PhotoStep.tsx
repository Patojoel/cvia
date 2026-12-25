import { Trash2Icon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { PortraitPhotoIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPhotoImage } from "@/modules/candidate/documents/infra/ui/components/CvPhotoImage";
import { PhotoCropper } from "@/modules/candidate/documents/infra/ui/photo-page/components/PhotoCropper";
import { PhotoPickers } from "@/modules/candidate/documents/infra/ui/photo-page/components/PhotoPickers";
import type { PhotoPageBehavior } from "@/modules/candidate/documents/infra/ui/photo-page/usePhotoPage";

import { QuestionFrame } from "../../first-cv/components/QuestionFrame";

/** La photo, facultative : la prendre, la placer, ou continuer sans. */
export function PhotoStep({
  frame,
  photo,
}: {
  frame: { isFirst: boolean; isBack: boolean };
  photo: PhotoPageBehavior;
}) {
  const { formatMessage } = useI18n();
  const { cropper } = photo;

  return (
    <QuestionFrame
      {...frame}
      title={formatMessage({
        id: cropper ? "firstCv.photo.cropTitle" : "firstCv.photo.title",
      })}
      hint={formatMessage({
        id: cropper ? "firstCv.photo.cropHint" : "firstCv.photo.hint",
      })}
    >
      {cropper ? (
        <PhotoCropper
          source={cropper.source}
          crop={cropper.crop}
          onDrag={cropper.drag}
          onZoom={cropper.zoom}
        />
      ) : photo.isLoading ? (
        <BlockLoader label={formatMessage({ id: "loading.photo" })} />
      ) : (
        <div className="surface flex flex-col items-center gap-3 p-3">
          {photo.photoVersion ? (
            <CvPhotoImage
              variant="current"
              version={photo.photoVersion}
              alt={formatMessage({ id: "firstCv.photo.alt" })}
              className="size-40 rounded-2xl"
            />
          ) : (
            <PortraitPhotoIllustration />
          )}
          <div className="w-full">
            <PhotoPickers onPick={photo.pick} />
          </div>
          {photo.photo && (
            <Button
              pendingLabel={
                photo.pending && formatMessage({ id: "loading.photoRemove" })
              }
              type="button"
              variant="ghost"
              disabled={photo.pending}
              onClick={photo.remove}
            >
              <Trash2Icon aria-hidden="true" />
              {formatMessage({ id: "firstCv.photo.remove" })}
            </Button>
          )}
        </div>
      )}
      {photo.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{photo.errorMessage}</AlertDescription>
        </Alert>
      )}
    </QuestionFrame>
  );
}
