export class InternetErrorException extends Error {
  constructor(message = "Network unreachable") {
    super(message);

    this.name = "InternetErrorException";

    Object.setPrototypeOf(this, new.target.prototype);
  }
}
