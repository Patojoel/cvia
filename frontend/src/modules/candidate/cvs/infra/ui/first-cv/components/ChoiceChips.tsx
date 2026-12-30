import { CheckIcon, ChevronDownIcon } from "lucide-react";
import { useState } from "react";

import { Choice, MultiChoiceGroup } from "@/components/ui/choice-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { firstChoices } from "../../../../models/CvChoices";

const chipClassName =
  "inline-flex min-h-11.5 max-w-full items-center gap-1.5 rounded-full border-[1.5px] px-4 text-left text-[0.9375rem] leading-tight font-medium outline-none transition-colors focus-visible:ring-3 focus-visible:ring-ring/40";

/** Des réponses à toucher ; retoucher une réponse l'enlève. */
export function ChoiceChips({
  label,
  choices,
  chosen,
  onToggle,
  limit = 8,
  isList = false,
}: {
  /** Ce qu'on choisit, pour les lecteurs d'écran. */
  label: string;
  choices: readonly string[];
  chosen: readonly string[];
  onToggle: (choice: string) => void;
  /** Le nombre de réponses montrées avant « Voir plus ». */
  limit?: number;
  /** Une réponse par ligne : pour des phrases. */
  isList?: boolean;
}) {
  const { formatMessage } = useI18n();
  const [showAll, setShowAll] = useState(false);
  const shown = showAll ? choices : firstChoices(choices, limit, chosen);
  if (choices.length === 0) return null;

  return (
    <MultiChoiceGroup
      aria-label={label}
      value={chosen}
      onToggle={onToggle}
      className="flex flex-wrap gap-2"
    >
      {shown.map((choice) => {
        const isChosen = chosen.includes(choice);
        return (
          <Choice
            key={choice}
            value={choice}
            className={cn(
              chipClassName,
              isList && "w-full rounded-2xl py-2",
              isChosen
                ? "border-primary bg-primary text-primary-foreground"
                : "border-input bg-card",
            )}
          >
            {isChosen && (
              <CheckIcon
                className="size-4.5 shrink-0 animate-in duration-200 zoom-in-50 motion-reduce:animate-none"
                strokeWidth={3}
                aria-hidden="true"
              />
            )}
            {choice}
          </Choice>
        );
      })}
      {shown.length < choices.length && (
        <button
          type="button"
          onClick={() => setShowAll(true)}
          className={cn(chipClassName, "border-transparent text-primary")}
        >
          {formatMessage({ id: "firstCv.more" })}
          <ChevronDownIcon className="size-4.5" aria-hidden="true" />
        </button>
      )}
    </MultiChoiceGroup>
  );
}
