import { ChevronRightIcon, TriangleAlertIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminPaths } from "../../../../../routes/adminRoutes";
import type { Todo } from "../../../../models/NightReport";

/** UC-122 R6 : ce qui demande un geste, en haut ; sans rien à faire, l'écran le dit. */
export function TodoList({ todo }: { todo: readonly Todo[] }) {
  const { formatMessage } = useI18n();
  if (todo.length === 0)
    return (
      <p className="surface p-3 text-sm">
        {formatMessage({ id: "admin.todo.none" })}
      </p>
    );

  return (
    <ListGroup title={formatMessage({ id: "admin.todo.title" })}>
      {todo.map((item) => (
        <TodoRow
          key={`${item.kind}-${item.sourceId ?? item.countryCode ?? ""}`}
          item={item}
        />
      ))}
    </ListGroup>
  );
}

function TodoRow({ item }: { item: Todo }) {
  const { formatMessage, formatDate } = useI18n();
  const countryName = useCountryName();
  const country = item.countryCode ? countryName(item.countryCode) : "";
  const to =
    item.countryCode && item.sourceId
      ? adminPaths.source(item.countryCode, item.sourceId)
      : item.countryCode
        ? adminPaths.countrySources(item.countryCode)
        : adminPaths.searchReport;

  return (
    <li className="not-last:border-b">
      <Link to={to} className={listRowClassName}>
        <TriangleAlertIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-warning"
        />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="line-clamp-2 text-sm font-medium wrap-anywhere">
            {formatMessage({
              id: `admin.todo.${item.kind}`,
              values: { site: item.sourceName ?? "", country },
            })}
          </span>
          <span className="text-xs text-muted-foreground">
            {item.problem &&
              `${formatMessage({ id: `admin.source.problem.${item.problem}` })} `}
            {item.lastReadOn
              ? formatMessage({
                  id: "admin.source.lastRead",
                  values: {
                    date: formatDate(item.lastReadOn, { dateStyle: "medium" }),
                  },
                })
              : formatMessage({ id: `admin.todo.${item.kind}.help` })}
          </span>
        </span>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-muted-foreground"
        />
      </Link>
    </li>
  );
}
