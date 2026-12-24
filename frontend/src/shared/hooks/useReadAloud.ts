import { useEffect, useState } from "react";

const synth = () =>
  typeof window !== "undefined" && "speechSynthesis" in window
    ? window.speechSynthesis
    : null;

/**
 * Lire un texte à voix haute, avec la voix du téléphone (rien n'est envoyé).
 * La lecture s'arrête quand on retouche le bouton ou quand on quitte l'écran.
 */
export function useReadAloud(locale: string) {
  const [isReading, setIsReading] = useState(false);

  useEffect(() => () => synth()?.cancel(), []);

  const stop = () => {
    synth()?.cancel();
    setIsReading(false);
  };

  const read = (text: string) => {
    const voice = synth();
    if (!voice) return;
    voice.cancel();
    const speech = new SpeechSynthesisUtterance(text);
    speech.lang = locale;
    speech.rate = 0.95;
    speech.onend = () => setIsReading(false);
    speech.onerror = () => setIsReading(false);
    setIsReading(true);
    voice.speak(speech);
  };

  return { isSupported: synth() !== null, isReading, read, stop };
}

export type ReadAloudBehavior = ReturnType<typeof useReadAloud>;
