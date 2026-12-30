import { useEffect, useState } from "react";

import { qrPixelScale, type QrMatrix } from "../../../models/qrCode";

/** La bibliothèque de QR code (`uqr`) n'est téléchargée qu'à l'ouverture d'un lien. */
export function useQrCode(url: string) {
  const [result, setResult] = useState<{
    url: string;
    matrix: QrMatrix | null;
  } | null>(null);

  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let isCurrent = true;
    import("uqr")
      .then(({ encode }) => {
        const { size, data } = encode(url, { ecc: "M", border: 4 });
        if (isCurrent) setResult({ url, matrix: { size, data } });
      })
      .catch(() => {
        if (isCurrent) setResult({ url, matrix: null });
      });
    return () => {
      isCurrent = false;
    };
  }, [url, attempt]);

  const current = result?.url === url ? result : null;
  return {
    matrix: current?.matrix ?? null,
    hasFailed: current !== null && current.matrix === null,
    retry: () => {
      setResult(null);
      setAttempt((count) => count + 1);
    },
  };
}

/** Une image PNG noire sur blanc, assez grande pour l'impression. */
export function downloadQrPng({ size, data }: QrMatrix): void {
  const scale = qrPixelScale(size);
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = size * scale;
  const context = canvas.getContext("2d");
  if (!context) return;
  context.fillStyle = "#fff";
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.fillStyle = "#000";
  data.forEach((row, y) =>
    row.forEach((dark, x) => {
      if (dark) context.fillRect(x * scale, y * scale, scale, scale);
    }),
  );
  canvas.toBlob((blob) => {
    if (!blob) return;
    const href = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = href;
    link.download = "qr-code.png";
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(href), 1000);
  }, "image/png");
}
