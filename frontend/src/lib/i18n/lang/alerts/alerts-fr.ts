/** UC-103, UC-104 : alertes d'offres, rappels et notifications. */
export const alertsFrLang = {
  "crumb.alerts": "Mes alertes",
  "crumb.newAlert": "Nouvelle alerte",
  "crumb.editAlert": "Modifier l'alerte",

  "alerts.row.title": "Alertes et rappels",
  "alerts.row.hint": "Nouvelles offres et dates limites",
  "alerts.entry.title": "Recevoir des offres chaque jour",
  "alerts.entry.these": "Recevoir ces offres chaque jour",
  "alerts.entry.hint": "Gratuit",

  "alerts.create": "Créer une alerte",
  "alerts.created": "Les premières offres arrivent demain matin.",
  "alerts.empty":
    "Recevez chaque jour les nouvelles offres proches de votre CV. C'est gratuit.",
  "alerts.noCv":
    "Pour recevoir des offres proches de vous, il faut d'abord votre CV. Sa création est gratuite.",
  "alerts.wholeCountry": "Tout le pays",

  "alerts.deadlines.heading": "À envoyer bientôt",
  "alerts.deadlines.before": "Avant le {date}",

  "alerts.offers.heading": "Nouvelles offres",
  "alerts.offers.none":
    "Rien de nouveau pour l'instant. Les nouvelles offres arrivent le matin.",
  "alerts.offers.tailor": "Adapter mon CV",
  "alerts.levels.very_close": "Très proche de votre CV",
  "alerts.levels.close": "Proche de votre CV",

  "alerts.mine.heading": "Mes alertes",
  "alerts.mine.edit": "Modifier",
  "alerts.mine.stop": "Arrêter",
  "alerts.mine.full":
    "Vous avez {max} alertes, le maximum. Arrêtez-en une pour en créer une autre.",
  "alerts.stop.title": "Arrêter l'alerte « {job} » ?",
  "alerts.stop.body": "Les offres qu'elle a trouvées sont aussi effacées.",
  "alerts.stop.confirm": "Arrêter l'alerte",
  "alerts.stop.keep": "La garder",

  "alerts.notify.heading": "Être prévenu",
  "alerts.notify.hint":
    "Un message par jour au plus, sur ce téléphone, quand il y a du nouveau.",
  "alerts.notify.button": "Me prévenir",
  "alerts.notify.install":
    "Sur iPhone, ajoutez l'application à l'écran d'accueil (bouton Partager), puis ouvrez-la pour être prévenu.",
  "alerts.notify.denied":
    "Les notifications sont bloquées. Autorisez-les pour ce site dans les réglages du navigateur ou du téléphone.",
  "alerts.notify.failed":
    "Les notifications n'ont pas pu être activées. Fermez l'application, rouvrez-la, puis réessayez.",
  "alerts.notify.noEmail":
    "Ajoutez un e-mail et confirmez-le : nous vous écrirons quand il y a de nouvelles offres.",
  "alerts.notify.addEmail": "Ajouter un e-mail",
  "alerts.notify.reminders": "Me rappeler 2 jours avant une date limite",

  "alerts.form.contract": "Quel contrat ?",
  "alerts.form.level": "Quelles offres ?",
  "alerts.form.levels.close": "Proches et très proches",
  "alerts.form.levels.very_close": "Très proches seulement",
  "alerts.form.levelHint":
    "La proximité est comparée à votre CV. Avec « très proches », vous recevez moins d'offres.",
  "alerts.form.create": "Créer l'alerte, gratuit",
  "alerts.form.save": "Enregistrer",
  "alerts.form.back": "Voir mes alertes",

  "alerts.contracts.any": "Tous les contrats",
  "alerts.contracts.cdi": "CDI",
  "alerts.contracts.cdd": "CDD",
  "alerts.contracts.internship": "Stage",
  "alerts.contracts.freelance": "Freelance",
  "alerts.contracts.temporary": "Intérim",

  "alerts.errors.JOB_ALERT_LIMIT":
    "Vous avez déjà 3 alertes. Arrêtez-en une pour en créer une autre.",
  "alerts.errors.JOB_ALERT_INVALID":
    "Choisissez un contrat et une proximité de la liste, puis réessayez.",
  "alerts.errors.JOB_ALERT_NOT_FOUND":
    "Cette alerte ou cette offre n'existe plus.",
  "alerts.errors.GLOBAL_CV_NOT_FOUND":
    "Créez d'abord votre CV, puis votre alerte.",
  "alerts.errors.PUSH_SUBSCRIPTION_INVALID":
    "Ce navigateur ne peut pas recevoir de notifications. Essayez avec Chrome.",
  "alerts.errors.JOB_OFFER_DAILY_LIMIT":
    "Vous avez ajouté 20 offres aujourd'hui. Revenez demain pour en ouvrir d'autres.",
  "alerts.errors.TOO_MANY_REQUESTS":
    "Trop de demandes en peu de temps. Attendez un moment, puis réessayez.",
  "alerts.offers.free": "Jusqu'à {count} offres gratuites par jour.",
  "alerts.others.title":
    "{count, plural, one {autre offre vous attend} other {autres offres vous attendent}}",
  "alerts.others.help":
    "Elles correspondent au métier et au lieu de votre alerte. Nous les comparons à votre CV dès que vous les prenez.",
  "alerts.mine.waiting":
    "En attente : nous n'avons pas encore d'offres dans ce pays.",
} as const;
