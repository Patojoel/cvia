import { ExternalLinkIcon } from "lucide-react";

import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { openableSite } from "../../../../models/SourceControl";
import type { TrialPosting } from "../../../../models/SourceTrial";

/** Les annonces de l'essai, une par ligne ; ouverte, tous ses champs, même les vides. */
export function TrialPostings({ postings }: { postings: TrialPosting[] }) {
  const { formatMessage, formatDate } = useI18n();
  const day = (value: string | null) =>
    value && formatDate(value, { dateStyle: "medium", timeZone: "UTC" });
  const yesNo = (value: boolean) =>
    formatMessage({ id: value ? "admin.source.yes" : "admin.source.no" });

  return (
    <Accordion className="border shadow-none">
      {postings.map((posting) => {
        const link = openableSite(posting.url);
        const fields = [
          ["company", posting.company],
          ["location", posting.location],
          [
            "contract",
            posting.contract &&
              formatMessage({
                id: `offers.sheet.contract.${posting.contract}`,
              }),
          ],
          ["salary", posting.salary],
          ["postedOn", day(posting.postedOn)],
          ["deadline", day(posting.deadline)],
          ["missions", posting.missions.join(", ")],
          ["skills", posting.skills.join(", ")],
          ["remote", yesNo(posting.isRemote)],
          ["contact", yesNo(posting.hasContact)],
          [
            "reader",
            formatMessage({
              id: posting.readByAi
                ? "admin.source.trial.reader.ai"
                : "admin.source.trial.reader.page",
            }),
          ],
        ] as const;

        return (
          <AccordionItem key={posting.url} value={posting.url}>
            <AccordionTrigger>
              <span className="min-w-0 wrap-anywhere">
                {posting.title ||
                  formatMessage({ id: "admin.source.trial.noTitle" })}
              </span>
            </AccordionTrigger>
            <AccordionContent>
              <div className="flex flex-col gap-3 px-3 pb-3">
                <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1.5">
                  {fields.map(([field, value]) => (
                    <div key={field} className="contents">
                      <dt>
                        {formatMessage({ id: `admin.source.posting.${field}` })}
                      </dt>
                      <dd
                        className={
                          value ? "wrap-anywhere text-foreground" : "italic"
                        }
                      >
                        {value ||
                          formatMessage({ id: "admin.source.unwritten" })}
                      </dd>
                    </div>
                  ))}
                </dl>
                {link && (
                  <a
                    href={link}
                    target="_blank"
                    rel="noopener noreferrer"
                    className={buttonVariants({ variant: "outline" })}
                  >
                    <ExternalLinkIcon aria-hidden="true" />
                    {formatMessage({ id: "admin.source.trial.openPosting" })}
                  </a>
                )}
              </div>
            </AccordionContent>
          </AccordionItem>
        );
      })}
    </Accordion>
  );
}
