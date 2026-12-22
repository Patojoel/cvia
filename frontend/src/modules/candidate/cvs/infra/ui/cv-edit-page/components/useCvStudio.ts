import { useRef, useState } from "react";
import { useBlocker, useLocation, useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { CvDocument } from "../../../../models/CvDocument";
import {
  changedSection,
  editorRequestOf,
  usableUnsavedCv,
  type EditedSection,
} from "../../../../models/cvEditing";
import type { GlobalCv } from "../../../../models/GlobalCv";
import { editGlobalCvAsync } from "../../../../usecases/edit-global-cv/EditGlobalCvAsync";
import { useGetMyGlobalCvQuery } from "../../../api/cvsApi";
import { cvsLocalStorage } from "../../../storage/cvsLocalStorage";
import type { ImprovableSection } from "../../../../models/cvImprovement";
import { cvsErrorMessage } from "../../cvsErrorMessage";
import { useCvImprove } from "../../cv-improve/useCvImprove";

type Tab = "edit" | "preview";
type SaveState = "idle" | "saving" | "conflict" | "error";

/**
 * UC-036 : le CV se modifie avec son aperçu en direct, puis s'enregistre au
 * toucher d'« Enregistrer », qui ramène au CV. Pendant la saisie, une copie
 * reste sur le téléphone ; quitter avec des changements demande quoi faire.
 */
export function useCvStudio(initial: GlobalCv) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, language } = useI18n();
  const location = useLocation();

  // 2. Lectures
  const query = useGetMyGlobalCvQuery();
  const paper = useCvPaperSettings();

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
    language: paper.options?.language ?? defaultCvLanguage(language),
    onKeep: change,
    initialSections: request.improve,
  });

  const save = async (): Promise<boolean> => {
    setState("saving");
    setError(null);
    const result = await dispatch(editGlobalCvAsync({ document, version }));
    if (editGlobalCvAsync.fulfilled.match(result)) {
      cvsLocalStorage.clearUnsaved(initial.id);
      setVersion(result.payload.version);
      setBaseline(document);
      setState("idle");
      return true;
    }
    const refusal = result.payload ?? { kind: "unknown" as const };
    setError(refusal);
    setState(refusal.code === "CONCURRENCY_CONFLICT" ? "conflict" : "error");
    return false;
  };

  const saveAndClose = async () => {
    if (!(await save())) return;
    leaving.current = true;
    void navigate(candidatePaths.globalCv, { state: { saved: true } });
  };

  // 7. Contrat rendu à la vue
  return {
    document,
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
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    save: () => void saveAndClose(),
    close: () => void navigate(candidatePaths.globalCv),
    /** Conflit : on reprend la version enregistrée par l'autre appareil. */
    reload: async () => {
      const fresh = await query.refetch();
      if (fresh.data) {
        cvsLocalStorage.clearUnsaved(initial.id);
        setVersion(fresh.data.version);
        setBaseline(fresh.data.document);
        setDocument(fresh.data.document);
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
