import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  canAddProject,
  cleanDraft,
  draftOf,
  draftProblems,
  isSameDraft,
  PORTFOLIO_LIMITS,
  type ProjectDraft,
} from "../../../models/Portfolio";
import { deletePortfolioProjectAsync } from "../../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { savePortfolioProjectAsync } from "../../../usecases/save-portfolio-project/SavePortfolioProjectAsync";
import { useGetMyPortfolioQuery } from "../../api/portfolioApi";
import {
  portfolioLocalStorage,
  type ProjectForm,
} from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";

/**
 * UC-101 : un projet. La saisie est copiée sur le téléphone à chaque frappe :
 * quitter l'écran ou perdre le réseau ne la perd pas.
 */
export function useProjectPage(projectId: string) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Accès
  const me = useGetMeQuery();
  const userId = me.data?.id ?? "anonymous";

  // 3. État local
  const [form, setForm] = useState<ProjectForm | null>(null);
  const [showProblems, setShowProblems] = useState(false);
  const [pending, setPending] = useState<"save" | "delete" | null>(null);
  const [isAsking, setIsAsking] = useState(false);
  const [justSaved, setJustSaved] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Lectures
  const query = useGetMyPortfolioQuery();

  // 5. Dérivées
  const portfolio = query.isError ? undefined : query.data;
  const project =
    portfolio?.projects.find((item) => item.id === projectId) ?? null;
  const saved = draftOf(project);
  if (form === null && portfolio && !me.isLoading)
    setForm(
      portfolioLocalStorage.readProject(userId, projectId) ?? {
        draft: saved,
        notes: "",
        descriptionId: null,
      },
    );
  const problems = form
    ? draftProblems(form.draft)
    : { title: false, links: [] };
  const isChanged = !!form && !isSameDraft(form.draft, saved);

  // 6. Actions
  const keep = (next: ProjectForm, against: ProjectDraft) =>
    portfolioLocalStorage.writeProject(
      userId,
      projectId,
      isSameDraft(next.draft, against) && !next.descriptionId ? null : next,
    );
  // À partir de la saisie du moment : une réponse arrivée plus tard n'écrase pas la frappe.
  const update = (patch: Partial<ProjectForm>) => {
    setJustSaved(false);
    setForm((current) => {
      if (!current) return current;
      const next = { ...current, ...patch };
      keep(next, saved);
      return next;
    });
  };

  const save = async () => {
    if (!form) return;
    setShowProblems(true);
    if (problems.title || problems.links.length > 0) return;
    const draft = cleanDraft(form.draft);
    setPending("save");
    setError(null);
    const result = await dispatch(
      savePortfolioProjectAsync({ projectId, ...draft }),
    );
    setPending(null);
    if (savePortfolioProjectAsync.rejected.match(result)) {
      setError(result.payload ?? { kind: "unknown" });
      return;
    }
    setForm((current) => {
      if (!current) return current;
      // Retouché pendant l'envoi : la saisie reste, à enregistrer encore.
      const next = isSameDraft(current.draft, draft)
        ? { ...current, draft }
        : current;
      keep(next, draft);
      return next;
    });
    setShowProblems(false);
    setJustSaved(true);
    portfolioLocalStorage.forgetNewProject(userId, projectId);
  };

  const remove = async () => {
    setPending("delete");
    setError(null);
    const result = await dispatch(deletePortfolioProjectAsync({ projectId }));
    setPending(null);
    if (deletePortfolioProjectAsync.rejected.match(result)) {
      setError(result.payload ?? { kind: "unknown" });
      return;
    }
    portfolioLocalStorage.writeProject(userId, projectId, null);
    void navigate(candidatePaths.portfolio, { replace: true });
  };

  // 7. Contrat rendu à la vue
  return {
    projectId,
    form,
    update,
    isLoading: query.isLoading || (!!portfolio && form === null),
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isSaved: project !== null,
    images: project?.images ?? [],
    isFull: !project && !!portfolio && !canAddProject(portfolio),
    problems: showProblems ? problems : { title: false, links: [] },
    isChanged,
    justSaved,
    canAddLink: (form?.draft.links.length ?? 0) < PORTFOLIO_LIMITS.links,
    save: () => void save(),
    isSaving: pending === "save",
    isAsking,
    askDelete: () => setIsAsking(true),
    setAsking: setIsAsking,
    remove: () => void remove(),
    isDeleting: pending === "delete",
    backHref: candidatePaths.portfolio,
    errorMessage: error ? portfolioErrorMessage(error, formatMessage) : null,
  };
}

export type ProjectPageBehavior = ReturnType<typeof useProjectPage>;
