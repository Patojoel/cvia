import { useEffect, useState } from "react";

/** Compte à rebours en secondes (renvoi d'un code), relançable avec une autre durée. */
export function useCountdown(seconds: number) {
  const [remaining, setRemaining] = useState(seconds);

  useEffect(() => {
    if (remaining <= 0) return;
    const timer = window.setTimeout(() => setRemaining((r) => r - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [remaining]);

  return { remaining, restart: (next: number) => setRemaining(next) };
}
