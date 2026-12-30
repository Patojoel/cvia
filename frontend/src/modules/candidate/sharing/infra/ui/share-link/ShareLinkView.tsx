import {
  CopyIcon,
  EyeIcon,
  LinkIcon,
  MessageCircleIcon,
  Share2Icon,
  XIcon,
} from "lucide-react";
import { useId, type ReactNode } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { PageRef } from "../../../models/PublicLink";
import { QrCard } from "./components/QrCard";
import { useShareLink, type ShareLinkBehavior } from "./useShareLink";

/** UC-100 : le bouton « Partager par un lien » et son panneau du bas. */
export function ShareLinkView({
  page,
  label,
  variant = "outline",
  disabled = false,
  describedBy,
}: {
  page: PageRef;
  label?: ReactNode;
  variant?: "default" | "outline";
  disabled?: boolean;
  /** L'id du texte qui dit pourquoi le bouton est désactivé. */
  describedBy?: string;
}) {
  const { formatMessage } = useI18n();
  const share = useShareLink(page);

  return (
    <>
      <Button
        type="button"
        size="lg"
        variant={variant}
        className="w-full"
        disabled={disabled}
        aria-describedby={describedBy}
        onClick={() => share.setOpen(true)}
      >
        <LinkIcon aria-hidden="true" />
        {label ?? formatMessage({ id: "sharing.action" })}
      </Button>
      <Sheet open={share.isOpen} onOpenChange={share.setOpen}>
        <SheetContent
          side="bottom"
          className="mx-auto max-h-[92dvh] max-w-lg overflow-y-auto rounded-t-2xl"
        >
          <SheetHeader className="px-3">
            <SheetTitle>{formatMessage({ id: "sharing.title" })}</SheetTitle>
            <SheetDescription>
              {formatMessage({ id: "sharing.private" })}
            </SheetDescription>
          </SheetHeader>
          <div className="flex flex-col gap-3 px-3 pb-[calc(1rem+env(safe-area-inset-bottom))]">
            <SheetBody share={share} />
          </div>
        </SheetContent>
      </Sheet>
    </>
  );
}

function SheetBody({ share }: { share: ShareLinkBehavior }) {
  const { formatMessage } = useI18n();
  const phoneId = useId();

  if (share.isLoading)
    return <BlockLoader label={formatMessage({ id: "loading.links" })} />;
  if (share.isError)
    return (
      <QueryError
        error={share.queryError}
        onRetry={share.retry}
        isRetrying={share.isRetrying}
      />
    );

  const phone = (
    <label className="flex min-h-12 items-center justify-between gap-3">
      <span id={phoneId} className="font-medium">
        {formatMessage({ id: "sharing.showPhone" })}
      </span>
      <Switch
        aria-labelledby={phoneId}
        checked={share.showsPhone}
        disabled={share.isSaving}
        onCheckedChange={share.changePhone}
      />
    </label>
  );
  const error = (
    <ActionError message={share.errorMessage} onRetry={share.retryAction} />
  );

  if (!share.url)
    return (
      <>
        {phone}
        {error}
        <Button
          type="button"
          size="lg"
          pendingLabel={
            share.isSaving && formatMessage({ id: "loading.linkCreate" })
          }
          onClick={share.create}
        >
          <LinkIcon aria-hidden="true" />
          {formatMessage({ id: "sharing.create" })}
        </Button>
      </>
    );

  return (
    <>
      <p role="status">{formatMessage({ id: "sharing.open" })}</p>
      <QrCard url={share.url} />
      <p className="surface p-3 text-center break-all select-all">
        {share.url}
      </p>
      <Button type="button" size="lg" onClick={share.copyUrl}>
        <CopyIcon aria-hidden="true" />
        {formatMessage({ id: "sharing.copy" })}
      </Button>
      {share.copy === "done" && (
        <p role="status" className="text-center">
          {formatMessage({ id: "sharing.copied" })}
        </p>
      )}
      <ActionError
        message={
          share.copy === "failed" && formatMessage({ id: "sharing.copyFailed" })
        }
        onRetry={share.copyUrl}
      />
      {share.canShare ? (
        <Button type="button" size="lg" variant="outline" onClick={share.share}>
          <Share2Icon aria-hidden="true" />
          {formatMessage({ id: "sharing.share" })}
        </Button>
      ) : (
        <a
          href={share.whatsappHref ?? undefined}
          target="_blank"
          rel="noopener noreferrer"
          className={buttonVariants({ size: "lg", variant: "outline" })}
        >
          <MessageCircleIcon aria-hidden="true" />
          {formatMessage({ id: "sharing.whatsapp" })}
        </a>
      )}
      <a
        href={share.viewHref ?? undefined}
        target="_blank"
        rel="noopener noreferrer"
        className={buttonVariants({ size: "lg", variant: "outline" })}
      >
        <EyeIcon aria-hidden="true" />
        {formatMessage({ id: "sharing.view" })}
      </a>
      {phone}
      {error}
      {share.isConfirming ? (
        <div className="surface flex flex-col gap-2 p-3">
          <p>{formatMessage({ id: "sharing.close.text" })}</p>
          <Button
            type="button"
            size="lg"
            variant="destructive"
            pendingLabel={
              share.isClosing && formatMessage({ id: "loading.linkClose" })
            }
            onClick={share.close}
          >
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "sharing.close.confirm" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            onClick={share.keepLink}
          >
            {formatMessage({ id: "sharing.close.keep" })}
          </Button>
        </div>
      ) : (
        <Button
          type="button"
          variant="ghost"
          className="text-destructive"
          onClick={share.askClose}
        >
          {formatMessage({ id: "sharing.close" })}
        </Button>
      )}
    </>
  );
}
