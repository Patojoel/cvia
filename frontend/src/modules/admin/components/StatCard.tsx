import type { ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

/** Un chiffre et ce qu'il compte. */
export function StatCard({
  label,
  value,
  muted = false,
  className,
  children,
}: {
  label: string;
  value: string;
  /** Pas de valeur à lire : le texte s'efface devant les vrais chiffres. */
  muted?: boolean;
  className?: string;
  children?: ReactNode;
}) {
  return (
    <div className={cn("surface flex flex-col gap-1 p-3", className)}>
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd
        className={cn(
          "text-lg leading-tight font-semibold break-words",
          muted && "text-base font-medium text-muted-foreground",
        )}
      >
        {value}
      </dd>
      {children && (
        <dd className="flex flex-col gap-1 text-xs text-muted-foreground">
          {children}
        </dd>
      )}
    </div>
  );
}
