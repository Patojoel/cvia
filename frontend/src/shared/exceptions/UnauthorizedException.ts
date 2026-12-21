import HttpException, { type HttpExceptionOptions } from "./HttpException";

export default class UnauthorizedException extends HttpException {
  constructor(
    options: Omit<HttpExceptionOptions, "status"> = { message: "Unauthorized" },
  ) {
    super({ ...options, status: 401 });

    this.name = "UnauthorizedException";
  }
}
