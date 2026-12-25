import { EllipsisVerticalIcon, LogOutIcon } from "lucide-react";

import { focusButtonClassName } from "@/components/focus-shell";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useAccountActions } from "@/modules/auth/infra/ui/useAccountActions";

/** Pendant la bienvenue, sans menu d'espace : changer de langue, ou de compte. */
export function FirstCvMenu() {
  const { formatMessage } = useI18n();
  const account = useAccountActions();
  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={
          <button
            type="button"
            className={focusButtonClassName}
            disabled={account.loggingOut}
            aria-label={formatMessage({ id: "firstCv.menu" })}
          />
        }
      >
        <EllipsisVerticalIcon aria-hidden="true" />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuRadioGroup
          value={account.language}
          onValueChange={account.chooseLanguage}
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
        <DropdownMenuSeparator />
        <DropdownMenuItem onClick={account.logOut}>
          <LogOutIcon aria-hidden="true" />
          {formatMessage({ id: "pages.profile.logOut" })}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
