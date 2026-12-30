import { SearchIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { MascotFace } from "@/components/mascot";
import { InputGroup, InputGroupInput } from "@/components/ui/input-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useHomeOfferLink } from "./useHomeOfferLink";

/** L'action principale de l'accueil : le lien d'une offre, analysé gratuitement. */
export function HomeOfferLink() {
  const { formatMessage } = useI18n();
  const link = useHomeOfferLink();
  const errorId = useId();

  return (
    <form
      noValidate
      className="flex w-full flex-col gap-1.5 md:max-w-115"
      onSubmit={(event) => {
        event.preventDefault();
        link.submit();
      }}
    >
      <InputGroup className="h-13 rounded-full border-transparent bg-card pr-1 text-foreground md:shadow-(--surface-shadow)">
        <InputGroupInput
          type="url"
          inputMode="url"
          autoComplete="off"
          enterKeyHint="go"
          className="pl-4"
          aria-label={formatMessage({ id: "offers.new.linkLabel" })}
          placeholder={formatMessage({ id: "pages.home.link.placeholder" })}
          value={link.url}
          onValueChange={link.setUrl}
          aria-invalid={Boolean(link.problemMessage) || undefined}
          aria-describedby={link.problemMessage ? errorId : undefined}
        />
        <button
          type="submit"
          disabled={link.pending}
          aria-label={formatMessage({ id: "pages.home.link.submit" })}
          className="grid size-11 shrink-0 place-items-center rounded-full bg-highlight text-highlight-foreground outline-none focus-visible:ring-3 focus-visible:ring-ring"
        >
          {link.pending ? (
            <MascotFace className="size-8" />
          ) : (
            <SearchIcon className="size-5.5" aria-hidden="true" />
          )}
        </button>
      </InputGroup>
      <ActionError
        message={link.errorMessage}
        onRetry={link.retry}
        className="text-left"
      />
      {link.problemMessage && (
        <p
          id={errorId}
          role="alert"
          className="rounded-xl bg-card px-3 py-2 text-sm text-destructive md:bg-transparent md:p-0"
        >
          {link.problemMessage}
        </p>
      )}
    </form>
  );
}
