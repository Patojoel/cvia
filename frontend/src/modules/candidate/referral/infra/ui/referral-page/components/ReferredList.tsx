import { ReferralIllustration } from "@/components/illustrations";
import { ListGroup } from "@/components/ui/list-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import { friendStateOf, type Referral } from "../../../../models/Referral";

const DATE_FORMAT = { day: "numeric", month: "long", year: "numeric" } as const;

/** R7 : la date d'inscription et l'état des crédits, jamais qui est le filleul. */
export function ReferredList({ referral }: { referral: Referral }) {
  const { formatMessage, formatDate } = useI18n();
  const { referred, referredCount } = referral;
  const pages = useListPages(referred);

  if (referred.length === 0) {
    return (
      <div className="surface flex flex-col items-center gap-2 p-4 text-center">
        <ReferralIllustration />
        <h2 className="text-base font-semibold">
          {formatMessage({ id: "referral.list.title" })}
        </h2>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "referral.list.empty" })}
        </p>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-2">
      <ListGroup
        title={formatMessage({
          id: "referral.list.titleCount",
          values: { count: referredCount },
        })}
        pagination={pages.pagination}
      >
        {pages.items.map((friend, index) => (
          <li
            // Aucun identifiant de filleul ne sort de l'API (R7).
            key={`${friend.joinedAt}-${index}`}
            className="flex min-h-13 flex-col justify-center px-3 py-2 not-last:border-b"
          >
            <span className="text-[0.9375rem] font-medium">
              {formatMessage({
                id: `referral.friend.${friendStateOf(friend)}`,
                values: { count: friend.earnedCredits ?? 0 },
              })}
            </span>
            <span className="text-[0.8125rem] text-muted-foreground">
              {formatMessage({
                id: "referral.friend.joined",
                values: { date: formatDate(friend.joinedAt, DATE_FORMAT) },
              })}
            </span>
          </li>
        ))}
      </ListGroup>
      {referredCount > referred.length && (
        <p className="px-1 text-[0.8125rem] text-muted-foreground">
          {formatMessage({
            id: "referral.list.latestOnly",
            values: { count: referred.length },
          })}
        </p>
      )}
    </div>
  );
}
