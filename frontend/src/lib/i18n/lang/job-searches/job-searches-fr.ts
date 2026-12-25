/** UC-096 : trouver des offres. */
export const jobSearchesFrLang = {
  "crumb.findOffers": "Trouver des offres",

  "jobSearches.card.title": "Trouver des offres pour moi",
  "jobSearches.card.body":
    "Selon votre CV, pour {cost, plural, one {# crédit} other {# crédits}}",
  "jobSearches.newOffer.haveOne": "Vous avez déjà une offre",

  "jobSearches.recent.heading": "Vos recherches",
  "jobSearches.recent.title": "{job} à {town}",
  "jobSearches.recent.searching": "On cherche encore",
  "jobSearches.recent.ready":
    "{count, plural, one {# offre} other {# offres}}, {when}",
  "jobSearches.recent.none": "Aucune offre, crédits rendus",
  "jobSearches.recent.failed": "Recherche interrompue, crédits rendus",
  "jobSearches.recent.more":
    "Voir {count, plural, one {la # autre} other {les # autres}}",

  "jobSearches.form.with": "Chercher avec",
  "jobSearches.form.globalCv": "CV global",
  "jobSearches.form.tailoredCv": "CV adapté",
  "jobSearches.form.whichCv": "Quel CV adapté ?",
  "jobSearches.form.noTailoredCv":
    "Vous n'avez pas encore de CV adapté prêt. Cherchez avec votre CV global.",
  "jobSearches.form.job": "Quel métier ?",
  "jobSearches.form.otherJob": "Un autre métier ? Écrivez-le ici",
  "jobSearches.form.jobExample": "Par exemple : gestionnaire de stock",
  "jobSearches.form.where": "Où ?",
  "jobSearches.form.otherTown": "Une autre ville ? Écrivez-la ici",
  "jobSearches.form.townExample": "Par exemple : Bafoussam",
  "jobSearches.form.wholeCountry":
    "{code, select, CI {Toute la {country}} other {Tout le {country}}}",
  "jobSearches.form.privacy":
    "Le métier et la ville sont envoyés à un service de recherche externe, jamais votre nom ni votre CV.",
  "jobSearches.form.submit":
    "Chercher, {cost, plural, one {# crédit} other {# crédits}}",
  "jobSearches.form.refund": "Aucune offre trouvée : crédits rendus",
  "jobSearches.form.missing":
    "Il vous manque {count, plural, one {# crédit} other {# crédits}} pour chercher.",
  "jobSearches.form.noCv":
    "Pour chercher des offres proches de vous, il faut d'abord votre CV. Sa création est gratuite.",
  "jobSearches.form.createCv": "Créer mon CV",
  "jobSearches.form.closed":
    "La recherche d'offres n'est pas disponible pour le moment. Vous pouvez toujours ajouter une offre que vous avez.",
  "jobSearches.form.pasteOffer": "Ajouter une offre",

  "jobSearches.place.town": "à {town}",
  "jobSearches.place.country": "dans tout le pays",
  "jobSearches.searching.title": "On cherche des offres {ofJob} {place}",
  "jobSearches.searching.body":
    "Une minute au plus. Vous pouvez quitter cet écran, les offres vous attendront.",

  "jobSearches.results.title": "Offres trouvées",
  "jobSearches.results.summary":
    "{count, plural, one {offre} other {offres}} {ofJob} {place}",
  "jobSearches.results.reused":
    "Vous avez déjà fait cette recherche aujourd'hui, elle est gratuite.",
  "jobSearches.results.uncompared":
    "La comparaison avec votre CV n'a pas marché. Les offres sont rangées par date.",
  "jobSearches.results.more":
    "Voir {count, plural, one {l'autre offre} other {les # autres}}",
  "jobSearches.results.short": "Annonce très courte",
  "jobSearches.results.opened": "Déjà dans mes offres",
  "jobSearches.levels.very_close": "Très proches",
  "jobSearches.levels.close": "Proches",
  "jobSearches.levels.far": "Éloignées",
  "jobSearches.levels.unranked": "Par date",

  "jobSearches.shortOffer.title": "Cette annonce est très courte",
  "jobSearches.shortOffer.body":
    "Elle ne suffit pas pour bien adapter un CV. Ouvrez l'annonce, copiez son texte complet, puis collez-le.",
  "jobSearches.shortOffer.paste": "Coller le texte complet",
  "jobSearches.shortOffer.continue": "Continuer quand même",
  "jobSearches.seeAd": "Voir l'annonce",

  "jobSearches.none.title": "Aucune offre {ofJob} {place} en ce moment",
  "jobSearches.failed.title": "La recherche n'a pas abouti",
  "jobSearches.refunded":
    "{cost, plural, one {Votre # crédit est rendu.} other {Vos # crédits sont rendus.}}",
  "jobSearches.remaining": "Il vous en reste {balance}.",
  "jobSearches.relaunch":
    "{label}, {cost, plural, one {# crédit} other {# crédits}}",
  "jobSearches.changeJob": "Changer de métier",

  "jobSearches.errors.JOB_SEARCH_INVALID":
    "Écrivez un métier et une ville avec des mots simples, sans numéro ni adresse.",
  "jobSearches.errors.JOB_SEARCH_DAILY_LIMIT":
    "Vous avez fait 10 recherches aujourd'hui. Revenez demain.",
  "jobSearches.errors.JOB_SEARCH_UNAVAILABLE":
    "La recherche est indisponible pour le moment. Aucun crédit n'est pris. Réessayez plus tard.",
  "jobSearches.errors.JOB_SEARCH_NOT_FOUND":
    "Cette recherche n'est plus disponible. Refaites-la.",
  "jobSearches.errors.INSUFFICIENT_CREDITS":
    "Votre solde ne suffit pas. Rechargez vos crédits, puis réessayez.",
  "jobSearches.errors.GLOBAL_CV_NOT_FOUND":
    "Créez d'abord votre CV, puis cherchez des offres.",
  "jobSearches.errors.TAILORED_CV_NOT_FOUND":
    "Ce CV adapté n'existe plus. Choisissez-en un autre.",
  "jobSearches.errors.JOB_OFFER_DAILY_LIMIT":
    "Vous avez ajouté 20 offres aujourd'hui. Revenez demain pour en ouvrir d'autres.",
  "jobSearches.errors.TOO_MANY_REQUESTS":
    "Trop de demandes en peu de temps. Attendez un moment, puis réessayez.",
  "jobSearches.errors.JOB_SEARCH_MONTHLY_LIMIT":
    "Vous avez fait 30 recherches en 30 jours. Réessayez dans quelques jours, ou collez une offre trouvée ailleurs.",
  "jobSearches.errors.JOB_SEARCH_EMPTY_LIMIT":
    "Trois recherches sans résultat aujourd'hui. Essayez un autre métier ou une autre ville demain.",
  "jobSearches.reusedEmpty":
    "C'est la même recherche que tout à l'heure : aucun crédit n'a été pris cette fois.",
  "jobSearches.errors.AI_TOO_MANY_REJECTIONS":
    "Trop de demandes refusées aujourd'hui. Aucun crédit n'a été pris. Réessayez demain.",
} as const;
