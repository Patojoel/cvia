import { mergeProps } from "@base-ui/react/merge-props";
import { useRender } from "@base-ui/react/use-render";
import type { LucideIcon } from "lucide-react";
import type { ComponentProps } from "react";

import { MascotFace } from "@/components/mascot";
import { cn } from "@/shared/lib/utils";

import { tileToneClassName, type TileTone } from "./tile-tone";

/** Grille d'actions : 3 tuiles par ligne dans une carte. */
function TileGrid({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="tile-grid"
      className={cn("surface grid grid-cols-3 gap-1 p-1.5", className)}
      {...props}
    />
  );
}

type TileProps = useRender.ComponentProps<"button"> & {
  icon: LucideIcon;
  tone: TileTone;
  label: string;
  /** Une précision courte : l'état, le contenu ou le prix. */
  detail?: string;
  /** L'action est en cours : la mascotte prend la place de l'icône, et ce texte celle du libellé. */
  pendingLabel?: string | false | null;
};

/** Tuile : un `<button>`, ou un lien avec `render={<Link to="…" />}`. */
function Tile({
  icon: Icon,
  tone,
  label,
  detail,
  pendingLabel,
  className,
  render,
  disabled,
  ...props
}: TileProps) {
  const isPending = !!pendingLabel;
  return useRender({
    defaultTagName: "button",
    render,
    props: mergeProps<"button">(
      {
        // Un lien n'a pas de `type` : seulement le bouton par défaut.
        ...(render
          ? {}
          : { type: "button" as const, disabled: disabled || isPending }),
        "aria-busy": isPending || undefined,
        className: cn(
          "flex min-h-21 min-w-0 flex-col items-center justify-center gap-1 rounded-[0.875rem] px-0.5 py-2 text-center text-sm font-semibold text-foreground outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 disabled:not-aria-busy:opacity-50 aria-pressed:bg-secondary",
          className,
        ),
        children: (
          <>
            {isPending ? (
              <MascotFace className="size-10" />
            ) : (
              <Icon
                aria-hidden="true"
                strokeWidth={1.8}
                className={cn("size-7.5 shrink-0", tileToneClassName[tone])}
              />
            )}
            <span aria-live="polite" className="max-w-full leading-tight">
              {pendingLabel || label}
            </span>
            {detail && !isPending ? (
              <span className="max-w-full text-xs leading-tight font-normal text-muted-foreground">
                {detail}
              </span>
            ) : null}
          </>
        ),
      },
      props,
    ),
    state: { slot: "tile" },
  });
}

export { Tile, TileGrid };
