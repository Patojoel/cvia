import { useEffect, useState } from "react";

/** L'heure du téléphone, relue chaque seconde : juste même après une veille. */
export function useNow(): number {
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);

  return now;
}
