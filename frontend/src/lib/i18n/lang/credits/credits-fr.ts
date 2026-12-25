/** Refus du module Crédits : pourquoi, et quoi faire ensuite (`credits.errors.<CODE>`). */
export const creditsFrLang = {
  "credits.errors.PHONE_NUMBER_REQUIRED":
    "Ajoutez et vérifiez votre numéro de téléphone avant de recharger.",
  "credits.errors.CREDIT_PACK_NOT_FOUND":
    "Ce pack n'est plus proposé dans votre pays. Choisissez-en un autre.",
  "credits.errors.CREDIT_PACK_UNAVAILABLE":
    "Ce pack vient d'être retiré de la vente. Choisissez-en un autre.",
  "credits.errors.CREDIT_PACK_CHANGED":
    "Ce pack vient de changer. Vérifiez ses crédits et son prix, puis payez.",
  "credits.errors.PAYMENT_METHOD_UNAVAILABLE":
    "Cet opérateur n'est pas disponible dans votre pays. Choisissez-en un autre.",
  "credits.errors.PAYER_NUMBER_INVALID":
    "Ce numéro n'a pas le bon format. Vérifiez-le, sans l'indicatif.",
  "credits.errors.PAYMENT_ALREADY_PENDING":
    "Un paiement attend déjà votre validation. Validez-le sur votre téléphone, ou attendez 10 minutes.",
  "credits.errors.IDEMPOTENCY_KEY_REUSED":
    "Cette demande a déjà servi. Revenez aux packs et recommencez.",
  "credits.errors.PAYMENT_UNAVAILABLE":
    "Le paiement est momentanément indisponible. Réessayez dans un instant.",
  "credits.errors.PAYMENT_NOT_FOUND":
    "Ce paiement est introuvable. Vérifiez votre solde dans l'onglet Crédits.",
  "credits.errors.TOO_MANY_REQUESTS":
    "Trop de paiements demandés. Réessayez dans une heure.",
} as const;
