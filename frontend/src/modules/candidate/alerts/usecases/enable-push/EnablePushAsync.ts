import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";
import type { AppDependencies } from "@/app/config/dependencies";
import { generateUuid } from "@/shared/utils/generateUuid";

import { pushSubscriptionStorage } from "../../infra/storage/pushSubscriptionStorage";
import type { EnablePushCommand } from "./EnablePushCommand";
import type { EnablePushResponse } from "./EnablePushResponse";

async function enable(
  { pushDevice, alertsWriteGateway }: AppDependencies["candidate"]["alerts"],
  { publicKey }: EnablePushCommand,
): Promise<EnablePushResponse> {
  // Premier appel, avant toute attente : le navigateur exige le clic.
  const permission = await pushDevice.requestPermission();
  if (permission !== "granted")
    return { outcome: permission === "denied" ? "denied" : "dismissed" };

  const endpoint = await pushDevice.subscribe(publicKey);
  const id = pushSubscriptionStorage.read() ?? generateUuid();
  await alertsWriteGateway.savePushSubscription({ id, endpoint });
  // Gardé seulement une fois accepté par l'API : sinon l'écran repropose.
  pushSubscriptionStorage.write(id);
  return { outcome: "on" };
}

export const enablePushAsync = createAppAsyncThunk<
  EnablePushResponse,
  EnablePushCommand
>("alerts/enablePush", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall: enable(extra.candidate.alerts, command),
    rejectWithValue,
  }),
);
