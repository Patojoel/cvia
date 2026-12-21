import {
  GuidedQuestionsIllustration,
  ImportFileIllustration,
  PaperCvPhotoIllustration,
} from "@/components/illustrations";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

const METHODS = [
  {
    key: "guided",
    titleId: "pages.cvs.guided.title",
    bodyId: "pages.cvs.guided.body",
    Illustration: GuidedQuestionsIllustration,
  },
  {
    key: "import",
    titleId: "pages.cvs.import.title",
    bodyId: "pages.cvs.import.body",
    Illustration: ImportFileIllustration,
  },
  {
    key: "photo",
    titleId: "pages.cvs.photo.title",
    bodyId: "pages.cvs.photo.body",
    Illustration: PaperCvPhotoIllustration,
  },
] as const;

/**
 * Mes CV, sans CV global encore (PRD E15 puis E05) : les 3 façons de commencer.
 * Chaque choix s'activera avec son cas d'usage du module Cv.
 */
export function CvsPageView() {
  const { formatMessage } = useI18n();

  return (
    <section className="space-y-5">
      <div className="space-y-2">
        <h1 className="text-2xl">{formatMessage({ id: "pages.cvs.title" })}</h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "pages.cvs.description" })}
        </p>
      </div>

      <ul className="grid gap-3 md:grid-cols-3">
        {METHODS.map(({ key, titleId, bodyId, Illustration }) => (
          <li key={key}>
            <button
              type="button"
              disabled
              className="flex h-full w-full items-center gap-4 rounded-xl border bg-card p-4 text-left disabled:cursor-not-allowed md:flex-col md:text-center"
            >
              <Illustration className="h-16 md:h-24" />
              <span className="flex min-w-0 flex-col gap-1">
                <span className="font-medium">
                  {formatMessage({ id: titleId })}
                </span>
                <span className="text-sm text-muted-foreground">
                  {formatMessage({ id: bodyId })}
                </span>
                <span className="text-xs font-medium text-primary">
                  {formatMessage({ id: "common.soon" })}
                </span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
