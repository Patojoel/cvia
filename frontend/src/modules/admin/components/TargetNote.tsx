import { CircleAlertIcon, CircleCheckIcon } from "lucide-react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** La cible d'un indicateur, et si elle est atteinte (forme, couleur et mot). */
export function TargetNote({
  text,
  reached,
}: {
  text: string;
  reached: boolean | null;
}) {
  const { formatMessage } = useI18n();
  const Icon = reached ? CircleCheckIcon : CircleAlertIcon;
  return (
    <span className="flex items-start gap-1">
      {reached !== null && (
        <Icon
          role="img"
          aria-label={formatMessage({
            id: reached ? "admin.target.reached" : "admin.target.missed",
          })}
          className={
            reached
              ? "size-4 shrink-0 text-success"
              : "size-4 shrink-0 text-warning"
          }
        />
      )}
      {text}
    </span>
  );
}
