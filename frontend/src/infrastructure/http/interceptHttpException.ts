import HttpException from "@/shared/exceptions/HttpException";
import ForbiddenException from "@/shared/exceptions/ForbiddenException";
import UnauthorizedException from "@/shared/exceptions/UnauthorizedException";

import type { ProblemDetails } from "./ProblemDetails";

/** Transforme une réponse en erreur (ProblemDetails de l'API .NET) en exception typée. */
export const interceptHttpException = async (
  response: Response,
): Promise<void> => {
  if (response.ok) {
    return;
  }

  const problem = (await response
    .clone()
    .json()
    .catch(() => undefined)) as ProblemDetails | undefined;

  const status = response.status;
  const options = {
    status,
    message: problem?.detail ?? problem?.title ?? response.statusText,
    // Le code métier sert aussi sur 401, 403 et 5xx (ex. OTP_DELIVERY_FAILED).
    code: problem?.code,
    fieldErrors: problem?.errors,
    details: problem,
  };

  if (status === 401) {
    throw new UnauthorizedException(options);
  }

  if (status === 403) {
    throw new ForbiddenException(options);
  }

  throw new HttpException(options);
};
