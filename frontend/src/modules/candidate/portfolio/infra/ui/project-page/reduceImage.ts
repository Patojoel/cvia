import { encodeWithin, fitWithin } from "../../../models/imageResize";

/** Réduit une image sur le téléphone ; rejette si elle ne se lit pas. */
export async function reduceImage(file: File): Promise<Blob> {
  const bitmap = await createImageBitmap(file, {
    imageOrientation: "from-image",
  });
  const canvas = document.createElement("canvas");
  try {
    const blob = await encodeWithin(({ maxSide, type, quality }) => {
      const { width, height } = fitWithin(bitmap.width, bitmap.height, maxSide);
      canvas.width = width;
      canvas.height = height;
      const context = canvas.getContext("2d")!;
      // Le JPEG n'a pas de transparence : le fond serait noir.
      context.fillStyle = "#fff";
      context.fillRect(0, 0, width, height);
      context.drawImage(bitmap, 0, 0, width, height);
      return new Promise((resolve, reject) =>
        canvas.toBlob(
          (result) => (result ? resolve(result) : reject(new Error("toBlob"))),
          type,
          quality,
        ),
      );
    });
    if (!blob) throw new Error("too-large");
    return blob;
  } finally {
    bitmap.close();
  }
}
