import { HouseIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { NotFoundIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CANDIDATE_ROUTES } from "../../../../routes/candidateRoutes";

/** Page introuvable : dit ce qui se passe et ramène à l'accueil. */
export function NotFoundPageView() {
  const { formatMessage } = useI18n();

  return (
    <section className="flex flex-1 flex-col items-center justify-center gap-3 text-center">
      <NotFoundIllustration />
      <h2 className="text-xl">
        {formatMessage({ id: "pages.notFound.title" })}
      </h2>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "pages.notFound.description" })}
      </p>
      <Link
        to={CANDIDATE_ROUTES.base}
        className={buttonVariants({ variant: "outline", className: "mt-2" })}
      >
        <HouseIcon aria-hidden="true" />
        {formatMessage({ id: "pages.notFound.cta" })}
      </Link>
    </section>
  );
}
