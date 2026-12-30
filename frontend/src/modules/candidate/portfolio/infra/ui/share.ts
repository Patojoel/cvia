import { whatsappHref } from "@/modules/candidate/sharing/models/PublicLink";
import { announceSuccess } from "@/app/store/toast-announce";
import { toast } from "@/components/ui/toast";

/** La feuille de partage du téléphone ; sans elle, WhatsApp. */
export async function shareAddress(
  message: string,
  url: string,
): Promise<void> {
  if (!navigator.share) {
    window.open(whatsappHref(message, url), "_blank", "noopener,noreferrer");
    return;
  }
  try {
    await navigator.share({ text: message, url });
  } catch {
    // Le partage abandonné par la personne n'est pas une erreur.
  }
}

export async function copyAddress(url: string): Promise<void> {
  try {
    await navigator.clipboard.writeText(url);
    announceSuccess({ id: "success.addressCopied" });
  } catch {
    toast.add({
      type: "error",
      data: { id: "portfolio.address.copyFailed" },
    });
  }
}
