/** UC-033 : un enregistrement de 2 minutes au plus, jamais gardé par l'API. */
export interface TranscribeAudioCommand {
  audio: Blob;
  language: "fr" | "en";
}
