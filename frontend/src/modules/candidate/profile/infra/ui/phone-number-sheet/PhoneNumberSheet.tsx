import { useState } from "react";

import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CodeStep } from "./components/CodeStep";
import { NumberStep } from "./components/NumberStep";
import type { SentCode } from "./components/useNumberStep";

interface PhoneNumberSheetProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Une phrase de plus sous le titre (ex. la condition des crédits offerts). */
  note?: string;
}

/**
 * UC-012 (E20, et rappel de l'accueil) : un compte sans numéro saisit son
 * numéro, reçoit un code dans la langue du compte, puis le saisit. Le numéro
 * devient celui du compte et la feuille se ferme.
 */
export function PhoneNumberSheet({
  open,
  onOpenChange,
  note,
}: PhoneNumberSheetProps) {
  const { formatMessage } = useI18n();
  const [sent, setSent] = useState<SentCode | null>(null);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({
              id: sent ? "auth.otp.title" : "pages.profile.phoneSheet.title",
            })}
          </SheetTitle>
          {!sent && (
            <SheetDescription>
              {formatMessage({ id: "pages.profile.phoneSheet.description" })}
              {note && ` ${note}`}
            </SheetDescription>
          )}
        </SheetHeader>

        <div className="px-4 pb-6">
          {sent ? (
            <CodeStep
              sent={sent}
              onChangeNumber={() => setSent(null)}
              onAdded={() => onOpenChange(false)}
            />
          ) : (
            <NumberStep onSent={setSent} />
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}
