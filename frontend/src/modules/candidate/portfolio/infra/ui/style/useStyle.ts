import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { SITE_TEXTS } from "@/modules/public/portfolio-site/infra/ui/site/siteTexts";
import {
  SITE_PALETTES,
  SITE_TEMPLATES,
  TEMPLATE_STYLES,
  type SitePalette,
  type SiteTemplate,
} from "@/modules/public/portfolio-site/models/siteStyle";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { withTemplate } from "../../../models/Portfolio";
import { styleChoice, type StyleChoice } from "../../../models/templateChoice";
import { savePortfolioAsync } from "../../../usecases/save-portfolio/SavePortfolioAsync";
import { PortfolioFactory } from "../../repo/factory/PortfolioFactory";
import { portfolioErrorMessage } from "../portfolioErrorMessage";
import type { MySiteBehavior } from "../useMySite";

/** UC-116 R3, UC-117 R3 : modèle et couleur ; l'aperçu change au toucher. */
export function useStyle(mine: MySiteBehavior, onSaved: () => void) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local : `null` tant que rien n'est touché.
  const [picked, setPicked] = useState<StyleChoice | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [failed, setFailed] = useState<{
    intent: "style" | "journey";
    error: ErrorState;
  } | null>(null);

  // 5. Dérivées
  const { portfolio, jobTitle } = mine;
  const choice = styleChoice(picked, portfolio, jobTitle);
  const texts = SITE_TEXTS[mine.language];
  const name = (id: string) => texts[id] ?? "";

  // 6. Actions
  const save = async (intent: "style" | "journey") => {
    if (!portfolio) return;
    setIsSaving(true);
    setFailed(null);
    const result = await dispatch(
      savePortfolioAsync(
        PortfolioFactory.toSaveCommand(portfolio, intent, choice),
      ),
    );
    setIsSaving(false);
    if (savePortfolioAsync.rejected.match(result))
      setFailed({ intent, error: result.payload ?? { kind: "unknown" } });
    else onSaved();
  };

  // 7. Contrat rendu à la vue
  return {
    preview: mine.preview({ look: choice, examples: true }),
    templateName: name(TEMPLATE_STYLES[choice.template].nameId),
    templates: SITE_TEMPLATES.map((value) => ({
      value,
      name: name(TEMPLATE_STYLES[value].nameId),
      jobs: name(TEMPLATE_STYLES[value].jobsId),
      colors:
        SITE_PALETTES[
          value === choice.template
            ? choice.palette
            : TEMPLATE_STYLES[value].palette
        ],
      isSelected: value === choice.template,
    })),
    palettes: (Object.keys(SITE_PALETTES) as SitePalette[]).map((value) => ({
      value,
      name: name(SITE_PALETTES[value].nameId),
      colors: SITE_PALETTES[value],
      isSelected: value === choice.palette,
    })),
    pickTemplate: (template: SiteTemplate) =>
      setPicked(withTemplate(choice, template)),
    pickPalette: (palette: SitePalette) => setPicked({ ...choice, palette }),
    save: (intent: "style" | "journey") => void save(intent),
    isSaving,
    errorMessage: failed
      ? portfolioErrorMessage(failed.error, formatMessage)
      : null,
    retry:
      failed && canRetry(failed.error)
        ? () => void save(failed.intent)
        : undefined,
  };
}

export type StyleBehavior = ReturnType<typeof useStyle>;
