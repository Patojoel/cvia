import { BanIcon, ExternalLinkIcon } from "lucide-react";

import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { siteHost } from "../../../../models/JobCatalog";
import { SourceHealthLine } from "../../components/SourceHealthLine";
import { SOURCE_STEP_LOOKS } from "../../components/sourceStepLooks";
import type { SourceCardProps } from "../useSourcePage";

/** L'étape, depuis quand, pourquoi, et ce qu'il reste à faire. */
export function StateCard({ page, source }: SourceCardProps) {
  const { formatMessage, formatDate } = useI18n();
  const { icon: Icon, tone, className } = SOURCE_STEP_LOOKS[source.step];

  return (
    <div className="surface flex flex-col gap-2 p-3">
      <div className="flex items-center gap-2">
        <Icon aria-hidden="true" className={`size-5 shrink-0 ${className}`} />
        <Pill tone={tone}>
          {formatMessage({ id: `admin.catalog.step.${source.step}` })}
        </Pill>
        <span className="text-xs text-muted-foreground">
          {formatMessage({
            id: "admin.source.since",
            values: {
              date: formatDate(source.stepSince, { dateStyle: "medium" }),
            },
          })}
        </span>
      </div>
      {source.reason && (
        <p className="text-sm wrap-anywhere">{source.reason}</p>
      )}
      <SourceHealthLine source={source} className="text-sm" />
      {page.isRefused ? (
        <>
          <p role="alert" className="text-sm font-medium text-destructive">
            {formatMessage({
              id: `admin.source.refusal.${source.refusals[0]!}`,
            })}
          </p>
          <Button variant="destructive" onClick={() => page.open("discard")}>
            <BanIcon aria-hidden="true" />
            {formatMessage({ id: "admin.source.discard" })}
          </Button>
        </>
      ) : (
        !page.isDiscarded &&
        source.missing.length > 0 && (
          <div className="text-sm">
            <p>{formatMessage({ id: "admin.source.missing" })}</p>
            <ul className="list-disc pl-5">
              {source.missing.map((check) => (
                <li key={check}>
                  {formatMessage({ id: `admin.source.missing.${check}` })}
                </li>
              ))}
            </ul>
          </div>
        )
      )}
      {page.siteLink && (
        <a
          href={page.siteLink}
          target="_blank"
          rel="noopener noreferrer"
          className={buttonVariants({ variant: "outline" })}
        >
          <ExternalLinkIcon aria-hidden="true" />
          <span className="truncate">
            {formatMessage({
              id: "admin.source.open",
              values: { site: siteHost(page.siteLink) },
            })}
          </span>
        </a>
      )}
    </div>
  );
}
