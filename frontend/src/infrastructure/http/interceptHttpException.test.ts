import { describe, expect, it } from "vitest";

import { getErrorState } from "@/shared/errors/getErrorState";

import { interceptHttpException } from "./interceptHttpException";

const problem = (status: number, body: object) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/problem+json" },
  });

const errorOf = async (response: Response) =>
  getErrorState(
    await interceptHttpException(response).catch((error: unknown) => error),
  );

describe("Erreurs de l'API (ProblemDetails)", () => {
  it("laisse passer une réponse réussie", async () => {
    await expect(
      interceptHttpException(new Response("{}", { status: 200 })),
    ).resolves.toBeUndefined();
  });

  it("garde le code métier d'un refus (422)", async () => {
    const response = problem(422, {
      status: 422,
      detail: "Solde insuffisant",
      code: "billing.insufficient_credits",
    });

    expect(await errorOf(response)).toEqual({
      kind: "business",
      status: 422,
      code: "billing.insufficient_credits",
      fieldErrors: undefined,
    });
  });

  it("garde les erreurs par champ d'une validation (400)", async () => {
    const response = problem(400, {
      status: 400,
      title: "One or more validation errors occurred.",
      errors: { Email: ["The Email field is required."] },
    });

    expect(await errorOf(response)).toMatchObject({
      kind: "validation",
      fieldErrors: { Email: ["The Email field is required."] },
    });
  });

  it.each([
    [401, "unauthorized"],
    [403, "forbidden"],
    [404, "notFound"],
    [409, "conflict"],
    [429, "rateLimited"],
    [500, "server"],
    [503, "server"],
  ])("classe le statut %i en %s", async (status, kind) => {
    expect((await errorOf(problem(status, { status }))).kind).toBe(kind);
  });

  it.each([401, 403, 503])(
    "garde le code métier d'une réponse %i",
    async (status) => {
      const response = problem(status, { status, code: "OTP_DELIVERY_FAILED" });

      expect((await errorOf(response)).code).toBe("OTP_DELIVERY_FAILED");
    },
  );

  it("garde le délai d'attente et les tentatives restantes d'un refus", async () => {
    const response = problem(422, {
      status: 422,
      code: "OTP_INVALID",
      remainingAttempts: 2,
      retryAfterSeconds: 900,
    });

    expect(await errorOf(response)).toMatchObject({
      code: "OTP_INVALID",
      remainingAttempts: 2,
      retryAfterSeconds: 900,
    });
  });

  it("accepte une erreur sans corps JSON", async () => {
    expect((await errorOf(new Response("", { status: 404 }))).kind).toBe(
      "notFound",
    );
  });
});
