import { ChevronDownIcon, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";

import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { useIsMobile } from "@/shared/hooks/use-mobile";

/**
 * Une ligne du formulaire qui ouvre son choix dans une feuille : en bas sur
 * téléphone, sur le côté sur ordinateur (toute la hauteur pour le calendrier).
 */
export function PickerRow({
  icon: Icon,
  label,
  value,
  title,
  open,
  onOpenChange,
  children,
}: {
  icon: LucideIcon;
  label: string;
  value: string;
  /** Le titre de la feuille ouverte. */
  title: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  children: ReactNode;
}) {
  const isMobile = useIsMobile();

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetTrigger className="flex min-h-14 w-full items-center gap-3 px-3 py-2 text-left outline-none focus-visible:bg-muted md:px-4">
        <Icon className="size-5 shrink-0 text-primary" aria-hidden="true" />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="text-xs text-muted-foreground">{label}</span>
          <span className="font-semibold wrap-anywhere">{value}</span>
        </span>
        <ChevronDownIcon className="size-5 shrink-0" aria-hidden="true" />
      </SheetTrigger>
      <SheetContent
        side={isMobile ? "bottom" : "right"}
        className={isMobile ? "max-h-[92dvh] rounded-t-2xl" : undefined}
      >
        <SheetHeader className="p-3 pr-14">
          <SheetTitle>{title}</SheetTitle>
        </SheetHeader>
        {/* `pt-1` : le contour du premier champ ne doit pas être rogné. */}
        <div className="flex min-h-0 flex-col gap-3 overflow-y-auto px-3 pt-1 pb-[calc(0.75rem+env(safe-area-inset-bottom))]">
          {children}
        </div>
      </SheetContent>
    </Sheet>
  );
}
