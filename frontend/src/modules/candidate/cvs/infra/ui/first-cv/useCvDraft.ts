import { useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import type { CvDocument } from "../../../models/CvDocument";
import type { FirstCvStep } from "../../../models/firstCvFlow";
import type { CvDraft } from "../../../models/GlobalCv";
import { saveCvDraftAsync } from "../../../usecases/save-cv-draft/SaveCvDraftAsync";
import { useGetMyCvDraftQuery } from "../../api/cvsApi";

/**
 * UC-038 R3 : les réponses du premier CV. Le brouillon se copie une fois, puis
 * vit ici : on passe tout de suite à la question suivante et l'enregistrement
 * suit, une étape après l'autre. Réseau coupé : on continue, l'étape suivante
 * renvoie tout.
 */
export function useCvDraft() {
  // 1. Outils
  const dispatch = useAppDispatch();

  // 3. État local
  const [document, setDocument] = useState<CvDocument | null>(null);
  const [loaded, setLoaded] = useState<CvDraft | null>(null);
  const [isUnsaved, setIsUnsaved] = useState(false);
  const pending = useRef<Promise<void>>(Promise.resolve());
  const lastTurn = useRef(0);

  // 2. Lecture : le chargeur de la page l'a déjà demandée.
  const query = useGetMyCvDraftQuery(undefined, { skip: document !== null });
  if (document === null && query.data && !query.isFetching) {
    setDocument(query.data.document);
    setLoaded(query.data);
  }

  // 5. Actions
  const save = (next: CvDocument, step: FirstCvStep): Promise<void> => {
    const turn = ++lastTurn.current;
    pending.current = pending.current.then(async () => {
      // Une réponse plus récente attend : elle contient celle-ci.
      if (turn !== lastTurn.current) return;
      const result = await dispatch(saveCvDraftAsync({ document: next, step }));
      setIsUnsaved(saveCvDraftAsync.rejected.match(result));
    });
    return pending.current;
  };

  return {
    document,
    setDocument,
    /** Le brouillon tel qu'il a été lu : l'étape de reprise en vient, jamais de la frappe. */
    loaded,
    isUnsaved,
    save,
    /** À attendre avant de quitter le parcours. */
    whenSaved: () => pending.current,
    isError: document === null && query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type CvDraftBehavior = ReturnType<typeof useCvDraft>;
