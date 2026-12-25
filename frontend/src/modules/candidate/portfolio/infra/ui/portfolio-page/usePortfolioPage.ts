import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { useGetMyGlobalCvQuery } from "@/modules/candidate/cvs/infra/api/cvsApi";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useListMyPublicLinksQuery } from "../../../../sharing/infra/api/sharingApi";
import { findLink } from "../../../../sharing/models/PublicLink";
import {
  canAddProject,
  PORTFOLIO_LIMITS,
  type PortfolioTemplate,
} from "../../../models/Portfolio";
import { savePortfolioAsync } from "../../../usecases/save-portfolio/SavePortfolioAsync";
import { useGetMyPortfolioQuery } from "../../api/portfolioApi";
import { portfolioLocalStorage } from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";

/** E23, UC-101 : le modèle, la présentation, les projets et le lien public. */
export function usePortfolioPage() {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Accès
  const userId = useGetMeQuery().data?.id ?? "anonymous";

  // 3. État local
  const [introInput, setIntroInput] = useState<string | null>(null);
  const [pending, setPending] = useState<PortfolioTemplate | "intro" | null>(
    null,
  );
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Lectures
  const query = useGetMyPortfolioQuery();
  const globalCv = useGetMyGlobalCvQuery();
  const links = useListMyPublicLinksQuery();

  // 5. Dérivées
  const portfolio = query.isError ? undefined : query.data;
  const savedIntro = portfolio?.intro ?? "";
  const intro =
    introInput ?? portfolioLocalStorage.readIntro(userId) ?? savedIntro;

  // 6. Actions
  const save = async (
    what: PortfolioTemplate | "intro",
    template: PortfolioTemplate,
    text: string,
  ) => {
    setPending(what);
    setError(null);
    const result = await dispatch(
      savePortfolioAsync({ template, intro: text }),
    );
    setPending(null);
    if (savePortfolioAsync.rejected.match(result))
      setError(result.payload ?? { kind: "unknown" });
    else if (what === "intro") {
      // Retouché pendant l'envoi : la saisie et son brouillon restent.
      if (portfolioLocalStorage.readIntro(userId)?.trim() === text)
        portfolioLocalStorage.writeIntro(userId, null);
      setIntroInput((current) =>
        current !== null && current.trim() !== text ? current : text,
      );
    }
  };

  // 7. Contrat rendu à la vue
  return {
    portfolio,
    isLoading: query.isLoading,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    needsCv: globalCv.error?.code === "GLOBAL_CV_NOT_FOUND",
    cvHref: candidatePaths.globalCv,
    template:
      pending && pending !== "intro"
        ? pending
        : (portfolio?.template ?? "general"),
    chooseTemplate: (template: PortfolioTemplate) => {
      if (portfolio && !pending && template !== portfolio.template)
        void save(template, template, portfolio.intro);
    },
    intro,
    changeIntro: (value: string) => {
      setIntroInput(value);
      portfolioLocalStorage.writeIntro(
        userId,
        value === savedIntro ? null : value,
      );
    },
    isIntroChanged: intro.trim() !== savedIntro,
    isSavingIntro: pending === "intro",
    saveIntro: () => {
      if (portfolio) void save("intro", portfolio.template, intro.trim());
    },
    errorMessage: error ? portfolioErrorMessage(error, formatMessage) : null,
    maxProjects: PORTFOLIO_LIMITS.projects,
    canAdd: portfolio ? canAddProject(portfolio) : false,
    addProject: () =>
      void navigate(
        candidatePaths.portfolioProject(
          portfolioLocalStorage.newProjectId(userId),
        ),
      ),
    hasLink:
      links.data === undefined
        ? null
        : findLink(links.data, { kind: "portfolio", tailoredCvId: null }) !==
          null,
  };
}

export type PortfolioPageBehavior = ReturnType<typeof usePortfolioPage>;
