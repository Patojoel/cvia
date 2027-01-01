import { ScrollTextIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { SourceCardProps } from "../useSourcePage";
import { ControlCard } from "./ControlCard";

/** R6 à R9 : ce que disent les conditions d'utilisation. */
export function TermsCard({ page, source }: SourceCardProps) {
  const { formatMessage, formatDate } = useI18n();
  const { terms } = source;
  const isRefused =
    terms?.verdict === "forbidden" || terms?.verdict === "link_required";

  return (
    <ControlCard
      state={isRefused ? "refused" : terms ? "done" : "todo"}
      title={formatMessage({ id: "admin.source.terms" })}
    >
      <p className="text-sm">
        {formatMessage({
          id: `admin.source.terms.${terms?.verdict ?? "none"}`,
        })}
      </p>
      {terms?.note && (
        <p className="text-sm whitespace-pre-wrap wrap-anywhere">
          {terms.note}
        </p>
      )}
      {terms && (
        <p className="text-xs wrap-anywhere text-muted-foreground">
          {formatMessage({
            id: "admin.source.terms.readBy",
            values: {
              name: terms.reviewerName,
              date: formatDate(terms.reviewedOn, {
                dateStyle: "medium",
                timeZone: "UTC",
              }),
            },
          })}
        </p>
      )}
      <Button variant="outline" onClick={() => page.open("terms")}>
        <ScrollTextIcon aria-hidden="true" />
        {formatMessage({ id: "admin.source.terms.write" })}
      </Button>
    </ControlCard>
  );
}
