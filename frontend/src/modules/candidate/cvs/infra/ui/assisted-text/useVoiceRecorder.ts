import { useEffect, useRef, useState } from "react";

import { MAX_VOICE_SECONDS, preferredVoiceType } from "../../../models/cvFiles";

/**
 * UC-033 : enregistre la voix (MediaRecorder) et s'arrête seul à 2 minutes.
 * Sans micro ni MediaRecorder (vieux navigateur), `supported` vaut faux et
 * l'écran ne propose que l'écrit.
 */
export function useVoiceRecorder(onRecorded: (audio: Blob) => void) {
  const recorder = useRef<MediaRecorder | null>(null);
  const chunks = useRef<Blob[]>([]);
  const [recording, setRecording] = useState(false);
  const [seconds, setSeconds] = useState(0);
  const [denied, setDenied] = useState(false);
  const supported =
    typeof window !== "undefined" &&
    "MediaRecorder" in window &&
    !!navigator.mediaDevices;

  useEffect(() => {
    if (!recording) return;
    const timer = window.setInterval(() => setSeconds((s) => s + 1), 1000);
    return () => window.clearInterval(timer);
  }, [recording]);

  useEffect(() => {
    if (recording && seconds >= MAX_VOICE_SECONDS) recorder.current?.stop();
  }, [recording, seconds]);

  const start = async () => {
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      const mimeType = preferredVoiceType((type) =>
        MediaRecorder.isTypeSupported(type),
      );
      const media = new MediaRecorder(
        stream,
        mimeType ? { mimeType } : undefined,
      );
      chunks.current = [];
      media.ondataavailable = (event) => chunks.current.push(event.data);
      media.onstop = () => {
        stream.getTracks().forEach((track) => track.stop());
        setRecording(false);
        const audio = new Blob(chunks.current, { type: media.mimeType });
        if (audio.size > 0) onRecorded(audio);
      };
      recorder.current = media;
      setSeconds(0);
      setDenied(false);
      media.start();
      setRecording(true);
    } catch {
      setDenied(true);
    }
  };

  /** Annuler : l'enregistrement est jeté, rien n'est envoyé. */
  const cancel = () => {
    const media = recorder.current;
    if (!media) return;
    media.ondataavailable = null;
    chunks.current = [];
    media.onstop = () => {
      media.stream.getTracks().forEach((track) => track.stop());
      setRecording(false);
    };
    media.stop();
  };

  return {
    supported,
    recording,
    seconds,
    maxSeconds: MAX_VOICE_SECONDS,
    denied,
    start: () => void start(),
    stop: () => recorder.current?.stop(),
    cancel,
  };
}

export type VoiceRecorderBehavior = ReturnType<typeof useVoiceRecorder>;
