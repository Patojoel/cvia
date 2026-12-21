/** Corps d'erreur de l'API .NET (RFC 9457, `AddProblemDetails`). */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  /** Code métier ajouté par `DomainExceptionHandler`. */
  code?: string;
  /** Erreurs de validation (`ValidationProblemDetails`). */
  errors?: Record<string, string[]>;
  /** Tentatives restantes (code OTP faux). */
  remainingAttempts?: number;
  /** Secondes avant de pouvoir réessayer (blocage, renvoi trop tôt, limite). */
  retryAfterSeconds?: number;
}
