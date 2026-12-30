import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import type { ReactNode } from "react";

/** Demande un accord avant une action qui ferme quelque chose aux candidats. */
export function ConfirmSheet({
  open,
  title,
  description,
  confirmLabel,
  cancelLabel,
  pendingLabel,
  onConfirm,
  onCancel,
  children,
}: {
  open: boolean;
  title: string;
  description: string;
  confirmLabel: string;
  cancelLabel: string;
  pendingLabel: string | false;
  onConfirm: () => void;
  onCancel: () => void;
  /** L'échec du geste confirmé, au-dessus des boutons. */
  children?: ReactNode;
}) {
  return (
    <Sheet open={open} onOpenChange={(next) => !next && onCancel()}>
      <SheetContent side="bottom" className="mx-auto max-w-lg rounded-t-3xl">
        <SheetHeader className="p-4 pr-14">
          <SheetTitle>{title}</SheetTitle>
          <SheetDescription>{description}</SheetDescription>
        </SheetHeader>
        <SheetFooter className="p-4 pt-0 pb-[calc(1rem+env(safe-area-inset-bottom))]">
          {children}
          <Button
            size="lg"
            variant="destructive"
            pendingLabel={pendingLabel}
            onClick={onConfirm}
          >
            {confirmLabel}
          </Button>
          <Button size="lg" variant="outline" onClick={onCancel}>
            {cancelLabel}
          </Button>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}
