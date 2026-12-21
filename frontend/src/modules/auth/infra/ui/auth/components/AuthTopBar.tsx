import { ArrowLeftIcon } from "lucide-react";
import type { ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { LanguageToggle } from "@/components/ui/language-toggle";
import { ThemeToggle } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

interface AuthTopBarProps {
  onBack?: () => void;
  /** Actions avant la langue et le thème (ex. « Passer »). */
  actions?: ReactNode;
  className?: string;
}

/**
 * Barre du haut des écrans de connexion, sur toute la largeur, bas arrondi.
 * Le contenu qui suit remonte sous les arrondis avec `AUTH_UNDER_TOP_BAR`.
 * En thème sombre, elle reste sombre (surface des cartes), comme le reste de l'écran.
 */
/** Couleur des boutons posés dans la barre (clair : sur la couleur principale ; sombre : sur la surface). */
export const AUTH_TOP_BAR_BUTTON =
  "text-primary-foreground hover:bg-primary-foreground/15 hover:text-primary-foreground aria-expanded:bg-primary-foreground/15 dark:text-foreground dark:hover:bg-accent dark:hover:text-foreground dark:aria-expanded:bg-accent";

export function AuthTopBar({ onBack, actions, className }: AuthTopBarProps) {
  const { formatMessage } = useI18n();

  return (
    <header
      className={cn(
        "sticky top-0 z-30 flex h-16 shrink-0 items-center gap-1 rounded-b-3xl bg-primary px-2 text-primary-foreground shadow-md md:px-6 dark:border-b dark:border-border dark:bg-card dark:text-foreground",
        className,
      )}
    >
      {onBack && (
        <Button
          variant="ghost"
          size="icon"
          onClick={onBack}
          aria-label={formatMessage({ id: "auth.back" })}
          className={AUTH_TOP_BAR_BUTTON}
        >
          <ArrowLeftIcon aria-hidden="true" />
        </Button>
      )}
      <span
        className={cn(
          "flex items-center gap-2 text-base font-semibold",
          !onBack && "pl-2",
        )}
      >
        <img src="/favicon.svg" alt="" className="size-7" />
        {formatMessage({ id: "app.name" })}
      </span>
      <div className="ml-auto flex items-center">
        {actions}
        <LanguageToggle className={AUTH_TOP_BAR_BUTTON} />
        <ThemeToggle className={AUTH_TOP_BAR_BUTTON} />
      </div>
    </header>
  );
}

/** Le contenu sous la barre remonte de la hauteur des arrondis (1,5 rem). */
export const AUTH_UNDER_TOP_BAR = "-mt-6";
