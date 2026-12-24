import { mergeProps } from "@base-ui/react/merge-props";
import { useRender } from "@base-ui/react/use-render";
import type { LucideIcon } from "lucide-react";
import type { ComponentProps } from "react";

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
};

/** Tuile : un `<button>`, ou un lien avec `render={<Link to="…" />}`. */
function Tile({
  icon: Icon,
  tone,
  label,
  detail,
  className,
  render,
  ...props
}: TileProps) {
  return useRender({
    defaultTagName: "button",
    render,
    props: mergeProps<"button">(
      {
        // Un lien n'a pas de `type` : seulement le bouton par défaut.
        ...(render ? {} : { type: "button" as const }),
        className: cn(
          "flex min-h-21 min-w-0 flex-col items-center justify-center gap-1 rounded-[0.875rem] px-0.5 py-2 text-center text-sm font-semibold text-foreground outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 disabled:opacity-50 aria-pressed:bg-secondary",
          className,
        ),
        children: (
          <>
            <Icon
              aria-hidden="true"
              strokeWidth={1.8}
              className={cn("size-7.5 shrink-0", tileToneClassName[tone])}
            />
            <span className="max-w-full leading-tight">{label}</span>
            {detail ? (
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
