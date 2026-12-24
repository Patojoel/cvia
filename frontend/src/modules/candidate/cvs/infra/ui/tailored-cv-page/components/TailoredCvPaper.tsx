import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";

import type { TailoredCvPageBehavior } from "../useTailoredCvPage";

/** La première page du CV adapté, dans sa langue et sa mise en page. */
export function TailoredCvPaper({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  if (!page.document || !page.paper.options)
    return <Skeleton className="aspect-[595/842] w-full" />;
  return (
    <CvPaper
      document={page.document}
      options={page.paper.options}
      style={page.paper.style}
      photoVersion={page.paper.photoVersion}
      label={formatMessage({ id: "cvs.tailored.previewLabel" })}
    />
  );
}
