import type { LucideIcon } from "lucide-react";
import type { ComponentProps, ReactNode } from "react";

import { MascotFace } from "@/components/mascot";
import type { PaginationBehavior } from "@/shared/hooks/usePaging";
import { cn } from "@/shared/lib/utils";

import { Paged } from "./pagination";
import { tileToneClassName, type TileTone } from "./tile-tone";

/**
 * Liste groupée, comme les réglages d'un téléphone : un titre de section,
 * puis des lignes de 52 px dans une carte, et ses pages quand elle est longue.
 */
function ListGroup({
  title,
  children,
  className,
  pagination,
}: {
  title?: string;
  children: ReactNode;
  className?: string;
  pagination?: PaginationBehavior;
}) {
  return (
    <section className={cn("space-y-2", className)}>
      {title ? <h2 className="px-1 text-base font-semibold">{title}</h2> : null}
      <Paged
        pagination={pagination}
        className="surface overflow-hidden"
        barClassName="border-t px-2 py-1.5"
      >
        <ul>{children}</ul>
      </Paged>
    </section>
  );
}

/** Classe d'une ligne cliquable, pour un `<button>` ou un déclencheur de menu. */
const listRowClassName =
  "flex min-h-13 w-full items-center gap-3 px-3 py-2 text-left outline-none focus-visible:bg-muted enabled:hover:bg-muted/60 disabled:cursor-not-allowed";

interface ListRowBodyProps {
  icon: LucideIcon;
  title: string;
  /** Explication sous le titre : ce que fait la ligne, ou pourquoi elle est indisponible. */
  description?: string;
  /** Valeur actuelle, à droite (ex. « Français »). */
  value?: string;
  /** Élément à droite (chevron…). */
  trailing?: ReactNode;
  tone?: "default" | "destructive";
  /** Couleur de l'icône, pour repérer la ligne d'un coup d'œil. */
  iconTone?: TileTone;
}

/** Contenu d'une ligne : icône, titre, explication, valeur. */
function ListRowBody({
  icon: Icon,
  title,
  description,
  value,
  trailing,
  tone = "default",
  iconTone,
}: ListRowBodyProps) {
  return (
    <>
      <Icon
        aria-hidden="true"
        className={cn(
          "size-5 shrink-0",
          tone === "destructive"
            ? "text-destructive"
            : iconTone
              ? tileToneClassName[iconTone]
              : "text-muted-foreground",
        )}
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span
          className={cn(
            "text-sm font-medium",
            tone === "destructive" && "text-destructive",
          )}
        >
          {title}
        </span>
        {description ? (
          <span className="text-xs text-muted-foreground">{description}</span>
        ) : null}
      </span>
      {value ? (
        <span className="shrink-0 text-sm text-muted-foreground">{value}</span>
      ) : null}
      {trailing}
    </>
  );
}

type ListRowProps = ListRowBodyProps & {
  /** L'action est en cours : la mascotte et ce texte remplacent la ligne. */
  pendingLabel?: string | false | null;
} & Omit<ComponentProps<"button">, "title" | "value">;

/** Ligne cliquable d'une `ListGroup`. */
function ListRow({
  icon,
  title,
  description,
  value,
  trailing,
  tone,
  iconTone,
  pendingLabel,
  disabled,
  className,
  ...props
}: ListRowProps) {
  const isPending = !!pendingLabel;
  return (
    <li className="not-last:border-b">
      <button
        type="button"
        aria-busy={isPending || undefined}
        disabled={disabled || isPending}
        className={cn(listRowClassName, className)}
        {...props}
      >
        {isPending ? (
          <>
            <MascotFace className="-mx-1" />
            <span aria-live="polite" className="text-sm font-medium">
              {pendingLabel}
            </span>
          </>
        ) : (
          <ListRowBody
            icon={icon}
            title={title}
            description={description}
            value={value}
            trailing={trailing}
            tone={tone}
            iconTone={iconTone}
          />
        )}
      </button>
    </li>
  );
}

export { ListGroup, ListRow, ListRowBody, listRowClassName };
