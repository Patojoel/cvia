import { DownloadIcon } from "lucide-react";
import { useCallback, useMemo } from "react";

import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useIsMobile } from "@/shared/hooks/use-mobile";
import { CvSheet } from "@/modules/candidate/documents/infra/ui/components/CvSheet";
import { paperContent } from "@/modules/candidate/documents/models/CvPaper";
import { cn } from "@/shared/lib/utils";

import type { PublicCvPage } from "../../../../models/PublicPage";
import { PublicCvText } from "./PublicCvText";

/** Le CV en entier : en texte sur téléphone, sur sa feuille ailleurs. Puis son PDF. */
export function PublicCv({ page }: { page: PublicCvPage }) {
  const { formatMessage } = useI18n();
  const isMobile = useIsMobile();
  const { photoUrl } = page;
  const name = page.document.identity.fullName;
  const photo = useCallback(
    (className: string) => (
      <img
        src={photoUrl ?? ""}
        alt=""
        className={cn("object-cover", className)}
      />
    ),
    [photoUrl],
  );
  const options = useMemo(
    () => ({
      template: page.template,
      format: page.format,
      showPhoto: photoUrl !== null,
      language: page.language,
    }),
    [page.template, page.format, photoUrl, page.language],
  );

  return (
    <>
      {isMobile ? (
        <PublicCvText
          page={page}
          content={paperContent(page.document, {
            ...options,
            hasPhoto: photoUrl !== null,
          })}
        />
      ) : (
        <>
          <h1 className="sr-only">{name}</h1>
          <CvSheet
            fullLength
            document={page.document}
            options={options}
            style={page.style}
            photo={photoUrl ? photo : null}
            label={formatMessage({
              id: "publicPage.cv.label",
              values: { name },
            })}
          />
        </>
      )}
      <div className="sticky bottom-0 -mx-3 mt-auto border-t bg-card px-3 pt-2 pb-[calc(0.75rem+env(safe-area-inset-bottom))] md:-mx-4 md:px-4">
        <a
          href={page.pdfUrl}
          download
          rel="nofollow"
          className={buttonVariants({ size: "lg", className: "w-full" })}
        >
          <DownloadIcon aria-hidden="true" />
          {formatMessage({ id: "publicPage.cv.download" })}
        </a>
      </div>
    </>
  );
}
