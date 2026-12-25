import { AUTH_ROUTES } from "@/modules/auth/routes/authRoutes";

/** Un filleul, sans nom ni numéro (R7). */
export interface ReferredFriend {
  joinedAt: string;
  /** Date de sa première recharge ; `null` tant qu'il n'a pas rechargé. */
  rewardedAt: string | null;
  /** Crédits reçus par le parrain : 0 au-delà du plafond (R5), `null` avant la recharge. */
  earnedCredits: number | null;
}

/** UC-105 : le code du compte et ce qu'il a apporté. */
export interface Referral {
  /** `null` pendant les quelques secondes qui suivent l'inscription. */
  code: string | null;
  /** Crédits offerts à chacun après la première recharge du filleul (R3). */
  creditsEach: number;
  earnedCredits: number;
  referredCount: number;
  /** Les derniers filleuls, du plus récent au plus ancien. */
  referred: ReferredFriend[];
}

export type FriendState = "waiting" | "rewarded" | "capped";

export const friendStateOf = (friend: ReferredFriend): FriendState => {
  if (friend.rewardedAt === null) return "waiting";
  return (friend.earnedCredits ?? 0) > 0 ? "rewarded" : "capped";
};

/** Délai avant de relire un code qui n'est pas encore prêt. */
export const REFERRAL_CODE_POLL_MS = 3000;

export const referralPollingInterval = (
  referral: Referral | undefined,
): number => (referral?.code === null ? REFERRAL_CODE_POLL_MS : 0);

/**
 * R2 : le lien partagé ouvre l'écran de connexion, qui retient `?ref=`. La
 * racine redirigerait et perdrait le code.
 */
export const referralLink = (origin: string, code: string): string =>
  `${origin}${AUTH_ROUTES.base}?ref=${encodeURIComponent(code)}`;
