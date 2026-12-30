import { SearchIcon } from "lucide-react";

import { Input } from "@base-ui/react/input";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AccountSearchFormBehavior } from "./useAccountSearchForm";

/** La barre de recherche en pilule : le premier geste du support. */
export function AccountSearchForm({
  form,
}: {
  form: AccountSearchFormBehavior;
}) {
  const { formatMessage } = useI18n();

  return (
    <form role="search" onSubmit={form.submit} noValidate>
      <div className="surface flex h-13.5 items-center gap-1 rounded-full pr-1 pl-4 focus-within:ring-3 focus-within:ring-ring/40">
        <Input
          type="text"
          inputMode="email"
          autoCapitalize="none"
          autoComplete="off"
          spellCheck={false}
          value={form.text}
          onValueChange={form.change}
          aria-label={formatMessage({ id: "admin.search.label" })}
          aria-invalid={form.issue !== null || undefined}
          aria-describedby="account-search-help"
          placeholder={formatMessage({ id: "admin.search.placeholder" })}
          className="h-full min-w-0 flex-1 bg-transparent text-base text-foreground outline-none placeholder:text-muted-foreground"
        />
        <Button
          type="submit"
          size="icon"
          aria-label={formatMessage({ id: "admin.search.submit" })}
          className="bg-highlight text-highlight-foreground hover:bg-highlight/85"
        >
          <SearchIcon aria-hidden="true" />
        </Button>
      </div>
      <p
        id="account-search-help"
        role={form.issue ? "alert" : undefined}
        className="mt-1.5 px-4 text-[0.8125rem] md:text-muted-foreground"
      >
        {formatMessage({
          id: form.issue
            ? `admin.search.issue.${form.issue}`
            : "admin.search.help",
        })}
      </p>
    </form>
  );
}
