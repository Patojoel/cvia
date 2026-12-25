import { useEffect, useState } from "react";

import { Mascot, type MascotMood } from "@/components/mascot";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

/** Une attente très courte ne montre rien : la mascotte arrive après 0,3 s, sans clignoter. */
const APPEAR =
  "animate-in duration-300 fade-in delay-300 fill-mode-backwards motion-reduce:duration-1";

/** Une barre sans fin connue : ça avance. */
export function LoadingBar({ className }: { className?: string }) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "block h-2 w-36 overflow-hidden rounded-full bg-muted",
        className,
      )}
    >
      <span className="block h-full w-2/5 animate-loading-bar rounded-full bg-highlight motion-reduce:w-3/5 motion-reduce:animate-none" />
    </span>
  );
}

/**
 * Un écran entier qui attend : la mascotte, ce qui se passe, et une barre. Le
 * texte dit l'action, jamais « Chargement ».
 */
export function PageLoader({
  label,
  hint,
  mood = "walk",
}: {
  label: string;
  hint?: string;
  mood?: MascotMood;
}) {
  return (
    <section
      role="status"
      aria-busy="true"
      className={cn(
        "flex min-h-72 flex-1 flex-col items-center justify-center gap-3 px-4 py-8 text-center",
        APPEAR,
      )}
    >
      <Mascot mood={mood} className="w-36" />
      <p className="text-xl leading-tight font-bold text-balance">{label}</p>
      {hint && <p className="text-sm text-muted-foreground">{hint}</p>}
      <LoadingBar className="mt-1" />
    </section>
  );
}

/** Au-delà, la mascotte regarde sa montre et le dit : on n'est pas oublié. */
const LONG_WAIT_MS = 20_000;

/** Une tâche qui dure (l'IA lit ou écrit) : l'attitude dit le travail, puis la patience. */
export function TaskLoader({
  label,
  hint,
  mood,
}: {
  label: string;
  hint: string;
  mood: MascotMood;
}) {
  const { formatMessage } = useI18n();
  const [isLong, setIsLong] = useState(false);
  useEffect(() => {
    const id = window.setTimeout(() => setIsLong(true), LONG_WAIT_MS);
    return () => window.clearTimeout(id);
  }, []);
  return (
    <PageLoader
      mood={isLong ? "wait" : mood}
      label={isLong ? formatMessage({ id: "loading.almost" }) : label}
      hint={
        isLong ? `${formatMessage({ id: "loading.almostHint" })} ${hint}` : hint
      }
    />
  );
}

/** L'application s'ouvre : la même image que `index.html`, avant que l'écran soit prêt. */
export function AppLoader() {
  const { formatMessage } = useI18n();
  return (
    <div
      role="status"
      className="flex min-h-dvh flex-col items-center justify-center gap-3 bg-background p-4 text-center"
    >
      <Mascot mood="walk" className="w-40" />
      <p className="text-xl font-bold">
        {formatMessage({ id: "loading.app" })}
      </p>
      <LoadingBar />
    </div>
  );
}

/** Une partie de l'écran qui attend, pendant que le reste sert déjà. */
export function BlockLoader({
  label,
  mood = "read",
  className,
}: {
  label: string;
  mood?: MascotMood;
  className?: string;
}) {
  return (
    <div
      role="status"
      aria-busy="true"
      className={cn(
        "surface flex items-center gap-3 px-3 py-2",
        APPEAR,
        className,
      )}
    >
      <Mascot mood={mood} className="w-16" />
      <div className="flex min-w-0 flex-col gap-2">
        <p className="leading-tight font-semibold">{label}</p>
        <LoadingBar />
      </div>
    </div>
  );
}

/** À la place d'une page de CV : la mascotte l'écrit. Trop petite pour un texte, elle reste seule. */
export function PaperLoader({ className }: { className?: string }) {
  const { formatMessage } = useI18n();
  return (
    <div
      role="status"
      aria-busy="true"
      className={cn(
        "@container flex aspect-[595/842] w-full items-center justify-center rounded-lg border bg-card",
        className,
      )}
    >
      <div
        className={cn(
          "flex flex-col items-center gap-2 p-2 text-center",
          APPEAR,
        )}
      >
        <Mascot mood="write" className="w-12 @min-[12rem]:w-28" />
        <p className="text-sm font-semibold @max-[12rem]:sr-only">
          {formatMessage({ id: "loading.cvDraw" })}
        </p>
      </div>
    </div>
  );
}
