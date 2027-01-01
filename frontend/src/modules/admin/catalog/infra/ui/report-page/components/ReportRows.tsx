import type { ReactNode } from "react";

/** Une carte de lignes « nom, nombre », comme un ticket. */
export function ReportRows({
  title,
  rows,
  children,
}: {
  title: string;
  rows: readonly { label: string; value: string; help?: string }[];
  children?: ReactNode;
}) {
  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base font-semibold wrap-anywhere">{title}</h2>
      <dl className="flex flex-col text-sm">
        {rows.map(({ label, value, help }) => (
          <div
            key={label}
            className="flex items-baseline justify-between gap-3 border-b py-2 last:border-b-0 last:pb-0"
          >
            <dt className="min-w-0 wrap-anywhere text-muted-foreground">
              {label}
              {help && <span className="block text-xs">{help}</span>}
            </dt>
            <dd className="shrink-0 font-semibold tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>
      {children}
    </section>
  );
}
