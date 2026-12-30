import { useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  CHANGE_GROUPS,
  groupOf,
  keepOriginals,
  presentChanges,
  reasonOf,
  type ChangeGroup,
  type TailoringChange,
} from "../../../models/Tailoring";
import { editTailoredCvAsync } from "../../../usecases/edit-tailored-cv/EditTailoredCvAsync";
import { useGetMyTailoredCvQuery } from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

const keyOf = (change: TailoringChange) =>
  `${change.section}:${change.entry}:${change.after.join("|")}`;

/**
 * UC-069 R10, R11 : l'avant et l'après de chaque changement, avec sa raison.
 * « Garder l'ancien » est gratuit et ne s'enregistre qu'à la fin.
 */
export function useTailoringChangesPage() {
  // 1. Paramètres et outils
  const { tailoredCvId = "" } = useParams();
  const [search, setSearch] = useSearchParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyTailoredCvQuery(tailoredCvId);
  const paper = useCvPaperSettings();
  const cv = query.data;
  const document = cv?.document ?? null;
  const original = cv?.original ?? null;

  // 3. État local
  const [refused, setRefused] = useState<readonly string[]>([]);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const changes = document ? presentChanges(document, cv?.changes ?? []) : [];
  const refusedChanges = changes.filter((change) =>
    refused.includes(keyOf(change)),
  );
  const result =
    document && original
      ? keepOriginals(document, original, refusedChanges)
      : document;
  const asked = CHANGE_GROUPS.find((name) => name === search.get("part"));
  const group: ChangeGroup =
    asked ?? (changes[0] ? groupOf(changes[0].section) : "top");
  const cvHref = candidatePaths.tailoredCv(tailoredCvId);

  const lines = changes
    .filter((change) => groupOf(change.section) === group)
    .map((change) => {
      const key = keyOf(change);
      return {
        key,
        change,
        reason: reasonOf(change),
        isRefused: refused.includes(key),
        toggle: () =>
          setRefused((old) =>
            old.includes(key)
              ? old.filter((other) => other !== key)
              : [...old, key],
          ),
      };
    });
  // Les missions se lisent poste par poste.
  const entries = [...new Set(lines.map((line) => line.change.entry))];
  const blocks = entries.map((entry) => ({
    entry,
    place:
      group === "experience" && document
        ? [
            document.experiences[entry]?.company,
            document.experiences[entry]?.city,
          ]
            .filter(Boolean)
            .join(", ")
        : null,
    lines: lines.filter((line) => line.change.entry === entry),
  }));

  // 5. Actions
  const save = async () => {
    if (!cv || !result || refusedChanges.length === 0) {
      void navigate(cvHref);
      return;
    }
    setSaving(true);
    setError(null);
    const outcome = await dispatch(
      editTailoredCvAsync({
        tailoredCvId,
        version: cv.version,
        document: result,
      }),
    );
    setSaving(false);
    if (editTailoredCvAsync.fulfilled.match(outcome)) void navigate(cvHref);
    else setError(outcome.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !cv,
    error: query.error,
    retry: () => void query.refetch(),
    isRetrying: query.isFetching,
    cvHref,
    isEmpty: changes.length === 0,
    group,
    selectGroup: (value: string) =>
      setSearch({ part: value }, { replace: true }),
    blocks,
    keptCount: refusedChanges.length,
    saving,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    save: () => void save(),
    retryAction: error && canRetry(error) ? () => void save() : undefined,
    paper: {
      document: result,
      options:
        paper.options && cv
          ? { ...paper.options, language: cv.language }
          : null,
      style: paper.style,
      photoVersion: paper.photoVersion,
    },
  };
}

export type TailoringChangesPageBehavior = ReturnType<
  typeof useTailoringChangesPage
>;
export type ChangeLine =
  TailoringChangesPageBehavior["blocks"][number]["lines"][number];
