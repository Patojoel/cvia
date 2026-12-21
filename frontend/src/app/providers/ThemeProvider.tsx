import {
  useCallback,
  useLayoutEffect,
  useMemo,
  useState,
  useSyncExternalStore,
  type PropsWithChildren,
} from "react";

import {
  getSavedTheme,
  getSystemTheme,
  saveTheme,
  subscribeToSystemTheme,
} from "@/lib/theme/config/theme-config";
import { ThemeContext } from "@/lib/theme/context/ThemeContext";
import type { ThemeType } from "@/lib/theme/type/ThemeType";

export function ThemeProvider({ children }: PropsWithChildren) {
  const [theme, setThemeState] = useState<ThemeType>(getSavedTheme);

  const systemTheme = useSyncExternalStore(
    subscribeToSystemTheme,
    getSystemTheme,
  );

  const resolvedTheme = theme === "system" ? systemTheme : theme;

  // Change theme globally.
  const setTheme = useCallback((nextTheme: ThemeType) => {
    setThemeState(nextTheme);
    saveTheme(nextTheme);
  }, []);

  // Synchronize the HTML document.
  useLayoutEffect(() => {
    document.documentElement.classList.toggle("dark", resolvedTheme === "dark");
  }, [resolvedTheme]);

  const contextValue = useMemo(
    () => ({ theme, resolvedTheme, setTheme }),
    [theme, resolvedTheme, setTheme],
  );

  return (
    <ThemeContext.Provider value={contextValue}>
      {children}
    </ThemeContext.Provider>
  );
}
