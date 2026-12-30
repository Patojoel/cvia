/** Module Crédits : prix, crédits offerts, puis les refus : pourquoi, et quoi faire ensuite (`credits.errors.<CODE>`). */
export const creditsFrLang = {
  "credits.topUp": "Recharger mes crédits",
  "credits.topUpShort": "Recharger",
  "credits.topUpHint": "Par Mobile Money",
  "credits.payWith": "Vous payez avec",
  "credits.price.offered":
    "{count, plural, one {# crédit offert} other {# crédits offerts}}",
  "credits.price.mixed":
    "{count, plural, one {# crédit} other {# crédits}} dont {offered, plural, one {# offert} other {# offerts}}",
  "credits.price.bought": "{count, plural, one {# crédit} other {# crédits}}",
  "credits.waiting.title":
    "{count, plural, one {# crédit offert vous attend} other {# crédits offerts vous attendent}}",
  "credits.waiting.body":
    "Vérifiez votre numéro pour {count, plural, one {le} other {les}} recevoir. Offre valable une seule fois par numéro.",
  "credits.waiting.once": "Offre valable une seule fois par numéro.",
  "credits.waiting.missing":
    "Aucun crédit ajouté : ce numéro a sans doute déjà reçu ses crédits offerts. Créer votre CV reste gratuit.",
  "credits.waiting.action": "Vérifier mon numéro",
  "credits.waiting.receive":
    "{count, plural, one {Recevoir mon crédit offert} other {Recevoir mes # crédits offerts}}",
  "credits.offered.title":
    "{count, plural, one {# crédit offert} other {# crédits offerts}} pour commencer",
  "credits.offered.body":
    "{count, plural, one {Il paie} other {Ils paient}} vos premières actions avec l'IA, jusqu'au {date}.",
  "credits.offered.left":
    "{count, plural, one {Il vous reste # crédit offert.} other {Il vous reste # crédits offerts.}}",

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
  "credits.errors.PAYER_NUMBER_LIMIT_REACHED":
    "Ce numéro a déjà reçu 5 demandes de paiement en une heure. Attendez un peu, ou payez avec un autre numéro.",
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
