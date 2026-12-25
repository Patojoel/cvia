import { PillList } from "@/components/ui/pill";
import type {
  PaperContent,
  PaperEntry,
} from "@/modules/candidate/documents/models/CvPaper";

import type { PublicCvPage } from "../../../../models/PublicPage";
import { PublicIdentity } from "./PublicIdentity";

/**
 * Le CV en texte, pour un téléphone : une page A4 réduite à 360 px ne se lit
 * pas. Mêmes sections, même ordre et mêmes règles que la feuille.
 */
export function PublicCvText({
  page,
  content,
}: {
  page: PublicCvPage;
  content: PaperContent;
}) {
  return (
    <>
      <PublicIdentity
        identity={page.document.identity}
        photoUrl={content.showsPhoto ? page.photoUrl : null}
      />
      {content.sections.map((section) => (
        <section key={section.key} className="surface flex flex-col gap-3 p-3">
          <h2 className="text-lg font-semibold">{section.title}</h2>
          {section.entries.map((entry, index) => (
            <Entry key={index} entry={entry} />
          ))}
          {section.items.length > 0 && <PillList items={section.items} />}
        </section>
      ))}
    </>
  );
}

function Entry({ entry }: { entry: PaperEntry }) {
  return (
    <div className="flex flex-col gap-0.5 not-last:border-b not-last:pb-3">
      {entry.heading && <h3 className="font-semibold">{entry.heading}</h3>}
      {entry.detail && (
        <p className="text-sm text-muted-foreground">{entry.detail}</p>
      )}
      {entry.period && (
        <p className="text-sm text-muted-foreground">{entry.period}</p>
      )}
      {entry.text && <p className="whitespace-pre-line">{entry.text}</p>}
      {entry.bullets.length > 0 && (
        <ul className="flex list-disc flex-col gap-1 pt-1 pl-5">
          {entry.bullets.map((bullet, index) => (
            <li key={index}>{bullet}</li>
          ))}
        </ul>
      )}
    </div>
  );
}
