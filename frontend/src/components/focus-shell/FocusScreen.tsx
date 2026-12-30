import { ChevronLeftIcon, XIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { focusButtonClassName } from "./focusButton";

/**
 * Un écran de parcours : l'en-tête bleu (nom de l'application, titre, étapes,
 * sortie), le contenu, puis les actions. Téléphone : les étapes passent sous le
 * titre et défilent avec la page. Ordinateur : tout tient sur une ligne.
 */
export function FocusScreen({
  title,
  subtitle,
  back,
  steps,
  quit,
  menu,
  actions,
  children,
}: {
  title: string;
  /** Sous le titre : de quoi on parle (l'employeur). */
  subtitle?: string;
  /** Un parcours à étapes : revenir à celle d'avant, à la place du logo. */
  back?: { label: string; onClick: () => void };
  /** Les étapes numérotées (`StepRail`). */
  steps?: ReactNode;
  /** La croix : où elle mène, et ce qu'elle dit (« vos réponses sont gardées »). */
  quit?: { href: string; label: string };
  /** À gauche de la croix : langue, déconnexion. */
  menu?: ReactNode;
  /** Le bas de l'écran (`FocusActions`). */
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <>
      <header
        className={cn(
          "sticky top-0 z-20 bg-header pt-[env(safe-area-inset-top)] text-header-foreground",
          !steps && "max-md:rounded-b-3xl",
        )}
      >
        <div className="mx-auto flex min-h-15 w-full max-w-5xl items-center gap-3 px-3 md:min-h-18 md:px-6">
          {back ? (
            <button
              type="button"
              aria-label={back.label}
              title={back.label}
              onClick={back.onClick}
              className={cn(
                focusButtonClassName,
                "rounded-full bg-header-muted",
              )}
            >
              <ChevronLeftIcon aria-hidden="true" />
            </button>
          ) : (
            <img
              src="/favicon.svg"
              alt={formatMessage({ id: "app.name" })}
              className="size-9 rounded-xl"
            />
          )}
          <div className="min-w-0 flex-1 md:max-w-64 md:flex-none">
            <h1 className="truncate font-heading text-[1.0625rem] md:text-lg">
              {title}
            </h1>
            {subtitle && (
              <p className="truncate text-sm text-header-foreground/80">
                {subtitle}
              </p>
            )}
          </div>
          <div className="mx-auto w-full max-w-xl max-md:hidden">{steps}</div>
          <div className="flex shrink-0 items-center gap-1">
            {menu}
            {quit && (
              <Link
                to={quit.href}
                aria-label={quit.label}
                title={quit.label}
                className={focusButtonClassName}
              >
                <XIcon aria-hidden="true" />
              </Link>
            )}
          </div>
        </div>
      </header>
      {steps && (
        <div className="rounded-b-3xl bg-header px-3 pt-1 pb-3.5 text-header-foreground md:hidden">
          {steps}
        </div>
      )}
      <main className="mx-auto flex w-full min-w-0 max-w-5xl flex-1 flex-col gap-3 overflow-x-clip px-3 pt-3 pb-4 md:gap-4 md:px-6 md:pt-8 md:pb-10">
        {children}
      </main>
      {actions}
    </>
  );
}
