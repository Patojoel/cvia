import { SendIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { useApplyResume } from "./useApplyResume";

/** En haut d'un écran atteint depuis le parcours ; rien sinon. */
export function ResumeApplyLink({ className }: { className?: string }) {
  const { formatMessage } = useI18n();
  const { href } = useApplyResume();
  if (!href) return null;
  return (
    <Link
      to={href}
      replace
      // `cn` : les couleurs d'ici remplacent celles du bouton principal.
      className={cn(
        buttonVariants({ size: "lg" }),
        "relative z-1 w-full shrink-0 bg-highlight text-highlight-foreground hover:bg-highlight/85 md:w-auto md:self-start md:px-8",
        className,
      )}
    >
      <SendIcon aria-hidden="true" />
      {formatMessage({ id: "applications.apply.resume" })}
    </Link>
  );
}
