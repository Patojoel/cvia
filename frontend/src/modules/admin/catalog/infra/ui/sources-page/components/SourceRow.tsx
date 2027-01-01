import { ChevronRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { listRowClassName } from "@/components/ui/list-group";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { adminPaths } from "../../../../../routes/adminRoutes";
import { siteHost, type JobSource } from "../../../../models/JobCatalog";
import { SourceHealthLine } from "../../components/SourceHealthLine";
import { SOURCE_STEP_LOOKS } from "../../components/sourceStepLooks";

/** Un site de la liste. Son nom vient d'un fichier : du texte, rien d'autre. */
export function SourceRow({
  source,
  countryCode,
}: {
  source: JobSource;
  countryCode: string;
}) {
  const { formatMessage } = useI18n();
  const { icon: Icon, tone, className } = SOURCE_STEP_LOOKS[source.step];

  return (
    <li className="not-last:border-b">
      <Link
        to={adminPaths.source(countryCode, source.id)}
        className={cn(listRowClassName, "hover:bg-muted/60")}
      >
        <Icon aria-hidden="true" className={`size-5 shrink-0 ${className}`} />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="line-clamp-2 text-sm font-medium wrap-anywhere">
            {source.name}
          </span>
          <span className="line-clamp-1 text-xs wrap-anywhere text-muted-foreground">
            {source.category || siteHost(source.siteUrl)}
          </span>
          <SourceHealthLine source={source} />
        </span>
        <Pill tone={tone}>
          {formatMessage({ id: `admin.catalog.step.${source.step}` })}
        </Pill>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-muted-foreground"
        />
      </Link>
    </li>
  );
}
