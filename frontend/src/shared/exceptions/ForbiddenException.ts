import HttpException, { type HttpExceptionOptions } from "./HttpException";

export default class ForbiddenException extends HttpException {
  constructor(
    options: Omit<HttpExceptionOptions, "status"> = { message: "Forbidden" },
  ) {
    super({ ...options, status: 403 });

    this.name = "ForbiddenException";
  }
}
