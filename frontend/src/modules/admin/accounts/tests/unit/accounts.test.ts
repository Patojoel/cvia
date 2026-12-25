import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminAccountsApi } from "../../infra/api/accountsApi";
import { AccountsFactory } from "../../infra/repo/factory/AccountsFactory";
import { adjustCreditsAsync } from "../../usecases/adjust-credits/AdjustCreditsAsync";
import type { AdjustCreditsCommand } from "../../usecases/adjust-credits/AdjustCreditsCommand";
import {
  FakeAccountsReadGateway,
  FakeAccountsWriteGateway,
} from "./FakeAccountsGateways";

const COMMAND: AdjustCreditsCommand = {
  userId: "u1",
  amount: 3,
  reason: "task_refund",
  comment: "Tâche échouée deux fois.",
  sourceId: "job-1",
  idempotencyKey: "0193d5a0-0000-7000-8000-0000000000aa",
};

function setup() {
  const read = new FakeAccountsReadGateway();
  const write = new FakeAccountsWriteGateway();
  const test = createTestStore({
    admin: {
      accounts: { accountsReadGateway: read, accountsWriteGateway: write },
    },
  });
  return { ...test, read, write };
}

describe("Fiche de support (UC-075, UC-076)", () => {
  it("relit la fiche après une correction", async () => {
    const { dispatch, read, write } = setup();
    const view = dispatch(
      adminAccountsApi.endpoints.getSupportAccount.initiate("u1"),
    );
    await view.unwrap();

    await dispatch(adjustCreditsAsync(COMMAND)).unwrap();

    await vi.waitFor(() => expect(read.views).toBe(2));
    expect(write.commands).toEqual([COMMAND]);
    view.unsubscribe();
  });

  it("rend le code du refus, sans relire la fiche", async () => {
    const { dispatch, read, write } = setup();
    write.failure = new HttpException({
      status: 422,
      message: "",
      code: "INSUFFICIENT_CREDITS",
    });
    const view = dispatch(
      adminAccountsApi.endpoints.getSupportAccount.initiate("u1"),
    );
    await view.unwrap();

    const result = await dispatch(adjustCreditsAsync(COMMAND));

    expect(result.payload).toMatchObject({ code: "INSUFFICIENT_CREDITS" });
    expect(read.views).toBe(1);
    view.unsubscribe();
  });

  it("n'envoie dans le corps ni l'identifiant ni la clé, et absorbe une nature inconnue", () => {
    expect(AccountsFactory.toAdjustApi(COMMAND)).toEqual({
      amount: 3,
      reason: "task_refund",
      comment: "Tâche échouée deux fois.",
      sourceId: "job-1",
    });
    expect(
      AccountsFactory.toAdjustApi({
        ...COMMAND,
        reason: "commercial_gesture",
        sourceId: null,
      }),
    ).toMatchObject({ sourceId: null });
    const sheet = AccountsFactory.fromSupportApi({
      account: new FakeAccountsReadGateway().sheet.account,
      balance: { available: 0, offered: 0, nextOfferedExpiry: null },
      movements: [
        {
          kind: "mystery",
          amount: 1,
          createdAt: "2026-12-20T10:00:00Z",
          expiresAt: null,
          adjustmentReason: null,
        },
      ],
      payments: [],
      aiJobs: [
        {
          id: "job-1",
          requestedAt: "2026-12-20T10:00:00Z",
          kind: "cv.tailor",
          status: "failed",
          errorCode: null,
          reservedCredits: 3,
          reservationOutcome: "refunded",
        },
      ],
    });
    expect(sheet.aiJobs[0]?.id).toBe("job-1");
    expect(sheet.movements[0]?.kind).toBe("other");
  });
});
