export default class InternalServerException extends Error {
  constructor(message = "Internal server error") {
    super(message);

    this.name = "InternalServerException";

    Object.setPrototypeOf(this, new.target.prototype);
  }
}
