import { invalidateWhen } from "@/app/store/invalidate-when";

import { adjustCreditsAsync } from "../../usecases/adjust-credits/AdjustCreditsAsync";

export const adminAccountsCacheInvalidations = [
  invalidateWhen(adjustCreditsAsync, [
    "AdminAccounts",
    { type: "AdminAudit", id: "LIST" },
  ]),
];
