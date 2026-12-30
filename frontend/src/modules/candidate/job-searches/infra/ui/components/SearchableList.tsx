import { Combobox } from "@base-ui/react/combobox";
import { CheckIcon, SearchIcon } from "lucide-react";
import { useState } from "react";

import { controlClassName } from "@/components/ui/input";
import { cn } from "@/shared/lib/utils";

import { matchesSearch } from "../../../models/searchText";

export interface ListGroupOfChoices {
  key: string;
  label?: string;
  items: { value: string; label: string }[];
}

/** Une liste à toucher, avec sa recherche ; les accents ne comptent pas. */
export function SearchableList({
  groups,
  value,
  onPick,
  searchLabel,
  emptyText,
}: {
  groups: readonly ListGroupOfChoices[];
  value: string;
  onPick: (value: string) => void;
  searchLabel: string;
  emptyText: string;
}) {
  const [query, setQuery] = useState("");
  const labels = new Map(
    groups.flatMap((group) =>
      group.items.map((item) => [item.value, item.label] as const),
    ),
  );
  const shown = groups
    .map((group) => ({
      value: group.key,
      label: group.label,
      items: group.items
        .filter((item) => matchesSearch(item.label, query))
        .map((item) => item.value),
    }))
    .filter((group) => group.items.length > 0);

  return (
    <Combobox.Root<string>
      inline
      open
      autoHighlight
      items={shown}
      filter={null}
      value={value}
      itemToStringLabel={(item) => labels.get(item) ?? item}
      onValueChange={(picked) => picked !== null && onPick(picked)}
      inputValue={query}
      onInputValueChange={(typed, details) => {
        // Toucher un choix ne doit pas l'écrire dans la recherche.
        if (details.reason !== "item-press") setQuery(typed);
      }}
    >
      <div className="relative shrink-0">
        <SearchIcon
          aria-hidden="true"
          className="pointer-events-none absolute top-1/2 left-3 size-5 -translate-y-1/2 text-muted-foreground"
        />
        <Combobox.Input
          aria-label={searchLabel}
          placeholder={searchLabel}
          className={cn(controlClassName, "h-12 pr-3 pl-11")}
        />
      </div>
      <Combobox.Empty>
        <p className="py-3 text-center text-muted-foreground">{emptyText}</p>
      </Combobox.Empty>
      <Combobox.List className="max-h-[40dvh] min-h-0 overflow-y-auto overscroll-contain md:max-h-[60dvh]">
        {(group: (typeof shown)[number]) => (
          <Combobox.Group key={group.value} items={group.items}>
            {group.label && (
              <Combobox.GroupLabel className="px-2 pt-3 pb-1 text-xs font-semibold text-muted-foreground">
                {group.label}
              </Combobox.GroupLabel>
            )}
            <Combobox.Collection>
              {(item: string) => (
                <Combobox.Item
                  key={item}
                  value={item}
                  className="flex min-h-11 cursor-pointer items-center justify-between gap-3 rounded-lg px-2 text-[0.9375rem] outline-none data-highlighted:bg-muted data-selected:font-semibold data-selected:text-primary"
                >
                  <span className="min-w-0 wrap-anywhere">
                    {labels.get(item)}
                  </span>
                  <Combobox.ItemIndicator>
                    <CheckIcon className="size-5 shrink-0" aria-hidden="true" />
                  </Combobox.ItemIndicator>
                </Combobox.Item>
              )}
            </Combobox.Collection>
          </Combobox.Group>
        )}
      </Combobox.List>
    </Combobox.Root>
  );
}
