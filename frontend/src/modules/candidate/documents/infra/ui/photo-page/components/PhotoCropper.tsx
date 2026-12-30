import { useEffect, useRef, type PointerEvent } from "react";

import { Slider } from "@/components/ui/slider";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { cropRect, MAX_ZOOM, type PhotoCrop } from "../../../../models/CvPhoto";

/**
 * Le cadre carré : l'image se dessine telle qu'elle sera envoyée. On glisse
 * pour placer le visage, le curseur règle la taille.
 */
export function PhotoCropper({
  source,
  crop,
  onDrag,
  onZoom,
}: {
  source: ImageBitmap;
  crop: PhotoCrop;
  onDrag: (dx: number, dy: number, frame: number) => void;
  onZoom: (zoom: number) => void;
}) {
  const { formatMessage } = useI18n();
  const canvas = useRef<HTMLCanvasElement>(null);
  const last = useRef<{ x: number; y: number } | null>(null);

  useEffect(() => {
    const element = canvas.current;
    const context = element?.getContext("2d");
    if (!element || !context) return;
    const rect = cropRect(source, crop);
    context.drawImage(
      source,
      rect.sx,
      rect.sy,
      rect.size,
      rect.size,
      0,
      0,
      element.width,
      element.height,
    );
  }, [source, crop]);

  const down = (event: PointerEvent<HTMLCanvasElement>) => {
    event.currentTarget.setPointerCapture(event.pointerId);
    last.current = { x: event.clientX, y: event.clientY };
  };
  const move = (event: PointerEvent<HTMLCanvasElement>) => {
    if (!last.current) return;
    onDrag(
      event.clientX - last.current.x,
      event.clientY - last.current.y,
      event.currentTarget.getBoundingClientRect().width,
    );
    last.current = { x: event.clientX, y: event.clientY };
  };
  const up = () => {
    last.current = null;
  };

  return (
    <div className="flex flex-col gap-4">
      <canvas
        ref={canvas}
        width={480}
        height={480}
        className="mx-auto aspect-square w-full max-w-xs touch-none rounded-2xl border bg-muted"
        onPointerDown={down}
        onPointerMove={move}
        onPointerUp={up}
        onPointerCancel={up}
        aria-label={formatMessage({ id: "documents.photo.dragHint" })}
      />
      <p className="text-center text-sm text-muted-foreground">
        {formatMessage({ id: "documents.photo.dragHint" })}
      </p>
      <div className="flex min-h-11 items-center gap-3">
        <span aria-hidden="true" className="text-sm font-medium">
          {formatMessage({ id: "documents.photo.zoom" })}
        </span>
        <Slider
          aria-label={formatMessage({ id: "documents.photo.zoom" })}
          min={1}
          max={MAX_ZOOM}
          step={0.05}
          value={crop.zoom}
          onChange={onZoom}
          className="flex-1"
        />
      </div>
    </div>
  );
}
