import { MailIcon, PhoneIcon } from "lucide-react";

import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { PublicPortfolioPage } from "../../../../models/PublicPage";

/** Le nom, le métier, la ville et le contact, en haut d'une page publique. */
export function PublicIdentity({
  identity,
  photoUrl,
  intro,
  centered = false,
  largeIntro = false,
}: {
  identity: PublicPortfolioPage["identity"];
  photoUrl: string | null;
  intro?: string;
  centered?: boolean;
  largeIntro?: boolean;
}) {
  const { formatMessage } = useI18n();
  const contact = cn(
    buttonVariants({ variant: "outline" }),
    "h-auto min-h-11 max-w-full break-all whitespace-normal",
  );
  return (
    <header
      className={cn(
        "surface flex flex-col gap-2 p-3",
        centered && "items-center text-center",
      )}
    >
      {photoUrl && (
        <img
          src={photoUrl}
          alt={formatMessage({
            id: "publicPage.photo",
            values: { name: identity.fullName },
          })}
          width={96}
          height={96}
          className="size-24 rounded-full object-cover"
        />
      )}
      <h1 className="text-2xl font-bold">{identity.fullName}</h1>
      <p className="font-semibold">{identity.headline}</p>
      {identity.city && (
        <p className="text-sm text-muted-foreground">{identity.city}</p>
      )}
      {intro && (
        <p
          className={cn(
            "whitespace-pre-line",
            largeIntro && "text-lg leading-relaxed",
          )}
        >
          {intro}
        </p>
      )}
      <div className={cn("flex flex-wrap gap-2", centered && "justify-center")}>
        {identity.email && (
          <a href={`mailto:${identity.email}`} className={contact}>
            <MailIcon aria-hidden="true" />
            {identity.email}
          </a>
        )}
        {identity.phone && (
          <a href={`tel:${identity.phone}`} className={contact}>
            <PhoneIcon aria-hidden="true" />
            {identity.phone}
          </a>
        )}
      </div>
    </header>
  );
}
