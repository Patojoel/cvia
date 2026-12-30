import { CheckIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { ModalActions } from "@/components/ui/modal";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { LivePreview } from "../components/LivePreview";
import type { MySiteBehavior } from "../useMySite";
import { PalettePicker, TemplatePicker } from "./StylePickers";
import { useStyle } from "./useStyle";

/** UC-117 R3 : la fenêtre « Style », l'aperçu toujours sous les yeux. */
export function StylePanel({
  mine,
  onSaved,
}: {
  mine: MySiteBehavior;
  onSaved: () => void;
}) {
  const { formatMessage } = useI18n();
  const style = useStyle(mine, onSaved);

  return (
    <>
      <div className="flex flex-col gap-3 lg:grid lg:grid-cols-[minmax(0,1fr)_24rem] lg:items-start lg:gap-5">
        {style.preview && (
          <div className="sticky -top-3 z-10 -mx-3 -mt-3 bg-background px-3 pt-3 pb-1 md:-mx-4 md:px-4 lg:static lg:m-0 lg:p-0">
            <LivePreview
              site={style.preview.site}
              label={formatMessage({ id: "portfolio.preview.label" })}
              className="h-52 rounded-2xl border md:h-64 lg:h-[min(34rem,calc(92dvh-11rem))]"
            />
            {style.preview.isExample && (
              <p className="pt-1 text-center text-xs text-muted-foreground">
                {formatMessage({ id: "portfolio.style.examples" })}
              </p>
            )}
          </div>
        )}
        <div className="flex min-w-0 flex-col gap-3">
          <TemplatePicker style={style} />
          <h3 className="font-semibold">
            {formatMessage({ id: "portfolio.style.palettes" })}
          </h3>
          <PalettePicker style={style} />
        </div>
      </div>
      <ModalActions>
        <ActionError message={style.errorMessage} onRetry={style.retry} />
        <Button
          type="button"
          size="lg"
          className="lg:w-80 lg:self-end"
          pendingLabel={style.isSaving && formatMessage({ id: "loading.save" })}
          onClick={() => style.save("style")}
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.style.keep" })}
        </Button>
      </ModalActions>
    </>
  );
}
