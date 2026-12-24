import { CameraIcon, ImagesIcon } from "lucide-react";
import { useRef } from "react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

const ACCEPT = "image/jpeg,image/png,image/webp";

/** UC-040 : prendre une photo, ou en choisir une dans la galerie. */
export function PhotoPickers({
  onPick,
}: {
  onPick: (file: File | undefined) => void;
}) {
  const { formatMessage } = useI18n();
  const camera = useRef<HTMLInputElement>(null);
  const gallery = useRef<HTMLInputElement>(null);
  const sources = [
    {
      input: camera,
      capture: "user",
      Icon: CameraIcon,
      label: formatMessage({ id: "documents.photo.camera" }),
    },
    {
      input: gallery,
      capture: undefined,
      Icon: ImagesIcon,
      label: formatMessage({ id: "documents.photo.gallery" }),
    },
  ] as const;

  return (
    <div className="grid gap-2 sm:grid-cols-2">
      {sources.map(({ input, capture, Icon, label }) => (
        <div key={label} className="contents">
          <input
            ref={input}
            type="file"
            accept={ACCEPT}
            capture={capture}
            className="sr-only"
            tabIndex={-1}
            aria-label={label}
            onChange={(event) => {
              onPick(event.target.files?.[0]);
              event.target.value = "";
            }}
          />
          <Button
            type="button"
            variant="outline"
            size="lg"
            onClick={() => input.current?.click()}
          >
            <Icon aria-hidden="true" />
            {label}
          </Button>
        </div>
      ))}
    </div>
  );
}
