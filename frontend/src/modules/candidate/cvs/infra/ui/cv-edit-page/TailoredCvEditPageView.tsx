import { FileTextIcon } from "lucide-react";
import { Link, useParams } from "react-router-dom";

import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useGetMyTailoredCvQuery } from "../../api/tailoredCvsApi";
import { CvStudioView } from "./components/CvStudioView";

/** UC-064 : modifier un CV adapté dans le même éditeur que le CV global. */
export function TailoredCvEditPageView() {
  const { formatMessage } = useI18n();
  const { tailoredCvId = "" } = useParams();
  const query = useGetMyTailoredCvQuery(tailoredCvId);
  const cv = query.data;

  if (query.isError && !cv) {
    return (
      <QueryError
        error={query.error}
        onRetry={() => void query.refetch()}
        isRetrying={query.isFetching}
      />
    );
  }

  if (!cv) {
    return (
      <section className="flex flex-col gap-3">
        <Skeleton className="h-10 w-full rounded-xl" />
        <Skeleton className="h-64 w-full rounded-xl" />
      </section>
    );
  }

  // Un CV encore en génération ou en échec ne se modifie pas : retour à sa page.
  if (cv.status !== "ready" || !cv.document) {
    return (
      <section className="flex flex-col gap-4 py-6 text-center">
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.edit.tailoredNotReady" })}
        </p>
        <Link
          to={candidatePaths.tailoredCv(tailoredCvId)}
          className={buttonVariants({ size: "lg" })}
        >
          <FileTextIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.edit.tailoredBack" })}
        </Link>
      </section>
    );
  }

  return (
    <CvStudioView
      key={cv.id}
      target={{ kind: "tailored", cv: { ...cv, document: cv.document } }}
    />
  );
}
