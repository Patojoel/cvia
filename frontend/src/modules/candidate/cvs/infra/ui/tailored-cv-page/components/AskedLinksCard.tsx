import { PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { TailoredCvPageBehavior } from "../useTailoredCvPage";

/** UC-108 R6 : l'offre demande un lien que ce CV n'a pas. */
export function AskedLinksCard({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const { sites, addHref, addState } = page.askedLinks;
  if (sites.length === 0) return null;
  return (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base">
        {formatMessage({
          id: "cvs.links.asked",
          values: { count: sites.length },
        })}
      </h2>
      <ul className="flex flex-col gap-1">
        {sites.map((site) => (
          <li key={site} className="font-semibold">
            {formatMessage({ id: `cvs.links.site.${site}` })}
          </li>
        ))}
      </ul>
      <p className="text-[0.8125rem] text-muted-foreground">
        {formatMessage({
          id: "cvs.links.askedHint",
          values: { count: sites.length },
        })}
      </p>
      <Link
        to={addHref}
        state={addState}
        className={buttonVariants({
          variant: "outline",
          className: "min-h-11",
        })}
      >
        <PlusIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.links.addAsked" })}
      </Link>
    </section>
  );
}
