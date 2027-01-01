import { PencilIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { isReadableMode } from "../../../../models/SourceControl";
import type { SourceCardProps } from "../useSourcePage";
import { ControlCard } from "./ControlCard";
import { SourceFacts } from "./SourceFacts";

/** R6 : où sont les offres et comment on les lit. Tout réglage du fichier importé se voit ici. */
export function AccessCard({ page, source }: SourceCardProps) {
  const { formatMessage } = useI18n();
  const { listUrl, mode, platform, linkFilter, requestBody } = source.access;

  return (
    <ControlCard
      state={listUrl && isReadableMode(mode) ? "done" : "todo"}
      title={formatMessage({ id: "admin.source.access" })}
    >
      <SourceFacts
        facts={[
          {
            label: formatMessage({ id: "admin.source.listUrl" }),
            value: listUrl ?? formatMessage({ id: "admin.source.unknown" }),
          },
          {
            label: formatMessage({ id: "admin.source.mode" }),
            value: formatMessage({
              id: `admin.source.mode.${mode ?? "none"}`,
            }),
          },
          {
            label: formatMessage({ id: "admin.source.platform" }),
            value: platform,
          },
          {
            label: formatMessage({ id: "admin.source.linkFilter" }),
            value: linkFilter,
          },
          {
            label: formatMessage({ id: "admin.source.requestBody" }),
            value: requestBody,
          },
        ]}
      />
      <Button variant="outline" onClick={() => page.open("access")}>
        <PencilIcon aria-hidden="true" />
        {formatMessage({ id: "admin.source.edit" })}
      </Button>
    </ControlCard>
  );
}
