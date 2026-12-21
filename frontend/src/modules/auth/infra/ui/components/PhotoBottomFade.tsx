import { cn } from "@/shared/lib/utils";

interface PhotoBottomFadeProps {
  /** Couleur dans laquelle la photo se fond : celle du fond juste en dessous. */
  tone: "primary" | "background" | "dark";
  /** Part de la photo couverte, depuis le bas. */
  className?: string;
}

const toneClassName = {
  primary: "to-primary",
  background: "to-background",
  dark: "to-black/80",
} as const;

/**
 * Bas de photo légèrement flouté : le flou monte progressivement (masque),
 * puis la photo se fond dans la couleur du dessous. À poser dans un parent
 * `relative`, au-dessus de l'image.
 */
export function PhotoBottomFade({ tone, className }: PhotoBottomFadeProps) {
  return (
    <div
      aria-hidden="true"
      className={cn(
        "pointer-events-none absolute inset-x-0 bottom-0 h-2/5",
        className,
      )}
    >
      <div className="absolute inset-0 backdrop-blur-[3px] [mask-image:linear-gradient(to_bottom,transparent,black_70%)]" />
      <div className="absolute inset-x-0 bottom-0 h-1/2 backdrop-blur-[6px] [mask-image:linear-gradient(to_bottom,transparent,black)]" />
      <div
        className={cn(
          "absolute inset-0 bg-linear-to-b from-transparent",
          toneClassName[tone],
        )}
      />
    </div>
  );
}
