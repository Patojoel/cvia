export interface HttpExceptionOptions {
  status: number;
  message: string;
  /** Code métier renvoyé par l'API (`ProblemDetails.code`), ex. `cv.not_found`. */
  code?: string;
  /** Erreurs de validation par champ (`ProblemDetails.errors`). */
  fieldErrors?: Record<string, string[]>;
  details?: unknown;
}

/** Réponse HTTP en erreur (4xx). Le message est technique : l'écran affiche une clé de traduction. */
export default class HttpException extends Error {
  public readonly status: number;
  public readonly code?: string;
  public readonly fieldErrors?: Record<string, string[]>;
  public readonly details?: unknown;

  constructor(options: HttpExceptionOptions) {
    super(options.message);

    this.name = "HttpException";
    this.status = options.status;
    this.code = options.code;
    this.fieldErrors = options.fieldErrors;
    this.details = options.details;

    Object.setPrototypeOf(this, new.target.prototype);
  }
}
