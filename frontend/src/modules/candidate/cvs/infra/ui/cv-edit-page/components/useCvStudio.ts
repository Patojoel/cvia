import { skipToken } from "@reduxjs/toolkit/query";
import { useRef, useState } from "react";
import { useBlocker, useLocation, useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { useApplyResume } from "../../../../../applications/infra/ui/components/useApplyResume";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { CvDocument } from "../../../../models/CvDocument";
import {
  changedSection,
  editorRequestOf,
  usableUnsavedCv,
  type EditedSection,
} from "../../../../models/cvEditing";
import { hasLinkProblem } from "../../../../models/cvLinks";
import type { GlobalCv } from "../../../../models/GlobalCv";
import type { TailoredCv } from "../../../../models/TailoredCv";
import { editGlobalCvAsync } from "../../../../usecases/edit-global-cv/EditGlobalCvAsync";
import { editTailoredCvAsync } from "../../../../usecases/edit-tailored-cv/EditTailoredCvAsync";
import { useGetMyGlobalCvQuery } from "../../../api/cvsApi";
import { useGetMyTailoredCvQuery } from "../../../api/tailoredCvsApi";
import { cvsLocalStorage } from "../../../storage/cvsLocalStorage";
import type { ImprovableSection } from "../../../../models/cvImprovement";
import { cvsErrorMessage } from "../../cvsErrorMessage";
import { useCvImprove } from "../../cv-improve/useCvImprove";

type Tab = "edit" | "preview";

/** Le CV que l'éditeur modifie : le CV global (UC-036) ou un CV adapté prêt (UC-064). */
export type StudioTarget =
  | { kind: "global"; cv: GlobalCv }
  | { kind: "tailored"; cv: TailoredCv & { document: CvDocument } };

/** Résultat d'un enregistrement : la nouvelle version, ou le refus. */
type Saved = { ok: true; version: number } | { ok: false; error: ErrorState };
/** `links` : un lien refusé (UC-108 R1), à corriger avant d'enregistrer. */
type SaveState = "idle" | "saving" | "conflict" | "error" | "links";

/**
 * UC-036 : le CV se modifie avec son aperçu en direct, puis s'enregistre au
 * toucher d'« Enregistrer », qui ramène au CV. Pendant la saisie, une copie
 * reste sur le téléphone ; quitter avec des changements demande quoi faire.
 * UC-064 : le même éditeur pour un CV adapté ; l'enregistrement crée une
 * version (UC-065) et ramène au CV adapté, qui propose de remonter au CV
 * global ce qui y manque (UC-066).
 */
export function useCvStudio(target: StudioTarget) {
  const initial = target.cv;
  const isTailored = target.kind === "tailored";
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, language } = useI18n();
  const location = useLocation();
  const resume = useApplyResume();

  // 2. Lectures : le CV relu après un conflit.
  const globalQuery = useGetMyGlobalCvQuery(isTailored ? skipToken : undefined);
  const tailoredQuery = useGetMyTailoredCvQuery(
    isTailored ? initial.id : skipToken,
  );
  const paper = useCvPaperSettings();
  // Un CV adapté s'affiche et s'améliore dans sa langue (UC-060 R7).
  const cvLanguage =
    target.kind === "tailored"
      ? target.cv.language
      : (paper.options?.language ?? defaultCvLanguage(language));
  const backHref = resume.keep(
    isTailored
      ? candidatePaths.tailoredCv(initial.id)
      : candidatePaths.globalCv,
  );

  // 3. État local : la copie reprise du téléphone, ou le CV enregistré.
  const [restored] = useState(() =>
    usableUnsavedCv(cvsLocalStorage.readUnsaved(initial.id), initial.version),
  );
  const [document, setDocument] = useState<CvDocument>(
    restored ?? initial.document,
  );
  const [baseline, setBaseline] = useState<CvDocument>(initial.document);
  const [version, setVersion] = useState(initial.version);
  const [highlight, setHighlight] = useState<EditedSection | null>(null);
  const [tab, setTab] = useState<Tab>("edit");
  const [state, setState] = useState<SaveState>("idle");
  const [error, setError] = useState<ErrorState | null>(null);
  const dirty = document !== baseline;
  // Lu par le garde de navigation (hors rendu) : vrai après un enregistrement réussi.
  const leaving = useRef(false);

  // 6. Garde : quitter avec des changements non enregistrés.
  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      !leaving.current &&
      document !== baseline &&
      currentLocation.pathname !== nextLocation.pathname,
  );

  // 5. Actions
  const change = (next: CvDocument) => {
    setHighlight(changedSection(document, next));
    setDocument(next);
    cvsLocalStorage.writeUnsaved(initial.id, { version, document: next });
  };

  // Arrivée depuis un conseil (section à ouvrir) ou une amélioration demandée (UC-047).
  const [request] = useState(() => editorRequestOf(location.state));
  const improve = useCvImprove({
    document,
    language: cvLanguage,
    onKeep: change,
    initialSections: request.improve,
    tailoredCvId: isTailored ? initial.id : undefined,
  });

  const send = async (): Promise<Saved> => {
    if (isTailored) {
      const result = await dispatch(
        editTailoredCvAsync({ tailoredCvId: initial.id, document, version }),
      );
      return editTailoredCvAsync.fulfilled.match(result)
        ? { ok: true, version: result.payload.version }
        : { ok: false, error: result.payload ?? { kind: "unknown" } };
    }
    const result = await dispatch(editGlobalCvAsync({ document, version }));
    return editGlobalCvAsync.fulfilled.match(result)
      ? { ok: true, version: result.payload.version }
      : { ok: false, error: result.payload ?? { kind: "unknown" } };
  };

  const save = async (): Promise<boolean> => {
    if (hasLinkProblem(document.links)) {
      setState("links");
      setTab("edit");
      return false;
    }
    setState("saving");
    setError(null);
    const result = await send();
    if (result.ok) {
      cvsLocalStorage.clearUnsaved(initial.id);
      setVersion(result.version);
      setBaseline(document);
      setState("idle");
      return true;
    }
    setError(result.error);
    setState(
      result.error.code === "CONCURRENCY_CONFLICT" ? "conflict" : "error",
    );
    return false;
  };

  const saveAndClose = async () => {
    if (!(await save())) return;
    leaving.current = true;
    void navigate(backHref, { state: { saved: true } });
  };

  // Le message part dès que le lien est corrigé ou retiré.
  const linksToFix = state === "links" && hasLinkProblem(document.links);

  // 7. Contrat rendu à la vue
  return {
    isTailored,
    document,
    cvLanguage,
    change,
    openSections: request.open,
    improve,
    improveSection: (section: ImprovableSection) => improve.open([section]),
    highlight,
    paper,
    restored: restored !== null,
    tab,
    showEdit: () => setTab("edit"),
    showPreview: () => setTab("preview"),
    chooseTab: (value: string) =>
      setTab(value === "preview" ? "preview" : "edit"),
    dirty,
    saving: state === "saving",
    saveState: state,
    linksToFix,
    errorMessage: linksToFix
      ? formatMessage({ id: "cvs.links.toFix" })
      : error
        ? cvsErrorMessage(error, formatMessage)
        : null,
    save: () => void saveAndClose(),
    retryAction:
      state === "error" && canRetry(error)
        ? () => void saveAndClose()
        : undefined,
    close: () => void navigate(backHref),
    /** Conflit : on reprend la version enregistrée par l'autre appareil. */
    reload: async () => {
      const fresh = isTailored
        ? (await tailoredQuery.refetch()).data
        : (await globalQuery.refetch()).data;
      if (fresh?.document) {
        cvsLocalStorage.clearUnsaved(initial.id);
        setVersion(fresh.version);
        setBaseline(fresh.document);
        setDocument(fresh.document);
        setError(null);
        setState("idle");
      }
    },
    leave: {
      isAsking: blocker.state === "blocked",
      stay: () => blocker.reset?.(),
      saveAndLeave: async () => {
        if (await save()) {
          leaving.current = true;
          blocker.proceed?.();
        } else {
          blocker.reset?.();
        }
      },
      discard: () => {
        cvsLocalStorage.clearUnsaved(initial.id);
        leaving.current = true;
        blocker.proceed?.();
      },
    },
  };
}

export type CvStudioBehavior = ReturnType<typeof useCvStudio>;
