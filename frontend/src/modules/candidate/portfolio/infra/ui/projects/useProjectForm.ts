import { useEffect, useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { generateUuid } from "@/shared/utils/generateUuid";

import {
  cleanDraft,
  draftOf,
  draftProblems,
  emptyDraft,
  isSameDraft,
  PORTFOLIO_LIMITS,
  type PortfolioProject,
} from "../../../models/Portfolio";
import { projectRetry, type FailedProjectAction } from "../../../models/retry";
import { deletePortfolioImageAsync } from "../../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { deletePortfolioProjectAsync } from "../../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import {
  projectSubmitted,
  submitProjectAsync,
  type PhotoOutcome,
} from "../../../usecases/submit-project/SubmitProjectAsync";
import {
  portfolioLocalStorage,
  type ProjectForm,
} from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";
import { reduceImage } from "./reduceImage";

/** Le temps de voir la coche avant que la fenêtre se ferme. */
const DONE_MS = 900;

export interface PendingPhoto {
  id: string;
  file: File;
  status: "waiting" | "sending" | "failed";
}

const toPhotos = (files: File[]): PendingPhoto[] =>
  files.map((file) => ({ id: generateUuid(), file, status: "waiting" }));

type Phase =
  | { kind: "idle" }
  | { kind: "saving" }
  | { kind: "sending"; number: number; total: number }
  | { kind: "done" };

/**
 * UC-116 R4 et R5 : une réalisation. La saisie est copiée sur le téléphone à
 * chaque frappe ; les photos partent après la réalisation, une par une.
 */
export function useProjectForm({
  userId,
  projectId,
  project,
  files,
  onDone,
  onClose,
}: {
  userId: string;
  projectId: string;
  project: PortfolioProject | null;
  files: File[];
  onDone: (projectId: string) => void;
  onClose: () => void;
}) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const [isNew] = useState(() => project === null);
  const [form, setForm] = useState<ProjectForm>(() => {
    const stored = portfolioLocalStorage.readProject(userId, projectId);
    return stored
      ? {
          descriptionId: stored.descriptionId,
          draft: { ...emptyDraft(), ...stored.draft },
        }
      : { draft: draftOf(project), descriptionId: null };
  });
  const [photos, setPhotos] = useState(() =>
    toPhotos(files.slice(0, PORTFOLIO_LIMITS.images)),
  );
  const [phase, setPhase] = useState<Phase>({ kind: "idle" });
  const [notice, setNotice] = useState<"unreadable" | "tooMany" | null>(
    files.length > PORTFOLIO_LIMITS.images ? "tooMany" : null,
  );
  const [failure, setFailed] = useState<FailedProjectAction | null>(null);
  const [showProblems, setShowProblems] = useState(false);
  const [isAsking, setIsAsking] = useState(false);
  const [deleting, setDeleting] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [wasSaved, setWasSaved] = useState(false);
  const timer = useRef<number>(undefined);
  // Fenêtre fermée pendant l'envoi : il continue, mais ne ferme plus rien.
  const isOpen = useRef(true);
  useEffect(() => {
    isOpen.current = true;
    return () => {
      isOpen.current = false;
      window.clearTimeout(timer.current);
    };
  }, []);

  // 5. Dérivées : une photo envoyée disparaît dès que le portfolio relu la montre.
  const saved = project?.images ?? [];
  const pending = photos.filter(
    (photo) => !saved.some((image) => image.id === photo.id),
  );
  const slots = PORTFOLIO_LIMITS.images - saved.length - pending.length;
  const problems = draftProblems(form.draft);
  const failed = pending.filter((photo) => photo.status === "failed");
  const isBusy = phase.kind !== "idle";

  // 6. Actions
  const update = (patch: Partial<ProjectForm>) =>
    setForm((current) => {
      const next = { ...current, ...patch };
      portfolioLocalStorage.writeProject(
        userId,
        projectId,
        isSameDraft(next.draft, draftOf(project)) && !next.descriptionId
          ? null
          : next,
      );
      return next;
    });

  const finish = () => {
    setPhase({ kind: "done" });
    timer.current = window.setTimeout(() => onDone(projectId), DONE_MS);
  };

  const send = async (batch: PendingPhoto[]) => {
    setShowProblems(true);
    if (problems.title || problems.links.length > 0) return;
    setFailed(null);
    setPhase({ kind: "saving" });
    const draft = cleanDraft(form.draft);
    let number = 0;
    const onPhoto = (photoId: string, outcome: PhotoOutcome) => {
      if (outcome === "sending") {
        number += 1;
        setPhase({ kind: "sending", number, total: batch.length });
      }
      if (outcome === "unreadable") setNotice("unreadable");
      setPhotos((all) =>
        outcome === "sent" || outcome === "unreadable"
          ? // Envoyée : la relecture du portfolio la montre.
            all.filter((photo) => photo.id !== photoId)
          : all.map((photo) =>
              photo.id === photoId ? { ...photo, status: outcome } : photo,
            ),
      );
    };
    const result = await dispatch(
      submitProjectAsync(
        {
          project: { projectId, ...draft },
          intent: isNew ? "add" : "edit",
          photos: batch,
          otherFailed: failed.filter(
            (photo) => !batch.some((sent) => sent.id === photo.id),
          ).length,
        },
        {
          reduce: (file) => reduceImage(file as File),
          onPhoto,
          onSaved: () => {
            setWasSaved(true);
            portfolioLocalStorage.writeProject(userId, projectId, null);
            portfolioLocalStorage.forgetNewProject(userId, projectId);
          },
        },
      ),
    );
    if (!isOpen.current) return;
    if (result.status === "saved" && result.failed === 0) {
      const stillFailed = failed.some(
        (photo) => !batch.some((sent) => sent.id === photo.id),
      );
      if (!stillFailed) return finish();
    }
    setFailed(
      result.error && { target: { kind: "send" }, error: result.error },
    );
    setPhase({ kind: "idle" });
  };

  const removeImage = async (imageId: string) => {
    setDeleting(imageId);
    setFailed(null);
    const result = await dispatch(
      deletePortfolioImageAsync({ projectId, imageId }),
    );
    setDeleting(null);
    if (deletePortfolioImageAsync.rejected.match(result))
      setFailed({
        target: { kind: "image", imageId },
        error: result.payload ?? { kind: "unknown" },
      });
    else setPhotos((all) => all.filter((photo) => photo.id !== imageId));
  };

  const remove = async () => {
    setIsDeleting(true);
    setFailed(null);
    const result = await dispatch(deletePortfolioProjectAsync({ projectId }));
    setIsDeleting(false);
    if (deletePortfolioProjectAsync.rejected.match(result)) {
      setFailed({
        target: { kind: "delete" },
        error: result.payload ?? { kind: "unknown" },
      });
      return;
    }
    portfolioLocalStorage.writeProject(userId, projectId, null);
    onClose();
  };

  const toRetry = projectRetry(failure, {
    isAsking,
    savedImageIds: saved.map((image) => image.id),
  });
  const retry =
    !toRetry || isBusy
      ? undefined
      : toRetry.kind === "delete"
        ? () => void remove()
        : toRetry.kind === "image"
          ? () => void removeImage(toRetry.imageId)
          : // Toutes les photos encore à l'écran, celles en échec comprises.
            () => void send(pending);

  // 7. Contrat rendu à la vue
  return {
    isNew,
    isSaved: project !== null || wasSaved,
    form,
    update,
    saved,
    pending,
    canAddPhoto: slots > 0 && !isBusy,
    addPhotos: (chosen: File[]) => {
      setNotice(chosen.length > slots ? "tooMany" : null);
      setPhotos((all) => [
        ...all,
        ...toPhotos(chosen.slice(0, Math.max(0, slots))),
      ]);
    },
    discardPhoto: (photoId: string) =>
      setPhotos((all) => all.filter((photo) => photo.id !== photoId)),
    removeImage: (imageId: string) => void removeImage(imageId),
    deleting,
    retryPhoto: (photo: PendingPhoto) => void send([photo]),
    hasFailed: failed.length > 0,
    canAddLink: form.draft.links.length < PORTFOLIO_LIMITS.links,
    problems: showProblems ? problems : { title: false, links: [] },
    /** Une photo en échec ne repart que par « Renvoyer ». */
    submit: () =>
      void send(pending.filter((photo) => photo.status !== "failed")),
    /** La réalisation est là, des photos manquent : terminer quand même. */
    finishWithout: () => {
      dispatch(projectSubmitted(isNew ? "add" : "edit"));
      onDone(projectId);
    },
    phase,
    isBusy,
    notice,
    isAsking,
    askDelete: () => setIsAsking(true),
    keep: () => {
      setIsAsking(false);
      setFailed(null);
    },
    remove: () => void remove(),
    isDeleting,
    errorMessage: failure
      ? portfolioErrorMessage(failure.error, formatMessage)
      : null,
    retry,
  };
}

export type ProjectFormBehavior = ReturnType<typeof useProjectForm>;
