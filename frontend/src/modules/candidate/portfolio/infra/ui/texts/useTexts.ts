import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import {
  PORTFOLIO_LIMITS,
  SITE_SECTIONS,
  toggleSection,
  type SiteSection,
} from "../../../models/Portfolio";
import { savePortfolioAsync } from "../../../usecases/save-portfolio/SavePortfolioAsync";
import { PortfolioFactory } from "../../repo/factory/PortfolioFactory";
import { portfolioLocalStorage } from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";
import type { MySiteBehavior } from "../useMySite";

type TextField = "headline" | "intro";

/**
 * UC-117 R3 : la phrase d'accueil, la présentation et les rubriques. Les textes
 * sont copiés sur le téléphone tant qu'ils ne sont pas enregistrés.
 */
export function useTexts(mine: MySiteBehavior, onSaved: () => void) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Accès
  const userId = useGetMeQuery().data?.id ?? "anonymous";

  // 3. État local
  const [input, setInput] = useState<Partial<Record<TextField, string>>>({});
  const [hidden, setHidden] = useState<SiteSection[] | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 5. Dérivées
  const { portfolio } = mine;
  const valueOf = (field: TextField) =>
    input[field] ??
    portfolioLocalStorage.readText(userId, field) ??
    portfolio?.[field] ??
    "";
  const headline = valueOf("headline");
  const intro = valueOf("intro");
  const hiddenSections = hidden ?? portfolio?.hiddenSections ?? [];

  // 6. Actions
  const change = (field: TextField, value: string) => {
    setInput((current) => ({ ...current, [field]: value }));
    portfolioLocalStorage.writeText(
      userId,
      field,
      value === portfolio?.[field] ? null : value,
    );
  };
  const save = async () => {
    if (!portfolio) return;
    setIsSaving(true);
    setError(null);
    const command = PortfolioFactory.toSaveCommand(portfolio, "texts", {
      headline,
      intro,
      hiddenSections,
    });
    const result = await dispatch(savePortfolioAsync(command));
    setIsSaving(false);
    if (savePortfolioAsync.rejected.match(result)) {
      setError(result.payload ?? { kind: "unknown" });
      return;
    }
    // Retouché pendant l'envoi : la saisie et son brouillon restent.
    for (const field of ["headline", "intro"] as const)
      if (
        portfolioLocalStorage.readText(userId, field)?.trim() === command[field]
      )
        portfolioLocalStorage.writeText(userId, field, null);
    onSaved();
  };

  // 7. Contrat rendu à la vue
  return {
    headline,
    intro,
    summary: mine.globalCv?.document.summary ?? "",
    job: mine.jobTitle,
    limits: PORTFOLIO_LIMITS,
    changeHeadline: (value: string) => change("headline", value),
    changeIntro: (value: string) => change("intro", value),
    sections: SITE_SECTIONS.map((value) => ({
      value,
      isShown: !hiddenSections.includes(value),
    })),
    toggle: (section: SiteSection) =>
      setHidden(toggleSection({ hiddenSections }, section).hiddenSections),
    save: () => void save(),
    isSaving,
    errorMessage: error ? portfolioErrorMessage(error, formatMessage) : null,
    retry: canRetry(error) ? () => void save() : undefined,
  };
}

export type TextsBehavior = ReturnType<typeof useTexts>;
