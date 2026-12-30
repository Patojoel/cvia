import { Dialog } from "@base-ui/react/dialog";
import { XIcon } from "lucide-react";
import type { ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

/** L'action de la fenêtre, toujours visible en bas pendant que le reste défile. */
export function ModalActions({ children }: { children: ReactNode }) {
  return (
    <div className="sticky bottom-[calc(-0.75rem-env(safe-area-inset-bottom))] z-10 -mx-3 mt-auto -mb-[calc(0.75rem+env(safe-area-inset-bottom))] flex shrink-0 flex-col gap-2 border-t bg-background p-3 pb-[calc(0.75rem+env(safe-area-inset-bottom))] md:-mx-4 md:px-4">
      {children}
    </div>
  );
}

/**
 * Une fenêtre par-dessus la page : feuille du bas sur téléphone, fenêtre au
 * centre sur ordinateur. Base UI garde le focus dedans, puis le rend à ce qui
 * l'avait ouverte.
 */
export function Modal({
  open,
  onClose,
  title,
  className,
  children,
}: {
  open: boolean;
  onClose: () => void;
  title: string;
  className?: string;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <Dialog.Root open={open} onOpenChange={(next) => !next && onClose()}>
      <Dialog.Portal>
        <Dialog.Backdrop className="fixed inset-0 z-40 bg-black/70 transition-opacity duration-200 data-ending-style:opacity-0 data-starting-style:opacity-0 motion-reduce:transition-none" />
        <Dialog.Popup
          className={cn(
            "fixed inset-x-0 bottom-0 z-40 flex max-h-[92dvh] flex-col overflow-hidden rounded-t-3xl bg-background text-foreground shadow-lg outline-none transition duration-200 data-ending-style:translate-y-8 data-ending-style:opacity-0 data-starting-style:translate-y-8 data-starting-style:opacity-0 motion-reduce:transition-none md:inset-auto md:top-1/2 md:left-1/2 md:w-[min(34rem,calc(100vw-2rem))] md:-translate-x-1/2 md:-translate-y-1/2 md:rounded-3xl",
            className,
          )}
        >
          <header className="flex min-h-14 shrink-0 items-center gap-2 border-b py-1 pr-2 pl-4">
            <Dialog.Title className="min-w-0 flex-1 truncate font-heading text-lg font-semibold">
              {title}
            </Dialog.Title>
            <Dialog.Close
              render={<Button type="button" variant="ghost" size="icon" />}
              aria-label={formatMessage({ id: "common.close" })}
            >
              <XIcon aria-hidden="true" />
            </Dialog.Close>
          </header>
          <div className="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto p-3 pb-[calc(0.75rem+env(safe-area-inset-bottom))] md:px-4">
            {children}
          </div>
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
