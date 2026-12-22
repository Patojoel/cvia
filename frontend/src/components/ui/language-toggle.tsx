import { LanguagesIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

// Chaque langue est écrite dans sa propre langue, pour rester reconnaissable.
export const LANGUAGE_OPTIONS = [
  { value: "Fr", label: "Français", lang: "fr" },
  { value: "En", label: "English", lang: "en" },
] as const;

export function LanguageToggle({ className }: { className?: string }) {
  const { language, setLanguage, formatMessage } = useI18n();

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={
          <Button
            variant="ghost"
            size="icon"
            className={className}
            aria-label={formatMessage({ id: "language.change" })}
          />
        }
      >
        <LanguagesIcon aria-hidden="true" />
      </DropdownMenuTrigger>

      <DropdownMenuContent align="end">
        <DropdownMenuRadioGroup
          value={language}
          onValueChange={(value: unknown) => {
            if (value === "Fr" || value === "En") setLanguage(value);
          }}
        >
          {LANGUAGE_OPTIONS.map(({ value, label, lang }) => (
            <DropdownMenuRadioItem
              key={value}
              value={value}
              lang={lang}
              closeOnClick
            >
              {label}
            </DropdownMenuRadioItem>
          ))}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
