/** UC-034 R8 : 10 Mo au plus ; le type exact est vérifié par l'API sur le contenu. */
export const MAX_CV_FILE_BYTES = 10 * 1024 * 1024;
export const CV_FILE_ACCEPT =
  ".pdf,.docx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document,image/jpeg,image/png,image/webp";
export const CV_PHOTO_ACCEPT = "image/jpeg,image/png,image/webp";

/** UC-033 : 2 minutes au plus ; l'enregistrement s'arrête seul. */
export const MAX_VOICE_SECONDS = 120;

export type CvFileProblem = "tooLarge" | "empty" | null;

export const cvFileProblem = (size: number): CvFileProblem =>
  size === 0 ? "empty" : size > MAX_CV_FILE_BYTES ? "tooLarge" : null;

/**
 * UC-033 : formats d'enregistrement par ordre de préférence. Gemini lit l'Ogg
 * et le MP4 (AAC) ; le WebM, seul format de certains navigateurs, reste le
 * dernier choix.
 */
export const VOICE_TYPES = ["audio/ogg;codecs=opus", "audio/mp4", "audio/webm"];

export const preferredVoiceType = (
  isSupported: (type: string) => boolean,
): string | undefined => VOICE_TYPES.find(isSupported);
