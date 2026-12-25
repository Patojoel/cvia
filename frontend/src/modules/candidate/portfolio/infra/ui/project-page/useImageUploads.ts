import { useEffect, useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import {
  PORTFOLIO_LIMITS,
  type PortfolioImage,
} from "../../../models/Portfolio";
import { addPortfolioImageAsync } from "../../../usecases/add-portfolio-image/AddPortfolioImageAsync";
import { deletePortfolioImageAsync } from "../../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { portfolioErrorMessage } from "../portfolioErrorMessage";
import { reduceImage } from "./reduceImage";

export interface PendingImage {
  id: string;
  file: File;
  blob: Blob | null;
  previewUrl: string | null;
  status: "waiting" | "sending" | "sent" | "failed";
}

/**
 * UC-101 : les images partent une par une (réseau instable). Un échec garde
 * l'image, avec « Renvoyer » ; le même id renvoyé ne l'ajoute qu'une fois.
 */
export function useImageUploads(projectId: string, saved: PortfolioImage[]) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const [items, setItems] = useState<PendingImage[]>([]);
  const [deleting, setDeleting] = useState<string | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);
  const [notice, setNotice] = useState<"unreadable" | "tooMany" | null>(null);
  const chain = useRef(Promise.resolve());
  const previews = useRef<string[]>([]);

  useEffect(() => {
    const urls = previews.current;
    return () => urls.forEach((url) => URL.revokeObjectURL(url));
  }, []);

  // 5. Dérivées : une image envoyée disparaît dès que le portfolio relu la montre.
  const pending = items.filter(
    (item) => !saved.some((image) => image.id === item.id),
  );
  const slots = PORTFOLIO_LIMITS.images - saved.length - pending.length;

  // 6. Actions
  const change = (id: string, patch: Partial<PendingImage>) =>
    setItems((all) =>
      all.map((item) => (item.id === id ? { ...item, ...patch } : item)),
    );
  const discard = (id: string) =>
    setItems((all) => all.filter((item) => item.id !== id));

  const send = (item: PendingImage) => {
    chain.current = chain.current.then(async () => {
      let { blob } = item;
      if (!blob) {
        try {
          blob = await reduceImage(item.file);
        } catch {
          discard(item.id);
          setNotice("unreadable");
          return;
        }
        const previewUrl = URL.createObjectURL(blob);
        previews.current.push(previewUrl);
        change(item.id, { blob, previewUrl });
      }
      change(item.id, { status: "sending" });
      const result = await dispatch(
        addPortfolioImageAsync({ projectId, imageId: item.id, image: blob }),
      );
      if (addPortfolioImageAsync.rejected.match(result)) {
        change(item.id, { status: "failed" });
        setError(result.payload ?? { kind: "unknown" });
      } else change(item.id, { status: "sent" });
    });
  };

  const add = (files: File[]) => {
    setError(null);
    setNotice(files.length > slots ? "tooMany" : null);
    const added = files
      .slice(0, Math.max(0, slots))
      .map((file): PendingImage => ({
        id: generateUuid(),
        file,
        blob: null,
        previewUrl: null,
        status: "waiting",
      }));
    setItems((all) => [...all, ...added]);
    added.forEach(send);
  };

  const remove = async (imageId: string) => {
    setDeleting(imageId);
    setError(null);
    const result = await dispatch(
      deletePortfolioImageAsync({ projectId, imageId }),
    );
    setDeleting(null);
    if (deletePortfolioImageAsync.rejected.match(result))
      setError(result.payload ?? { kind: "unknown" });
    else discard(imageId);
  };

  // 7. Contrat rendu à la vue
  return {
    saved,
    pending,
    canAdd: slots > 0,
    add,
    retry: (item: PendingImage) => {
      setError(null);
      change(item.id, { status: "waiting" });
      send(item);
    },
    discard,
    remove: (imageId: string) => void remove(imageId),
    deleting,
    notice,
    errorMessage: error ? portfolioErrorMessage(error, formatMessage) : null,
  };
}

export type ImageUploadsBehavior = ReturnType<typeof useImageUploads>;
