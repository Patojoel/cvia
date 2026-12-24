import { ChevronRightIcon, SendIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useOfferApplication } from "./useOfferApplication";

/** Sur une offre prête : postuler, ou retrouver la candidature déjà envoyée. */
export function ApplyCard({ offerId }: { offerId: string }) {
  const { formatMessage } = useI18n();
  const application = useOfferApplication(offerId);
  return (
    <Link
      to={application.href}
      className="flex min-h-18 items-center gap-3 rounded-[1.125rem] bg-highlight p-3 text-highlight-foreground outline-none focus-visible:ring-3 focus-visible:ring-ring"
    >
      <SendIcon
        aria-hidden="true"
        strokeWidth={1.8}
        className="size-7.5 shrink-0"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-base leading-tight font-semibold">
          {formatMessage({
            id: application.isSent
              ? "applications.link.see"
              : "applications.link.applyTitle",
          })}
        </span>
        <span className="text-sm">
          {formatMessage({
            id: application.isSent
              ? "applications.link.seeHint"
              : "applications.link.applyHint",
          })}
        </span>
      </span>
      <ChevronRightIcon aria-hidden="true" className="size-5 shrink-0" />
    </Link>
  );
}
