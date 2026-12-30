import { ADDRESS_LIMITS } from "@/modules/public/portfolio-site/models/siteAddress";

export interface AddressCheck {
  address: string;
  isFree: boolean;
  suggestion: string;
}

export type AddressStatus =
  | { kind: "tooShort" }
  /** Celle que le compte a déjà. */
  | { kind: "current" }
  | { kind: "checking" }
  | { kind: "free" }
  /** Prise par un autre, ou réservée au service : dans ce cas, rien à proposer. */
  | { kind: "taken"; suggestion: string | null }
  /** La vérification n'a pas répondu : la mise en ligne tranchera. */
  | { kind: "unknown" };

export const addressStatus = ({
  address,
  savedAddress,
  check,
  isError,
}: {
  address: string;
  savedAddress: string | null;
  check: AddressCheck | undefined;
  isError: boolean;
}): AddressStatus => {
  if (address.length < ADDRESS_LIMITS.min) return { kind: "tooShort" };
  if (address === savedAddress) return { kind: "current" };
  // Une réponse sur une autre saisie ne dit rien de celle-ci.
  if (check?.address === address)
    return check.isFree
      ? { kind: "free" }
      : { kind: "taken", suggestion: check.suggestion || null };
  return { kind: isError ? "unknown" : "checking" };
};

/** La mise en ligne tranchera quand la vérification n'a pas répondu. */
export const canTakeAddress = ({ kind }: AddressStatus): boolean =>
  kind === "free" || kind === "current" || kind === "unknown";
