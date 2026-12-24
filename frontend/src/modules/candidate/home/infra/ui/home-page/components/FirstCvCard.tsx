import { Link } from "react-router-dom";

import { buttonVariants } from "@/components/ui/button";
import { Progress } from "@/components/ui/progress";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";

/** UC-038 R11 : sans CV, le reprendre à l'endroit exact où on s'est arrêté, ou montrer le sien. */
export function FirstCvCard({ progress }: { progress: number }) {
  const { formatMessage } = useI18n();
  return (
    <section className="surface flex flex-col gap-3 p-3 md:p-4">
      <div>
        <h2 className="text-[1.0625rem]">
          {formatMessage({ id: "firstCv.home.title" })}
        </h2>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "firstCv.home.hint" })}
        </p>
      </div>
      <Progress
        value={progress}
        aria-label={formatMessage({ id: "firstCv.home.progress" })}
      />
      <div className="grid gap-2 sm:grid-cols-2">
        <Link
          to={candidatePaths.cvGuided}
          className={buttonVariants({ size: "lg" })}
        >
          {formatMessage({ id: "firstCv.home.continue" })}
        </Link>
        <Link
          to={candidatePaths.cvImport}
          className={buttonVariants({ size: "lg", variant: "outline" })}
        >
          {formatMessage({ id: "firstCv.home.import" })}
        </Link>
      </div>
    </section>
  );
}
