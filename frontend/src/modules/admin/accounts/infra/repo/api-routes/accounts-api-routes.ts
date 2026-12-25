const ACCOUNTS = "admin/accounts";

export const ACCOUNTS_API_ROUTES = {
  search: `${ACCOUNTS}/search`,
  views: (userId: string) => `${ACCOUNTS}/${encodeURIComponent(userId)}/views`,
  creditAdjustments: (userId: string) =>
    `${ACCOUNTS}/${encodeURIComponent(userId)}/credit-adjustments`,
};
