const apiBaseUrl = import.meta.env.VITE_API_BASE_URL;

if (!apiBaseUrl) {
  throw new Error(
    "VITE_API_BASE_URL est obligatoire (voir frontend/.env.example).",
  );
}

/** URL de l'API, préfixe `/api/v1` compris. */
export const API_BASE_URL: string = apiBaseUrl;

/** Origine de l'API, pour les routes hors `/api/v1` (ex. `/health`). */
export const API_ORIGIN = new URL(
  API_BASE_URL,
  globalThis.location?.origin ?? "http://localhost",
).origin;

export const IS_DEV_MODE = import.meta.env.DEV;

export const DEFAULT_PAGINATION_LIMIT = 20;
