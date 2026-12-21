import type { ResolvedThemeType, ThemeType } from "../type/ThemeType";

// Also read by the inline script in index.html: keep both in sync.
export const THEME_STORAGE_KEY = "cv-ia:theme";

// Clair par défaut ; « system » reste un choix possible dans le menu du thème.
export const DEFAULT_THEME: ThemeType = "light";

const DARK_MEDIA_QUERY = "(prefers-color-scheme: dark)";

export const isSupportedTheme = (value: unknown): value is ThemeType => {
  return value === "light" || value === "dark" || value === "system";
};

// localStorage (synchronous) rather than localForage: the theme must be known
// before the first paint to avoid a flash of the wrong colors.
export const getSavedTheme = (): ThemeType => {
  try {
    const savedTheme = localStorage.getItem(THEME_STORAGE_KEY);

    return isSupportedTheme(savedTheme) ? savedTheme : DEFAULT_THEME;
  } catch {
    return DEFAULT_THEME;
  }
};

export const saveTheme = (theme: ThemeType): void => {
  try {
    localStorage.setItem(THEME_STORAGE_KEY, theme);
  } catch (error: unknown) {
    if (import.meta.env.DEV) {
      console.error("Unable to save application theme:", error);
    }
  }
};

export const getSystemTheme = (): ResolvedThemeType => {
  return window.matchMedia(DARK_MEDIA_QUERY).matches ? "dark" : "light";
};

export const subscribeToSystemTheme = (onChange: () => void) => {
  const mediaQuery = window.matchMedia(DARK_MEDIA_QUERY);

  mediaQuery.addEventListener("change", onChange);

  return () => mediaQuery.removeEventListener("change", onChange);
};
