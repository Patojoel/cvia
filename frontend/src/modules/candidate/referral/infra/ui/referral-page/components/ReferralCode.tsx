import { CopyIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ReferralPageBehavior } from "../useReferralPage";

/** Le code en grand, à dicter ou à copier ; la mascotte tant qu'il n'est pas prêt. */
export function ReferralCode({
  code,
  copy,
  onCopy,
}: {
  code: string | null;
  copy: ReferralPageBehavior["copy"];
  onCopy: () => void;
}) {
  const { formatMessage } = useI18n();

  if (code === null) {
    return (
      <BlockLoader label={formatMessage({ id: "loading.referralCode" })} />
    );
  }

  return (
    <div className="surface flex flex-col items-center gap-2 p-3 text-center">
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "referral.code.label" })}
      </p>
      <p className="font-mono text-3xl font-semibold tracking-widest break-all select-all">
        {code}
      </p>
      <Button variant="outline" onClick={onCopy}>
        <CopyIcon aria-hidden="true" />
        {formatMessage({ id: "referral.code.copy" })}
      </Button>
      <p aria-live="polite" className="text-sm empty:hidden">
        {copy === "done" && formatMessage({ id: "referral.code.copy.done" })}
      </p>
      <ActionError
        message={
          copy === "failed" &&
          formatMessage({ id: "referral.code.copy.failed" })
        }
        onRetry={onCopy}
      />
    </div>
  );
}
