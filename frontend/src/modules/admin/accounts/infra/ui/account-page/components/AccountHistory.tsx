import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Paged } from "@/components/ui/pagination";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { SupportAccount } from "../../../../models/SupportAccount";
import { useAccountHistory } from "./useAccountHistory";

/** Les trois historiques, repliés : on ouvre celui qui sert. */
export function AccountHistory({ sheet }: { sheet: SupportAccount }) {
  const { formatMessage } = useI18n();
  const sections = useAccountHistory(sheet);

  return (
    <Accordion className="surface px-3">
      {sections.map((section) => (
        <AccordionItem key={section.key} value={section.key}>
          <AccordionTrigger>
            {formatMessage({ id: section.title })} (
            {section.pagination.slice.total})
          </AccordionTrigger>
          <AccordionContent>
            {section.rows.length === 0 ? (
              <p className="pb-2 text-sm text-muted-foreground">
                {formatMessage({ id: "admin.sheet.empty" })}
              </p>
            ) : (
              <Paged
                pagination={section.pagination}
                barClassName="-mx-1 border-t pt-1.5"
              >
                <ul>
                  {section.rows.map((row, index) => (
                    <li
                      key={index}
                      className="flex min-h-13 items-center gap-3 py-2 not-last:border-b"
                    >
                      <span className="flex min-w-0 flex-1 flex-col">
                        <span className="text-sm font-medium break-words">
                          {row.title}
                        </span>
                        <span className="text-xs break-words text-muted-foreground">
                          {row.detail.filter(Boolean).join(" · ")}
                        </span>
                      </span>
                      <Pill tone={row.pill.tone}>{row.pill.text}</Pill>
                    </li>
                  ))}
                </ul>
              </Paged>
            )}
          </AccordionContent>
        </AccordionItem>
      ))}
    </Accordion>
  );
}
