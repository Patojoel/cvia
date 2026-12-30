import { GiftIcon } from "lucide-react";
import { useId, type ReactNode } from "react";

/** Une bonne nouvelle sur les crédits offerts : ce qu'on a, puis quoi en faire. */
export function GiftCard({
  title,
  body,
  note,
  children,
}: {
  title: string;
  body?: string;
  note?: string;
  /** L'action, s'il y en a une. */
  children?: ReactNode;
}) {
  const titleId = useId();

  return (
    <section aria-labelledby={titleId} className="surface flex gap-3 p-3">
      <GiftIcon
        aria-hidden="true"
        className="size-7.5 shrink-0 text-tile-gold"
      />
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <h2 id={titleId} className="text-base font-semibold">
          {title}
        </h2>
        {body && <p className="text-sm text-muted-foreground">{body}</p>}
        {note && <p className="text-sm text-muted-foreground">{note}</p>}
        {children && <div className="mt-2 flex">{children}</div>}
      </div>
    </section>
  );
}
