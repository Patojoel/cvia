import { Dialog } from "@base-ui/react/dialog";
import { MonitorIcon, Share2Icon, SmartphoneIcon, XIcon } from "lucide-react";
import { useState } from "react";

import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { PortfolioSite } from "@/modules/public/portfolio-site/models/PortfolioSite";
import { cn } from "@/shared/lib/utils";

import type { SiteAddressBehavior } from "../address/useSiteAddress";
import { LivePreview } from "../components/LivePreview";

const DEVICES = [
  { value: "desk", icon: MonitorIcon, label: "portfolio.viewer.desktop" },
  { value: "phone", icon: SmartphoneIcon, label: "portfolio.viewer.phone" },
] as const;

/** UC-117 R1 : « Voir mon portfolio », dans une fenêtre par-dessus la page. */
export function ViewerWindow({
  open,
  onClose,
  site,
  address,
}: {
  open: boolean;
  onClose: () => void;
  site: PortfolioSite | null;
  address: SiteAddressBehavior;
}) {
  const { formatMessage } = useI18n();
  // Le choix n'existe que sur ordinateur ; sans choix, la largeur décide.
  const [device, setDevice] = useState<"desk" | "phone">();

  return (
    <Dialog.Root open={open} onOpenChange={(next) => !next && onClose()}>
      <Dialog.Portal>
        <Dialog.Backdrop className="fixed inset-0 z-40 bg-black/70" />
        <Dialog.Popup className="fixed inset-0 z-40 flex flex-col bg-background text-foreground outline-none md:inset-4 md:overflow-hidden md:rounded-3xl">
          <header className="flex min-h-14 shrink-0 items-center gap-2 border-b px-2 pt-[env(safe-area-inset-top)]">
            <Dialog.Close render={<Button type="button" variant="ghost" />}>
              <XIcon aria-hidden="true" />
              {formatMessage({ id: "common.close" })}
            </Dialog.Close>
            <Dialog.Title className="sr-only">
              {formatMessage({ id: "portfolio.title.mine" })}
            </Dialog.Title>
            <p className="min-w-0 flex-1 truncate text-center text-sm text-muted-foreground">
              {address.isOnline ? (
                <>
                  <span className="md:hidden">
                    {formatMessage({ id: "portfolio.publish.done" })}
                  </span>
                  <span className="max-md:hidden">{address.shownUrl}</span>
                </>
              ) : (
                formatMessage({ id: "portfolio.viewer.offline" })
              )}
            </p>
            <ChoiceGroup
              value={device ?? "desk"}
              onChange={setDevice}
              className="flex gap-1 rounded-full bg-muted p-1 max-md:hidden"
            >
              {DEVICES.map(({ value, icon: Icon, label }) => (
                <Choice
                  key={value}
                  value={value}
                  className={buttonVariants({
                    variant: "ghost",
                    className: "data-pressed:bg-card data-pressed:shadow-sm",
                  })}
                >
                  <Icon aria-hidden="true" />
                  {formatMessage({ id: label })}
                </Choice>
              ))}
            </ChoiceGroup>
            {address.isOnline && (
              <Button type="button" variant="outline" onClick={address.share}>
                <Share2Icon aria-hidden="true" />
                {formatMessage({ id: "portfolio.share" })}
              </Button>
            )}
          </header>
          <div className="min-h-0 flex-1 bg-muted">
            {site && (
              <LivePreview
                key={device ?? "auto"}
                site={site}
                device={device}
                label={formatMessage({ id: "portfolio.preview.label" })}
                className={cn(
                  "h-full",
                  device === "phone" && "mx-auto max-w-[390px] border-x",
                )}
              />
            )}
          </div>
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
