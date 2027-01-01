/** UC-096 : trouver des offres. */
export const jobSearchesFrLang = {
  "crumb.findOffers": "Trouver des offres",

  "jobSearches.card.title": "Trouver des offres pour moi",
  "jobSearches.card.body": "{count} offres pour {price}, d'après votre CV",
  "jobSearches.newOffer.haveOne": "Vous avez déjà une offre",

  "jobSearches.recent.heading": "Vos recherches",
  "jobSearches.recent.title": "{job} à {town}",
  "jobSearches.recent.searching": "On cherche encore",
  "jobSearches.recent.ready":
    "{count, plural, one {# offre} other {# offres}}, {when}",
  "jobSearches.recent.none": "Rien de nouveau, crédits rendus",
  "jobSearches.recent.failed": "Recherche interrompue, crédits rendus",
  "jobSearches.recent.more":
    "Voir {count, plural, one {la # autre} other {les # autres}}",

  "jobSearches.form.with": "Chercher avec",
  "jobSearches.form.globalCv": "CV global",
  "jobSearches.form.tailoredCv": "CV adapté",
  "jobSearches.form.whichCv": "Quel CV adapté ?",
  "jobSearches.form.noTailoredCv":
    "Vous n'avez pas encore de CV adapté prêt. Cherchez avec votre CV global.",
  "jobSearches.form.job": "Métier",
  "jobSearches.form.otherJob": "Un autre métier ? Écrivez-le ici",
  "jobSearches.form.jobExample": "Par exemple : gestionnaire de stock",
  "jobSearches.form.where": "Où ?",
  "jobSearches.form.otherTown": "Votre ville n'est pas là ? Écrivez-la ici",
  "jobSearches.form.townExample": "Par exemple : Bafoussam",
  "jobSearches.form.wholeCountry":
    "{code, select, CI {Toute la {country}} other {Tout le {country}}}",
  "jobSearches.form.privacy":
    "Seuls le métier, le lieu et vos critères sont envoyés à un service de recherche externe, jamais votre nom ni votre CV.",
  "jobSearches.form.submit": "Chercher",
  "jobSearches.form.missing":
    "Il vous manque {count, plural, one {# crédit} other {# crédits}} pour chercher.",
  "jobSearches.form.noCv":
    "Pour chercher des offres proches de vous, il faut d'abord votre CV. Sa création est gratuite.",
  "jobSearches.form.createCv": "Créer mon CV",
  "jobSearches.form.closed":
    "La recherche d'offres n'est pas disponible pour le moment. Vous pouvez toujours ajouter une offre que vous avez.",
  "jobSearches.form.closedUntil":
    "La recherche d'offres rouvre le {date}. Vous pouvez toujours ajouter une offre que vous avez.",
  "jobSearches.form.pasteOffer": "Ajouter une offre",

  "jobSearches.place.town": "à {town}",
  "jobSearches.place.country": "dans tout le pays ({country})",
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
  "jobSearches.levels.unranked": "Les plus récentes d'abord",

  "jobSearches.shortOffer.title": "Cette annonce est très courte",
  "jobSearches.shortOffer.body":
    "Elle ne suffit pas pour bien adapter un CV. Ouvrez l'annonce, copiez son texte complet, puis collez-le.",
  "jobSearches.shortOffer.paste": "Coller le texte complet",
  "jobSearches.shortOffer.continue": "Continuer quand même",
  "jobSearches.seeAd": "Voir l'annonce",

  "jobSearches.none.title": "Aucune nouvelle offre {ofJob} {place}",
  "jobSearches.failed.title": "La recherche n'a pas abouti",
  "jobSearches.refunded":
    "{cost, plural, one {Votre # crédit est rendu.} other {Vos # crédits sont rendus.}}",
  "jobSearches.remaining": "Il vous en reste {balance}.",
  "jobSearches.changeJob": "Changer de métier",

  "jobSearches.errors.JOB_SEARCH_INVALID":
    "Écrivez un métier et une ville avec des mots simples, sans numéro ni adresse. Les dates remontent à 2 mois au plus.",
  "jobSearches.errors.JOB_SEARCH_DAILY_LIMIT":
    "Vous avez fait 10 recherches aujourd'hui. Revenez demain.",
  "jobSearches.errors.JOB_SEARCH_ELSEWHERE_CLOSED":
    "La recherche d'offres est fermée pour le moment. Aucun crédit n'est pris. Vous pouvez ajouter une offre que vous avez.",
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
    "La limite est de 300 offres en 30 jours. Demandez-en moins, réessayez dans quelques jours, ou collez une offre trouvée ailleurs.",
  "jobSearches.errors.JOB_SEARCH_EMPTY_LIMIT":
    "Trop de recherches sans résultat, ou encore en cours. Réessayez plus tard, avec un métier plus courant ou dans tout le pays.",
  "jobSearches.reusedEmpty":
    "C'est la même recherche que tout à l'heure : aucun crédit n'a été pris cette fois.",
  "jobSearches.errors.AI_TOO_MANY_REJECTIONS":
    "Trop de demandes refusées aujourd'hui. Aucun crédit n'a été pris. Réessayez demain.",
  "jobSearches.recent.titleWide": "{job}, {place}",
  "jobSearches.recent.remote": "À distance, {detail}",
  "jobSearches.form.cvJobs": "Les métiers de votre CV",
  "jobSearches.form.country": "Pays",
  "jobSearches.form.searchCountry": "Chercher un pays",
  "jobSearches.form.noCountryFound": "Aucun pays de ce nom.",
  "jobSearches.form.town": "Ville",
  "jobSearches.form.allTowns": "Toutes les villes",
  "jobSearches.form.searchTown": "Chercher une ville",
  "jobSearches.form.noTownFound":
    "Aucune ville de ce nom. Écrivez-la ci-dessous.",
  "jobSearches.form.noCityList":
    "La liste des villes ne s'est pas chargée. Écrivez votre ville ci-dessous.",
  "jobSearches.form.citiesSource": "Villes : GeoNames",
  "jobSearches.form.useTown": "Choisir cette ville",
  "jobSearches.form.remote": "À distance",
  "jobSearches.form.remoteHint": "Seulement des offres en télétravail",
  "jobSearches.form.howMany": "Combien d'offres ?",
  "jobSearches.form.offers": "{count} offres",
  "jobSearches.form.payFound": "Vous ne payez que les offres trouvées.",
  "jobSearches.countries.mine": "Votre pays",
  "jobSearches.countries.centralAfrica": "Afrique centrale",
  "jobSearches.countries.westAfrica": "Afrique de l'Ouest",
  "jobSearches.countries.restOfAfrica": "Reste de l'Afrique",
  "jobSearches.countries.restOfWorld": "Reste du monde",
  "jobSearches.period.title": "Annonces publiées",
  "jobSearches.period.today": "Aujourd'hui",
  "jobSearches.period.week": "7 derniers jours",
  "jobSearches.period.month": "30 derniers jours",
  "jobSearches.period.custom": "Dates précises",
  "jobSearches.period.customHint": "Jour, période ou mois",
  "jobSearches.period.start": "Du",
  "jobSearches.period.end": "Au",
  "jobSearches.period.range": "{from} au {to}",
  "jobSearches.period.on": "Le {dates}",
  "jobSearches.period.from": "Du {dates}",
  "jobSearches.period.pickDay": "Choisissez un jour",
  "jobSearches.period.limit": "Les 2 derniers mois au plus.",
  "calendar.previous": "Mois précédent",
  "calendar.next": "Mois suivant",
  "calendar.wholeMonth": "Tout {month}",
  "jobSearches.place.worldwide": "Partout dans le monde",
  "jobSearches.place.worldwideIn": "partout dans le monde",
  "jobSearches.results.lastMonth": "des 30 derniers jours",
  "jobSearches.results.publishedOn": "publiées le {dates}",
  "jobSearches.results.publishedFrom": "publiées du {dates}",
  "jobSearches.results.remoteOnly": "à distance",
  "jobSearches.results.remote": "À distance",
  "jobSearches.results.undated": "Date non précisée",
  "jobSearches.results.partial":
    "{found, plural, one {# offre trouvée} other {# offres trouvées}} sur {requested} : {taken, plural, one {# crédit pris} other {# crédits pris}}, {refunded, plural, one {# rendu} other {# rendus}}.",
  "jobSearches.none.body":
    "Aucune annonce sur cette période, ou seulement des annonces que vous avez déjà.",
  "jobSearches.count.ready":
    "{count, plural, one {offre {ofJob} prête} other {offres {ofJob} prêtes}} {place}",
  "jobSearches.count.residents":
    "Dont {count, plural, one {# réservée} other {# réservées}} aux citoyens et résidents de ce pays.",
  "jobSearches.count.thenElsewhere":
    "Vous pourrez ensuite en chercher d'autres ailleurs.",
  "jobSearches.count.none": "offre {ofJob} {place}",
  "jobSearches.count.nothingToPay": "Vous n'avez rien à payer.",
  "jobSearches.count.known": "Vous avez déjà toutes ces offres",
  "jobSearches.count.knownBody":
    "Rien de nouveau pour cette recherche. Revoir vos offres est gratuit.",
  "jobSearches.count.widerTitle": "En cherchant plus large",
  "jobSearches.count.wider":
    "{place} : {count, plural, one {# offre} other {# offres}}",
  "jobSearches.count.twoMonths": "Depuis 2 mois",
  "jobSearches.count.unknown":
    "Ici, on ne connaît pas le nombre d'offres d'avance",
  "jobSearches.count.unknownBody": "La recherche peut prendre 2 minutes.",
  "jobSearches.count.closed":
    "{country} : la recherche est fermée pour le moment",
  "jobSearches.count.closedUntil": "{country} : la recherche rouvre le {date}",
  "jobSearches.count.closedBody":
    "Le nombre de recherches y est limité chaque mois. Aucun crédit n'est pris.",
  "jobSearches.count.openNow": "Ouverts maintenant",
  "jobSearches.form.allOffers":
    "{count, plural, one {L'offre} other {Les # offres}}",
  "jobSearches.form.see": "Voir les offres",
  "jobSearches.form.seeAll":
    "{count, plural, one {Voir l'offre} other {Voir les # offres}}",
  "jobSearches.form.seeSome": "Voir {count} offres",
  "jobSearches.form.elsewhere": "Chercher ailleurs",
  "jobSearches.form.reopen": "Revoir ces offres",
  "jobSearches.form.needsJob":
    "Écrivez un métier pour voir combien d'offres vous attendent.",
  "jobSearches.form.freeCount": "Compter les offres est gratuit.",
  "jobSearches.price.max": "{price} au plus",
  "jobSearches.ranking.running": "On compare avec votre CV",
  "jobSearches.ranking.runningHint":
    "Quelques secondes. Vous pouvez déjà lire les offres.",
  "jobSearches.ranking.failed": "Le tri selon votre CV n'a pas marché",
  "jobSearches.ranking.failedHint": "Vos offres sont là, rangées par date.",
  "jobSearches.ranking.retry": "Réessayer, gratuit",
  "jobSearches.elsewhere.title": "Il en manque pour arriver à {total}",
  "jobSearches.elsewhere.body":
    "On peut en chercher {count, plural, one {# autre} other {# autres}} sur d'autres sites. Ce qui n'est pas trouvé est rendu.",
  "jobSearches.elsewhere.running": "On cherche d'autres offres ailleurs",
  "jobSearches.elsewhere.runningHint":
    "Deux minutes au plus. Vous pouvez quitter cet écran.",
  "jobSearches.elsewhere.found":
    "{found, plural, one {# offre} other {# offres}} de plus. En tout, {total} offres pour {price, plural, one {# crédit} other {# crédits}}.{refunded, plural, =0 {} one { # crédit vous est rendu.} other { # crédits vous sont rendus.}}",
  "jobSearches.elsewhere.nothing":
    "Rien de plus ailleurs.{refunded, plural, =0 {} one { Votre # crédit est rendu.} other { Vos # crédits sont rendus.}}",
  "jobSearches.elsewhere.failed":
    "La recherche ailleurs n'a pas abouti.{refunded, plural, =0 {} one { Votre # crédit est rendu.} other { Vos # crédits sont rendus.}}",
  "jobSearches.results.residents": "Réservée aux citoyens et résidents",
  "jobSearches.errors.JOB_SEARCH_NOTHING_NEW":
    "Il n'y a plus de nouvelle offre pour cette recherche. Aucun crédit n'est pris. Changez de ville ou de période.",
  "jobSearches.errors.JOB_SEARCH_ELSEWHERE_DONE":
    "Cette recherche a déjà été complétée ailleurs. Aucun crédit n'est pris.",
  "jobSearches.errors.JOB_SEARCH_RANKING_DONE":
    "Vos offres sont déjà triées. Rouvrez cette recherche.",
  "jobSearches.errors.JOB_SEARCH_RANKING_LIMIT":
    "Le tri n'a pas marché cette fois non plus. Vos offres restent là, rangées de la plus récente à la plus ancienne.",
  "jobSearches.errors.JOB_SEARCH_BUSY":
    "Beaucoup de monde cherche en ce moment. Aucun crédit n'est pris. Réessayez dans un instant.",
} as const;
