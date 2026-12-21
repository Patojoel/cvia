import HttpException from "@/shared/exceptions/HttpException";
import InternalServerException from "@/shared/exceptions/InternalServerException";
import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";

/**
 * Nature de l'erreur. L'écran affiche la traduction `errors.<kind>` :
 * aucun message de l'API n'est affiché tel quel (textes FR/EN, CLAUDE.md).
 */
export type ErrorKind =
  | "network"
  | "unauthorized"
  | "forbidden"
  | "notFound"
  | "conflict"
  | "validation"
  | "business"
  | "rateLimited"
  | "server"
  | "unknown";

/** Erreur sérialisable, rangée dans Redux (RTK Query, thunks). */
export interface ErrorState {
  kind: ErrorKind;
  status?: number;
  /** Code métier de l'API : un module peut le traduire plus finement. */
  code?: string;
  fieldErrors?: Record<string, string[]>;
  /** Tentatives restantes (ex. code OTP faux). */
  remainingAttempts?: number;
  /** Secondes avant de pouvoir réessayer. */
  retryAfterSeconds?: number;
}

const numberIn = (details: unknown, key: string): number | undefined => {
  if (typeof details !== "object" || details === null) return undefined;
  const value = (details as Record<string, unknown>)[key];
  return typeof value === "number" ? value : undefined;
};

const kindOfStatus = (status: number): ErrorKind => {
  switch (status) {
    case 400:
      return "validation";
    case 401:
      return "unauthorized";
    case 403:
      return "forbidden";
    case 404:
      return "notFound";
    case 409:
      return "conflict";
    case 422:
      return "business";
    case 429:
      return "rateLimited";
    default:
      return status >= 500 ? "server" : "unknown";
  }
};

/** N'ajoute la clé que si la valeur existe : l'état reste comparable par `toEqual`. */
const withNumber = (
  key: "remainingAttempts" | "retryAfterSeconds",
  value?: number,
) => (value === undefined ? {} : { [key]: value });

export const getErrorState = (error: unknown): ErrorState => {
  if (error instanceof HttpException) {
    return {
      kind: kindOfStatus(error.status),
      status: error.status,
      code: error.code,
      fieldErrors: error.fieldErrors,
      ...withNumber(
        "remainingAttempts",
        numberIn(error.details, "remainingAttempts"),
      ),
      ...withNumber(
        "retryAfterSeconds",
        numberIn(error.details, "retryAfterSeconds"),
      ),
    };
  }

  if (error instanceof InternetErrorException) {
    return { kind: "network" };
  }

  if (error instanceof InternalServerException) {
    return { kind: "server" };
  }

  return { kind: "unknown" };
};
