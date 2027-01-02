import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";
import { useRef, type ReactNode } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";
import type { PaginationBehavior } from "@/shared/hooks/usePaging";
import { pageLinks } from "@/shared/utils/pagination";

import { Button } from "./button";
import { SelectOptions } from "./select";

/**
 * Les pages d'une liste, sur les boutons et la liste de choix de Base UI.
 * Téléphone : précédente, « Page 2 sur 5 », suivante. Ordinateur : ce qui est
 * montré, le nombre de lignes, puis les numéros.
 */
function Pagination({
  slice,
  size,
  sizes,
  onPage,
  onSize,
  className,
}: PaginationBehavior & { className?: string }) {
  const { formatMessage } = useI18n();
  const { page, pageCount, from, to, total } = slice;

  return (
    <nav
      data-slot="pagination"
      aria-label={formatMessage({ id: "pagination.label" })}
      className={cn(
        "flex flex-wrap items-center justify-center gap-x-3 gap-y-2 md:justify-between",
        className,
      )}
    >
      <div className="flex items-center gap-3 max-md:hidden">
        <SelectOptions
          aria-label={formatMessage({ id: "pagination.size" })}
          value={String(size)}
          onChange={(picked) => onSize(Number(picked))}
          className="h-11 w-auto min-w-36 text-sm"
          options={sizes.map((option) => ({
            value: String(option),
            label: formatMessage({
              id: "pagination.sizeOption",
              values: { size: option },
            }),
          }))}
        />
        <span className="text-sm text-muted-foreground tabular-nums">
          {formatMessage({
            id: "pagination.range",
            values: { from, to, total },
          })}
        </span>
      </div>

      {pageCount > 1 && (
        <div className="flex items-center gap-1 max-md:w-full max-md:justify-between">
          <Button
            variant="ghost"
            size="icon"
            aria-label={formatMessage({ id: "pagination.previous" })}
            disabled={page === 1}
            onClick={() => onPage(page - 1)}
          >
            <ChevronLeftIcon aria-hidden="true" />
          </Button>
          <span
            aria-live="polite"
            className="text-sm font-medium tabular-nums md:hidden"
          >
            {formatMessage({
              id: "pagination.pageOf",
              values: { page, count: pageCount },
            })}
          </span>
          {pageLinks(page, pageCount).map((link, index) =>
            link === "gap" ? (
              <span
                key={`gap-${index}`}
                aria-hidden="true"
                className="w-6 text-center text-muted-foreground max-md:hidden"
              >
                …
              </span>
            ) : (
              <Button
                key={link}
                variant={link === page ? "default" : "ghost"}
                size="icon"
                aria-label={formatMessage({
                  id: "pagination.page",
                  values: { page: link },
                })}
                aria-current={link === page ? "page" : undefined}
                className="text-sm tabular-nums max-md:hidden"
                onClick={() => onPage(link)}
              >
                {link}
              </Button>
            ),
          )}
          <Button
            variant="ghost"
            size="icon"
            aria-label={formatMessage({ id: "pagination.next" })}
            disabled={page === pageCount}
            onClick={() => onPage(page + 1)}
          >
            <ChevronRightIcon aria-hidden="true" />
          </Button>
        </div>
      )}
    </nav>
  );
}

/** Hauteur de l'en-tête fixe d'`AppShell`. */
const HEADER_PX = 72;

/**
 * Une liste et ses pages. Changer de page ramène au début de la liste ; une
 * liste qui tient sur la plus petite page n'a pas de boutons.
 */
function Paged({
  pagination,
  children,
  className,
  barClassName,
}: {
  pagination: PaginationBehavior | undefined;
  children: ReactNode;
  className?: string;
  barClassName?: string;
}) {
  const top = useRef<HTMLDivElement>(null);
  const hasPages =
    !!pagination && pagination.slice.total > (pagination.sizes[0] ?? 0);

  return (
    <div ref={top} className={cn("scroll-mt-28", className)}>
      {children}
      {hasPages && (
        <Pagination
          {...pagination}
          onPage={(page) => {
            pagination.onPage(page);
            // Rien ne bouge si le début est déjà visible, sous l'en-tête fixe.
            if ((top.current?.getBoundingClientRect().top ?? 0) < HEADER_PX)
              top.current?.scrollIntoView({ block: "start" });
          }}
          className={cn(
            pagination.slice.pageCount === 1 && "max-md:hidden",
            barClassName,
          )}
        />
      )}
    </div>
  );
}

export { Paged, Pagination };
