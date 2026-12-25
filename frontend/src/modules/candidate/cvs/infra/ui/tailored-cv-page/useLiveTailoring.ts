import { useEffect, useState } from "react";

import type { CvDocument } from "../../../models/CvDocument";
import type { TailoredCv } from "../../../models/TailoredCv";
import {
  currentStage,
  LAST_BEAT,
  presentChanges,
  TAILORING_STAGES,
  type TailoringChange,
} from "../../../models/Tailoring";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";

const BEAT_MS = 1500;

const prefersReducedMotion = () =>
  window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/**
 * UC-069 R9 : l'adaptation en direct. Pendant l'écriture, les étapes réelles et
 * le CV d'origine ; une fois le CV prêt, ses changements se dévoilent partie par
 * partie. Le texte n'arrive qu'avec le CV prêt et payé. Un CV déjà prêt à
 * l'ouverture montre directement son résultat.
 */
export function useLiveTailoring(cv: TailoredCv | undefined) {
  const [isWatching, setIsWatching] = useState(false);
  const [beat, setBeat] = useState(0);
  // Une traduction n'a pas d'adaptation à suivre : sa mascotte suffit.
  const isWriting = cv?.status === "generating" && !cv.isTranslation;
  if (isWriting && !isWatching) setIsWatching(true);

  const isRevealing =
    isWatching && cv?.status === "ready" && !!cv.document && !!cv.original;
  const isDone = isRevealing && beat >= LAST_BEAT;

  useEffect(() => {
    if (!isRevealing || beat >= LAST_BEAT) return;
    const id = window.setTimeout(
      () => setBeat(prefersReducedMotion() ? LAST_BEAT : beat + 1),
      prefersReducedMotion() ? 0 : BEAT_MS,
    );
    return () => window.clearTimeout(id);
  }, [isRevealing, beat]);

  const globalCv = useGetMyGlobalCvQuery(undefined, { skip: !isWriting }).data;

  if (!cv || (!isWriting && !isRevealing)) return null;

  const changes: TailoringChange[] = cv.document
    ? presentChanges(cv.document, cv.changes)
    : [];
  const original: CvDocument | null = cv.original ?? globalCv?.document ?? null;
  return {
    phase: isWriting ? "writing" : isDone ? "done" : "revealing",
    stage: isWriting ? currentStage(cv.steps) : "review",
    /** Combien d'étapes sont finies, sur quatre. */
    doneSteps: isWriting
      ? TAILORING_STAGES.indexOf(currentStage(cv.steps))
      : Math.min(beat, LAST_BEAT) + (isDone ? 1 : 0),
    beat: isWriting ? -1 : beat,
    original,
    document: cv.document,
    changes,
    replay: () => setBeat(0),
    /** Passer au résultat, sans attendre la fin. */
    close: () => {
      setIsWatching(false);
      window.scrollTo(0, 0);
    },
  } as const;
}

export type LiveTailoringBehavior = NonNullable<
  ReturnType<typeof useLiveTailoring>
>;
