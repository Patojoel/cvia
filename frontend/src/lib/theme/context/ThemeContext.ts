import { createContext } from "react";
import type { ResolvedThemeType, ThemeType } from "../type/ThemeType";

export interface ThemeContextType {
  theme: ThemeType;
  resolvedTheme: ResolvedThemeType;
  setTheme: (theme: ThemeType) => void;
}

export const ThemeContext = createContext<ThemeContextType | undefined>(
  undefined,
);
