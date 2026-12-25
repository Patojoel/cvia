import { BellIcon, ChevronRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ListRowBody, listRowClassName } from "@/components/ui/list-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";

/** Entrée vers les alertes, à placer dans une `ListGroup` (profil). */
export function AlertsRow() {
  const { formatMessage } = useI18n();

  return (
    <li className="border-t">
      <Link to={candidatePaths.alerts} className={listRowClassName}>
        <ListRowBody
          icon={BellIcon}
          iconTone="orange"
          title={formatMessage({ id: "alerts.row.title" })}
          description={formatMessage({ id: "alerts.row.hint" })}
          trailing={
            <ChevronRightIcon
              className="size-5 shrink-0 text-muted-foreground"
              aria-hidden="true"
            />
          }
        />
      </Link>
    </li>
  );
}
