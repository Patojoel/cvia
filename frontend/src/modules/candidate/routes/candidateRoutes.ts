export const CANDIDATE_ROUTES = {
  base: "/app",
  cvs: "cvs",
  newOffer: "offers/new",
  credits: "credits",
  payPack: "credits/pay/:packId",
  payment: "credits/payments/:paymentId",
  profile: "profile",
} as const;

/** Liens absolus de l'espace candidat, pour `Link` et `navigate`. */
export const candidatePaths = {
  credits: `${CANDIDATE_ROUTES.base}/credits`,
  profile: `${CANDIDATE_ROUTES.base}/profile`,
  payPack: (packId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/pay/${encodeURIComponent(packId)}`,
  payment: (paymentId: string) =>
    `${CANDIDATE_ROUTES.base}/credits/payments/${encodeURIComponent(paymentId)}`,
} as const;
