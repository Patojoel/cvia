import js from "@eslint/js";
import { defineConfig, globalIgnores } from "eslint/config";
import reactHooks from "eslint-plugin-react-hooks";
import reactRefresh from "eslint-plugin-react-refresh";
import globals from "globals";
import tseslint from "typescript-eslint";

export default defineConfig([
  globalIgnores(["dist", "dev-dist", "src/shared/api/openapi.d.ts"]),
  {
    files: ["**/*.{ts,tsx}"],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      globals: globals.browser,
    },
    rules: {
      // Règle d'architecture : un gateway HTTP ne s'importe que dans les
      // fichiers d'injection modules/**/config/*ExtraArgument*.ts.
      "no-restricted-imports": [
        "error",
        {
          patterns: [
            {
              group: ["**/infra/repo/read/*", "**/infra/repo/write/*"],
              message:
                "Un Http*Gateway s'injecte par extraArgument (modules/**/config/*ExtraArgument*.ts), jamais en import direct.",
            },
          ],
        },
      ],
    },
  },
  {
    files: ["src/modules/**/config/*ExtraArgument*.ts"],
    rules: { "no-restricted-imports": "off" },
  },
  {
    // shadcn/ui exporte composants et variantes depuis le même fichier.
    files: ["src/components/ui/**/*.tsx"],
    rules: { "react-refresh/only-export-components": "off" },
  },
]);
