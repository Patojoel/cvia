import { Progress as ProgressPrimitive } from "@base-ui/react/progress";

import { cn } from "@/shared/lib/utils";

/** `success` et `warning` : pour un score (voir `scoreTone`). */
const indicatorTones = {
  primary: "bg-primary",
  success: "bg-success",
  warning: "bg-highlight",
} as const;

/** Barre de progression (étapes, envoi d'un fichier, tâche IA). */
function Progress({
  className,
  children,
  tone = "primary",
  ...props
}: ProgressPrimitive.Root.Props & { tone?: keyof typeof indicatorTones }) {
  return (
    <ProgressPrimitive.Root
      data-slot="progress"
      className={cn("flex flex-col gap-2", className)}
      {...props}
    >
      {children}
      <ProgressPrimitive.Track
        data-slot="progress-track"
        className="h-2 w-full overflow-hidden rounded-full bg-muted"
      >
        <ProgressPrimitive.Indicator
          data-slot="progress-indicator"
          className={cn(
            "h-full rounded-full transition-[width] duration-300",
            indicatorTones[tone],
          )}
        />
      </ProgressPrimitive.Track>
    </ProgressPrimitive.Root>
  );
}

function ProgressLabel({ className, ...props }: ProgressPrimitive.Label.Props) {
  return (
    <ProgressPrimitive.Label
      data-slot="progress-label"
      className={cn("text-xs font-medium text-muted-foreground", className)}
      {...props}
    />
  );
}

export { Progress, ProgressLabel };
