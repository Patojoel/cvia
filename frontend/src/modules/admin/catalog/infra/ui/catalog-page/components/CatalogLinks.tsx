import { ChartColumnIcon, ChevronRightIcon, FileXIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminPaths } from "../../../../../routes/adminRoutes";

const LINKS = [
  {
    to: adminPaths.searchReport,
    id: "admin.report.title",
    helpId: "admin.report.help",
    icon: ChartColumnIcon,
  },
  {
    to: adminPaths.catalogPostings,
    id: "admin.postings.title",
    helpId: "admin.postings.help",
    icon: FileXIcon,
  },
] as const;

/** Le rapport et le retrait d'une annonce, à un geste de la liste des pays. */
export function CatalogLinks() {
  const { formatMessage } = useI18n();
  return (
    <ListGroup>
      {LINKS.map(({ to, id, helpId, icon: Icon }) => (
        <li key={to} className="not-last:border-b">
          <Link to={to} className={listRowClassName}>
            <Icon
              aria-hidden="true"
              className="size-5 shrink-0 text-tile-blue"
            />
            <span className="flex min-w-0 flex-1 flex-col">
              <span className="text-sm font-medium">
                {formatMessage({ id })}
              </span>
              <span className="text-xs text-muted-foreground">
                {formatMessage({ id: helpId })}
              </span>
            </span>
            <ChevronRightIcon
              aria-hidden="true"
              className="size-5 shrink-0 text-muted-foreground"
            />
          </Link>
        </li>
      ))}
    </ListGroup>
  );
}
