import { SendIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useOfferApplication } from "./useOfferApplication";

/** Bouton principal d'une offre qui a déjà son CV : postuler, ou voir sa candidature. */
export function ApplyAction({ offerId }: { offerId: string }) {
  const { formatMessage } = useI18n();
  const application = useOfferApplication(offerId);
  return (
    <Link
      to={application.href}
      className={buttonVariants({
        size: "lg",
        className: "w-full md:ml-auto md:w-auto md:px-8",
      })}
    >
      <SendIcon aria-hidden="true" />
      {formatMessage({
        id: application.isSent
          ? "applications.link.see"
          : "applications.link.apply",
      })}
    </Link>
  );
}
