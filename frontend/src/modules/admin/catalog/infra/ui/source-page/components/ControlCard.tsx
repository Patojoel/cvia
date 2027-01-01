import {
  CircleAlertIcon,
  CircleCheckIcon,
  CircleDashedIcon,
  type LucideIcon,
} from "lucide-react";
import type { ReactNode } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** `refused` : la réponse est connue, et elle interdit la lecture. */
export type CheckState = "done" | "todo" | "refused";

const LOOKS: Record<CheckState, { icon: LucideIcon; className: string }> = {
  done: { icon: CircleCheckIcon, className: "text-success" },
  todo: { icon: CircleDashedIcon, className: "text-muted-foreground" },
  refused: { icon: CircleAlertIcon, className: "text-destructive" },
};

/** Une des réponses du contrôle : ce qu'on sait, puis le geste qui la donne. */
export function ControlCard({
  state,
  title,
  children,
}: {
  state: CheckState;
  title: string;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  const { icon: Icon, className } = LOOKS[state];

  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="flex items-center gap-2 text-base font-semibold">
        <Icon
          role="img"
          aria-label={formatMessage({ id: `admin.source.check.${state}` })}
          className={`size-5 shrink-0 ${className}`}
        />
        {title}
      </h2>
      {children}
    </section>
  );
}
