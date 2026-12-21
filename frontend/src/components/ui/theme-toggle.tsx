import { MonitorIcon, MoonIcon, SunIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useTheme } from "@/lib/theme/hooks/useTheme";
import { isSupportedTheme } from "@/lib/theme/config/theme-config";

export const THEME_OPTIONS = [
  { value: "light", labelId: "theme.light", icon: SunIcon },
  { value: "dark", labelId: "theme.dark", icon: MoonIcon },
  { value: "system", labelId: "theme.system", icon: MonitorIcon },
] as const;

export function ThemeToggle({ className }: { className?: string }) {
  const { theme, resolvedTheme, setTheme } = useTheme();
  const { formatMessage } = useI18n();

  const CurrentIcon = resolvedTheme === "dark" ? MoonIcon : SunIcon;

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={
          <Button
            variant="ghost"
            size="icon"
            className={className}
            aria-label={formatMessage({ id: "theme.change" })}
          />
        }
      >
        <CurrentIcon aria-hidden="true" />
      </DropdownMenuTrigger>

      <DropdownMenuContent align="end">
        <DropdownMenuRadioGroup
          value={theme}
          onValueChange={(value: unknown) => {
            if (isSupportedTheme(value)) setTheme(value);
          }}
        >
          {THEME_OPTIONS.map(({ value, labelId, icon: Icon }) => (
            <DropdownMenuRadioItem key={value} value={value} closeOnClick>
              <Icon aria-hidden="true" />
              {formatMessage({ id: labelId })}
            </DropdownMenuRadioItem>
          ))}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
