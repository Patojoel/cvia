import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";
import type { SuccessMessage } from "@/app/store/announce-when";
import { activatePromptVersionAsync } from "@/modules/admin/ai/usecases/activate-prompt-version/ActivatePromptVersionAsync";
import { FakeAiWriteGateway } from "@/modules/admin/ai/tests/unit/FakeAiGateways";
import { addPhoneNumberAsync } from "@/modules/auth/usecases/add-phone-number/AddPhoneNumberAsync";
import { FakeAlertsWriteGateway } from "@/modules/candidate/alerts/tests/unit/FakeAlertsGateways";
import { deleteJobAlertAsync } from "@/modules/candidate/alerts/usecases/delete-job-alert/DeleteJobAlertAsync";
import { setDeadlineRemindersAsync } from "@/modules/candidate/alerts/usecases/set-deadline-reminders/SetDeadlineRemindersAsync";

/** Un fake de l'affichage : il retient ce qu'on lui demande d'annoncer. */
const recorder = () => {
  const shown: SuccessMessage[] = [];
  return {
    shown,
    announce: (success: SuccessMessage) => void shown.push(success),
  };
};

const alertsStore = (writes: FakeAlertsWriteGateway) => {
  const screen = recorder();
  const store = createTestStore({
    announce: screen.announce,
    candidate: { alerts: { alertsWriteGateway: writes } },
  });
  return { store, screen };
};

describe("annonce des actions réussies", () => {
  it("annonce une action réussie de l'espace candidat", async () => {
    const { store, screen } = alertsStore(new FakeAlertsWriteGateway());

    await store.dispatch(deleteJobAlertAsync({ alertId: "a1" }));

    expect(screen.shown).toEqual([{ id: "success.alertStopped" }]);
  });

  it("choisit le texte d'après ce qui a été demandé", async () => {
    const { store, screen } = alertsStore(new FakeAlertsWriteGateway());

    await store.dispatch(setDeadlineRemindersAsync({ remindsDeadlines: true }));
    await store.dispatch(
      setDeadlineRemindersAsync({ remindsDeadlines: false }),
    );

    expect(screen.shown).toEqual([
      { id: "success.remindersOn" },
      { id: "success.remindersOff" },
    ]);
  });

  it("n'annonce rien quand l'action échoue", async () => {
    const writes = new FakeAlertsWriteGateway();
    writes.refusal = new Error("refus") as never;
    const { store, screen } = alertsStore(writes);

    await store.dispatch(deleteJobAlertAsync({ alertId: "a1" }));

    expect(screen.shown).toEqual([]);
  });

  it("annonce une action du compte", async () => {
    const screen = recorder();
    const store = createTestStore({ announce: screen.announce });

    await store.dispatch(
      addPhoneNumberAsync({ phoneNumber: "+237600000000", code: "123456" }),
    );

    expect(screen.shown).toEqual([{ id: "success.phoneAdded" }]);
  });

  it("annonce une action de l'espace admin, et rien sur un refus", async () => {
    const writes = new FakeAiWriteGateway();
    const screen = recorder();
    const store = createTestStore({
      announce: screen.announce,
      admin: { ai: { aiWriteGateway: writes } },
    });
    const command = { prompt: "cv", activeVersion: "2", version: 1 };

    await store.dispatch(activatePromptVersionAsync(command));
    writes.failure = new Error("refus");
    await store.dispatch(activatePromptVersionAsync(command));

    expect(screen.shown).toEqual([{ id: "success.promptActivated" }]);
  });
});
