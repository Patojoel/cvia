import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  cropRect,
  dragCrop,
  INITIAL_CROP,
  PHOTO_QUALITY,
  PHOTO_SIZE,
  photoVersion,
  RETOUCH_COST,
  zoomCrop,
  type PhotoCrop,
} from "../../../models/CvPhoto";
import { deleteCvPhotoAsync } from "../../../usecases/delete-cv-photo/DeleteCvPhotoAsync";
import { uploadCvPhotoAsync } from "../../../usecases/upload-cv-photo/UploadCvPhotoAsync";
import { useGetMyCvPhotoQuery } from "../../api/documentsApi";
import { documentsErrorMessage } from "../documentsErrorMessage";

/** UC-040 R1 : le carré recadré, réduit à 600 × 600, en JPEG. */
const toSquareJpeg = (source: ImageBitmap, crop: PhotoCrop): Promise<Blob> => {
  const rect = cropRect(source, crop);
  const canvas = document.createElement("canvas");
  canvas.width = PHOTO_SIZE;
  canvas.height = PHOTO_SIZE;
  canvas
    .getContext("2d")
    ?.drawImage(
      source,
      rect.sx,
      rect.sy,
      rect.size,
      rect.size,
      0,
      0,
      PHOTO_SIZE,
      PHOTO_SIZE,
    );
  return new Promise((resolve, reject) =>
    canvas.toBlob(
      (blob) => (blob ? resolve(blob) : reject(new Error("toBlob"))),
      "image/jpeg",
      PHOTO_QUALITY,
    ),
  );
};

/**
 * UC-040 : prendre ou choisir une photo, la recadrer sur le téléphone, puis
 * l'envoyer déjà réduite ; la retirer ; aller à la retouche (UC-046).
 */
export function usePhotoPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyCvPhotoQuery();
  const photo = query.data ?? null;

  // 3. État local
  const [source, setSource] = useState<ImageBitmap | null>(null);
  const [crop, setCrop] = useState<PhotoCrop>(INITIAL_CROP);
  const [pending, setPending] = useState(false);
  const [unreadable, setUnreadable] = useState(false);
  // L'échec d'un envoi ou d'un retrait : « Réessayer » le refait.
  const [failed, setFailed] = useState<{
    action: "save" | "remove";
    error: ErrorState;
  } | null>(null);

  // 5. Actions
  const pick = async (file: File | undefined) => {
    if (!file) return;
    setFailed(null);
    try {
      const bitmap = await createImageBitmap(file, {
        imageOrientation: "from-image",
      });
      source?.close();
      setSource(bitmap);
      setCrop(INITIAL_CROP);
      setUnreadable(false);
    } catch {
      setUnreadable(true);
    }
  };

  const save = async () => {
    if (!source) return;
    setPending(true);
    setFailed(null);
    const result = await dispatch(
      uploadCvPhotoAsync({ photo: await toSquareJpeg(source, crop) }),
    );
    setPending(false);
    if (uploadCvPhotoAsync.fulfilled.match(result)) {
      source.close();
      setSource(null);
    } else {
      setFailed({
        action: "save",
        error: result.payload ?? { kind: "unknown" },
      });
    }
  };

  const remove = async () => {
    setPending(true);
    setFailed(null);
    const result = await dispatch(deleteCvPhotoAsync());
    setPending(false);
    if (deleteCvPhotoAsync.rejected.match(result)) {
      setFailed({
        action: "remove",
        error: result.payload ?? { kind: "unknown" },
      });
    }
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError,
    queryError: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    photo,
    photoVersion: photo ? photoVersion(photo) : null,
    cropper: source
      ? {
          source,
          crop,
          drag: (dx: number, dy: number, frame: number) =>
            setCrop((current) => dragCrop(source, current, dx, dy, frame)),
          zoom: (value: number) =>
            setCrop((current) => zoomCrop(current, value)),
          cancel: () => {
            source.close();
            setSource(null);
            setFailed(null);
          },
        }
      : null,
    pick: (file: File | undefined) => void pick(file),
    save: () => void save(),
    remove: () => void remove(),
    retouch: () => void navigate(candidatePaths.cvRetouch),
    retouchCost: RETOUCH_COST,
    pending,
    errorMessage: unreadable
      ? formatMessage({ id: "documents.photo.unreadable" })
      : failed
        ? documentsErrorMessage(failed.error, formatMessage)
        : null,
    /** Un fichier illisible se rechoisit ; un envoi ou un retrait se refait. */
    retryAction:
      !unreadable && failed && canRetry(failed.error)
        ? () => void (failed.action === "save" ? save() : remove())
        : undefined,
  };
}

export type PhotoPageBehavior = ReturnType<typeof usePhotoPage>;
