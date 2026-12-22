import { Link } from "react-router-dom";

import {
  GuidedQuestionsIllustration,
  ImportFileIllustration,
  PaperCvPhotoIllustration,
} from "@/components/illustrations";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { CV_CREATION_COST } from "../../../../models/guidedFlow";

/** E05 : les trois façons de créer son CV global (UC-031, UC-034). */
export function CreateCvChooser({ hasDraft }: { hasDraft: boolean }) {
  const { formatMessage } = useI18n();
  const cost = formatMessage({
    id: "cvs.cost",
    values: { count: CV_CREATION_COST },
  });
  const methods = [
    {
      key: "guided",
      to: candidatePaths.cvGuided,
      title: formatMessage({
        id: hasDraft ? "cvs.chooser.resume" : "pages.cvs.guided.title",
      }),
      body: formatMessage({ id: "cvs.chooser.guidedBody" }),
      meta: formatMessage({ id: "cvs.chooser.guidedMeta", values: { cost } }),
      Illustration: GuidedQuestionsIllustration,
    },
    {
      key: "import",
      to: candidatePaths.cvImport,
      title: formatMessage({ id: "pages.cvs.import.title" }),
      body: formatMessage({ id: "cvs.chooser.importBody" }),
      meta: cost,
      Illustration: ImportFileIllustration,
    },
    {
      key: "photo",
      to: candidatePaths.cvPhoto,
      title: formatMessage({ id: "pages.cvs.photo.title" }),
      body: formatMessage({ id: "cvs.chooser.photoBody" }),
      meta: cost,
      Illustration: PaperCvPhotoIllustration,
    },
  ];

  return (
    <section className="flex flex-col gap-4">
      <div className="space-y-2">
        <h1 className="text-xl">{formatMessage({ id: "pages.cvs.title" })}</h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.chooser.description" })}
        </p>
      </div>

      <ul className="grid gap-3 md:grid-cols-3">
        {methods.map(({ key, to, title, body, meta, Illustration }) => (
          <li key={key}>
            <Link
              to={to}
              className="flex h-full w-full items-center gap-4 rounded-xl border bg-card p-4 text-left hover:bg-muted/60 focus-visible:ring-3 focus-visible:ring-ring/40 focus-visible:outline-none md:flex-col md:text-center"
            >
              <Illustration className="h-16 shrink-0 md:h-24" />
              <span className="flex min-w-0 flex-col gap-1">
                <span className="font-medium">{title}</span>
                <span className="text-sm text-muted-foreground">{body}</span>
                <span className="text-xs font-medium text-primary">{meta}</span>
              </span>
            </Link>
          </li>
        ))}
      </ul>

      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.chooser.reassurance" })}
      </p>
    </section>
  );
}
