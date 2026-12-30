import { Link } from "react-router-dom";

import { AppShellHeaderTitle, AppShellHero } from "@/components/app-shell";
import {
  GuidedQuestionsIllustration,
  ImportFileIllustration,
} from "@/components/illustrations";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { CV_IMPORT_COST } from "../../../../models/cvCosts";

/** E05 : les deux façons de créer son CV global (UC-038, UC-034). */
export function CreateCvChooser({ hasDraft }: { hasDraft: boolean }) {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const methods = [
    {
      key: "guided",
      to: candidatePaths.cvGuided,
      title: formatMessage({
        id: hasDraft ? "cvs.chooser.resume" : "pages.cvs.guided.title",
      }),
      body: formatMessage({ id: "cvs.chooser.guidedBody" }),
      meta: formatMessage({ id: "firstCv.free" }),
      Illustration: GuidedQuestionsIllustration,
    },
    {
      key: "import",
      to: candidatePaths.cvImport,
      title: formatMessage({ id: "pages.cvs.import.title" }),
      body: formatMessage({ id: "cvs.chooser.importBody" }),
      meta: creditPrice(CV_IMPORT_COST).label,
      Illustration: ImportFileIllustration,
    },
  ];

  return (
    <section className="flex flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({ id: "pages.cvs.title" })}
      </AppShellHeaderTitle>
      <AppShellHero overlap>
        <p className="text-center text-sm md:text-left md:text-muted-foreground">
          {formatMessage({ id: "pages.cvs.description" })}
        </p>
      </AppShellHero>

      <ul className="grid gap-3 md:grid-cols-2">
        {methods.map(({ key, to, title, body, meta, Illustration }) => (
          <li key={key}>
            <Link
              to={to}
              className="surface flex h-full min-h-30 w-full items-center gap-3 p-3 text-left outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 md:flex-col md:p-4 md:text-center"
            >
              <Illustration className="h-19.5 shrink-0 md:h-24" />
              <span className="flex min-w-0 flex-col gap-1">
                <span className="text-base leading-tight font-semibold">
                  {title}
                </span>
                <span className="text-[0.8125rem] text-muted-foreground">
                  {body}
                </span>
                <span className="text-[0.8125rem] font-semibold text-primary">
                  {meta}
                </span>
              </span>
            </Link>
          </li>
        ))}
      </ul>

      <p className="px-1 text-[0.8125rem] text-muted-foreground">
        {formatMessage({ id: "cvs.chooser.reassurance" })}
      </p>
    </section>
  );
}
