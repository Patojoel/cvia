import { DownloadIcon, Maximize2Icon, Minimize2Icon } from "lucide-react";
import { useState } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button, buttonVariants } from "@/components/ui/button";
import { Choice } from "@/components/ui/choice-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { qrPath } from "../../../../models/qrCode";
import { downloadQrPng, useQrCode } from "../useQrCode";

/** Toujours noir sur blanc avec sa marge, même en thème sombre : sinon il ne se lit pas. */
export function QrCard({ url }: { url: string }) {
  const { formatMessage } = useI18n();
  const { matrix, hasFailed, retry } = useQrCode(url);
  const [isLarge, setIsLarge] = useState(false);

  if (hasFailed)
    return (
      <ActionError
        message={formatMessage({ id: "sharing.qr.failed" })}
        onRetry={retry}
      />
    );
  if (!matrix)
    return <BlockLoader label={formatMessage({ id: "loading.qr" })} />;

  return (
    <div className="flex flex-col items-center gap-2">
      <svg
        viewBox={`0 0 ${matrix.size} ${matrix.size}`}
        shapeRendering="crispEdges"
        role="img"
        aria-label={formatMessage({ id: "sharing.qr.label" })}
        className={cn(
          "aspect-square w-full rounded-lg bg-white",
          isLarge ? "max-w-full" : "max-w-48",
        )}
      >
        <path fill="#000" d={qrPath(matrix)} />
      </svg>
      <div className="flex flex-wrap justify-center gap-2">
        <Choice
          pressed={isLarge}
          onPressedChange={setIsLarge}
          className={buttonVariants({ variant: "ghost" })}
        >
          {isLarge ? (
            <Minimize2Icon aria-hidden="true" />
          ) : (
            <Maximize2Icon aria-hidden="true" />
          )}
          {formatMessage({
            id: isLarge ? "sharing.qr.small" : "sharing.qr.large",
          })}
        </Choice>
        <Button
          type="button"
          variant="ghost"
          onClick={() => downloadQrPng(matrix)}
        >
          <DownloadIcon aria-hidden="true" />
          {formatMessage({ id: "sharing.qr.download" })}
        </Button>
      </div>
    </div>
  );
}
