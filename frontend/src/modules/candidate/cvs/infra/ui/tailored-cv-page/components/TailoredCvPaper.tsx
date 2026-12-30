import { PaperLoader } from "@/components/feedback/Loaders";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";

import type { TailoredCvPageBehavior } from "../useTailoredCvPage";

/** Le CV adapté, dans sa langue et sa mise en page : sa première page, ou tout avec `fullLength`. */
export function TailoredCvPaper({
  page,
  fullLength = false,
}: {
  page: TailoredCvPageBehavior;
  fullLength?: boolean;
}) {
  const { formatMessage } = useI18n();
  if (!page.document || !page.paper.options) return <PaperLoader />;
  return (
    <CvPaper
      document={page.document}
      options={page.paper.options}
      style={page.paper.style}
      photoVersion={page.paper.photoVersion}
      fullLength={fullLength}
      label={formatMessage({ id: "cvs.tailored.previewLabel" })}
    />
  );
}
