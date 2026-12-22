import type { LucideIcon } from "lucide-react";
import type { ComponentProps, ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Liste groupée, comme les réglages d'un téléphone : un titre de section,
 * puis des lignes de 56 px dans une carte.
 */
function ListGroup({
  title,
  children,
  className,
}: {
  title?: string;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section className={cn("space-y-2", className)}>
      {title ? (
        <h2 className="px-1 font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
          {title}
        </h2>
      ) : null}
      <ul className="overflow-hidden rounded-xl border bg-card">{children}</ul>
    </section>
  );
}

/** Classe d'une ligne cliquable, pour un `<button>` ou un déclencheur de menu. */
const listRowClassName =
  "flex min-h-14 w-full items-center gap-3 px-4 py-3 text-left outline-none focus-visible:bg-muted enabled:hover:bg-muted/60 disabled:cursor-not-allowed";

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
}

/** Contenu d'une ligne : icône, titre, explication, valeur. */
function ListRowBody({
  icon: Icon,
  title,
  description,
  value,
  trailing,
  tone = "default",
}: ListRowBodyProps) {
  return (
    <>
      <Icon
        aria-hidden="true"
        className={cn(
          "size-5 shrink-0",
          tone === "destructive" ? "text-destructive" : "text-muted-foreground",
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

type ListRowProps = ListRowBodyProps &
  Omit<ComponentProps<"button">, "title" | "value">;

/** Ligne cliquable d'une `ListGroup`. */
function ListRow({
  icon,
  title,
  description,
  value,
  trailing,
  tone,
  className,
  ...props
}: ListRowProps) {
  return (
    <li className="not-last:border-b">
      <button
        type="button"
        className={cn(listRowClassName, className)}
        {...props}
      >
        <ListRowBody
          icon={icon}
          title={title}
          description={description}
          value={value}
          trailing={trailing}
          tone={tone}
        />
      </button>
    </li>
  );
}

export { ListGroup, ListRow, ListRowBody, listRowClassName };
