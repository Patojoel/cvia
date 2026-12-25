import { ChevronRightIcon, GiftIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ListRowBody, listRowClassName } from "@/components/ui/list-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useReferralOffer } from "./useReferralOffer";

/** Entrée vers le parrainage, à placer dans une `ListGroup` (crédits et profil). */
export function ReferralRow() {
  const { formatMessage } = useI18n();
  const { offer } = useReferralOffer();

  return (
    <li>
      <Link to={candidatePaths.referral} className={listRowClassName}>
        <ListRowBody
          icon={GiftIcon}
          iconTone="green"
          title={formatMessage({ id: "referral.entry.title" })}
          description={offer}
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
