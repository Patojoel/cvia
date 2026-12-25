import { describe, expect, it } from "vitest";

import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";

import { lazyGateway } from "./lazyGateway";

class Greeter {
  private readonly word = "bonjour";
  async greet(name: string) {
    return `${this.word} ${name}`;
  }
}

describe("lazyGateway", () => {
  it("ne charge l'adaptateur qu'au premier appel, une seule fois", async () => {
    let loads = 0;
    const gateway = lazyGateway<Greeter>(async () => {
      loads += 1;
      return new Greeter();
    });

    expect(loads).toBe(0);
    await expect(gateway.greet("Awa")).resolves.toBe("bonjour Awa");
    await gateway.greet("Paul");
    expect(loads).toBe(1);
  });

  it("un morceau non téléchargé est une erreur réseau, et se redemande", async () => {
    let loads = 0;
    const gateway = lazyGateway<Greeter>(async () => {
      loads += 1;
      if (loads === 1) throw new TypeError("Failed to fetch");
      return new Greeter();
    });

    await expect(gateway.greet("Awa")).rejects.toBeInstanceOf(
      InternetErrorException,
    );
    await expect(gateway.greet("Awa")).resolves.toBe("bonjour Awa");
  });
});
