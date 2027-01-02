export const authFrLang = {
  // Diapositives des fonctionnalités (E01)
  "auth.slide1.title": "Votre CV global, écrit une fois",
  "auth.slide1.body":
    "Répondez à des questions simples ou importez un ancien CV. Il sert de base à toutes vos candidatures.",
  "auth.slide2.title": "Un CV adapté à chaque offre",
  "auth.slide2.body":
    "Collez le lien, une capture ou le texte d'une offre : votre CV met en avant ce que le recruteur cherche.",
  "auth.slide3.title": "Payez à l'usage, en Mobile Money",
  "auth.slide3.body":
    "Pas d'abonnement. 5 crédits offerts dès que votre numéro est vérifié, puis rechargez par Mobile Money ou par carte.",
  "auth.carousel.label": "Ce que fait CV IA",
  "auth.carousel.goTo": "Afficher la diapositive {index}",
  "auth.carousel.previous": "Diapositive précédente",
  "auth.carousel.next": "Diapositive suivante",

  // Accueil et choix de la langue (E01)
  "auth.welcome.title": "Bienvenue sur CV IA",
  "auth.welcome.language": "Langue de l'application",
  "auth.welcome.start": "Commencer",
  "auth.welcome.skip": "Passer",
  "auth.welcome.next": "Suivant",
  "auth.welcome.gift": "5 crédits offerts dès que votre numéro est vérifié",

  // Étapes
  "auth.steps.label": "Étapes de connexion",
  "auth.steps.phone": "Votre numéro",
  "auth.steps.phoneHint": "Pour vous connecter ou créer votre compte",
  "auth.steps.code": "Le code reçu",
  "auth.steps.codeHint": "6 chiffres, sur votre téléphone",
  "auth.steps.space": "Votre espace",
  "auth.steps.spaceHint": "Créez votre CV et adaptez-le aux offres",
  "auth.steps.progress": "Étape {current} sur {total}",

  // Numéro (E02)
  "auth.phone.title": "Entrez votre numéro",
  "auth.phone.subtitle":
    "Nous vous envoyons un code pour vous connecter. Si vous n'avez pas encore de compte, il est créé.",
  "auth.phone.country": "Pays",
  "auth.phone.number": "Numéro de téléphone",
  "auth.phone.placeholder": "6 12 34 56 78",
  "auth.phone.channel": "Recevoir le code par",
  "auth.phone.channelSms": "SMS",
  "auth.phone.channelWhatsapp": "WhatsApp",
  "auth.phone.whatsappHint":
    "Le code arrive sur WhatsApp : ce numéro doit y être inscrit.",
  "auth.phone.submit": "Recevoir le code",
  "auth.phone.invalid":
    "Ce numéro ne correspond pas au format du pays choisi. Vérifiez le numéro ou le pays.",
  "auth.phone.or": "ou",
  "auth.phone.google": "Continuer avec Google",
  "auth.phone.consent":
    "En continuant, vous acceptez les conditions d'utilisation et la politique de confidentialité.",

  // Code OTP (E03)
  "auth.otp.title": "Entrez le code reçu",
  "auth.otp.subtitle": "Code à 6 chiffres envoyé par {channel} au {phone}.",
  "auth.otp.digit": "Chiffre {index} sur 6",
  "auth.otp.changeNumber": "Modifier le numéro",
  "auth.otp.resendIn": "Renvoyer le code dans {seconds} s",
  "auth.otp.resend": "Renvoyer le code",
  "auth.otp.submit": "Valider",
  "auth.otp.validity": "Le code est valable 5 minutes.",

  "auth.phone.consentLabel":
    "J'accepte les conditions d'utilisation et la politique de confidentialité.",
  "auth.phone.consentRequired":
    "Cochez la case pour accepter les conditions avant de continuer.",
  "auth.phone.referralToggle": "J'ai un code parrain",
  "auth.phone.referralLabel": "Code parrain (facultatif)",
  "auth.phone.referralInvalid":
    "Le code parrain contient seulement des lettres et des chiffres (32 au plus).",
  "auth.phone.sending": "Envoi du code…",
  "auth.phone.countriesError":
    "La liste des pays n'a pas pu être chargée. Vérifiez votre connexion, puis réessayez.",
  "auth.otp.verifying": "Vérification…",
  "auth.otp.resent": "Un nouveau code vient d'être envoyé.",

  // Refus de l'API (code métier), avec ce qu'il faut faire ensuite
  "auth.errors.COUNTRY_NOT_AVAILABLE":
    "CV IA n'est pas encore ouvert dans ce pays. Choisissez un autre pays.",
  "auth.errors.PHONE_NUMBER_INVALID":
    "Ce numéro ne correspond pas au format du pays choisi. Vérifiez le numéro ou le pays.",
  "auth.errors.OTP_CHANNEL_UNAVAILABLE":
    "Ce moyen d'envoi n'est plus disponible dans ce pays. Rechargez la page, puis réessayez.",
  "auth.errors.TERMS_NOT_ACCEPTED":
    "Les conditions ont changé. Cochez la case pour accepter la nouvelle version.",
  "auth.errors.OTP_RESEND_TOO_EARLY":
    "Un code vient d'être envoyé. Attendez {seconds} s avant d'en demander un autre.",
  "auth.wait":
    "{hours, plural, =0 {{minutes, plural, =0 {quelques minutes} other {# min}}} one {# heure} other {# heures}}",
  "auth.errors.OTP_TOO_MANY_REQUESTS":
    "Trop de codes demandés pour ce numéro. Réessayez dans {wait}.",
  "auth.errors.OTP_DAILY_BUDGET_REACHED":
    "Nous ne pouvons plus envoyer de code pour le moment. Réessayez dans {wait}, ou connectez-vous avec Google.",
  "auth.errors.PHONE_NUMBER_LOCKED":
    "Trop de codes faux. Ce numéro est bloqué pendant {wait}, puis vous pourrez demander un nouveau code.",
  "auth.errors.OTP_DELIVERY_FAILED":
    "Le code n'a pas pu être envoyé. Vérifiez que ce numéro est sur WhatsApp, puis réessayez dans un instant.",
  "auth.errors.OTP_SENDING_CLOSED":
    "Les codes par WhatsApp ne sont pas encore ouverts. Pour vous connecter, utilisez Google.",
  "auth.errors.OTP_INVALID":
    "{remaining, plural, one {Code incorrect. Il vous reste # essai.} other {Code incorrect. Il vous reste # essais.}}",
  "auth.errors.OTP_EXPIRED": "Ce code a expiré. Demandez un nouveau code.",
  "auth.errors.OTP_NO_LONGER_VALID":
    "Ce code n'est plus valable. Demandez un nouveau code.",
  "auth.errors.EMAIL_ALREADY_USED":
    "Un compte utilise déjà cet e-mail. Connectez-vous avec votre numéro de téléphone.",
  "auth.errors.GOOGLE_EMAIL_NOT_VERIFIED":
    "Votre adresse Google n'est pas vérifiée. Vérifiez-la chez Google ou connectez-vous avec votre numéro.",
  "auth.errors.GOOGLE_STATE_INVALID":
    "La connexion Google a été interrompue. Recommencez.",
  "auth.errors.GOOGLE_UNAVAILABLE":
    "Google ne répond pas pour le moment. Réessayez ou connectez-vous avec votre numéro.",
  "auth.errors.GOOGLE_CANCELLED":
    "Connexion Google annulée. Vous pouvez recommencer ou utiliser votre numéro.",
  "auth.errors.TOO_MANY_REQUESTS":
    "Trop de tentatives depuis ce réseau. Réessayez dans {wait}.",
  "auth.errors.SIGN_IN_CONFLICT":
    "Deux connexions sont arrivées en même temps. Recommencez.",
  "auth.errors.INVALID_REQUEST":
    "La connexion n'a pas pu démarrer. Rechargez la page, puis recommencez.",
  "auth.errors.EMAIL_INVALID":
    "Cette adresse e-mail n'est pas valide. Vérifiez-la.",
  "auth.errors.EMAIL_ALREADY_VERIFIED":
    "Votre compte a déjà un e-mail vérifié.",
  "auth.errors.EMAIL_TAKEN":
    "Cette adresse est déjà vérifiée sur un autre compte. Utilisez une autre adresse.",
  "auth.errors.EMAIL_LINK_INVALID":
    "Ce lien n'est plus valable. Demandez un nouveau lien depuis votre profil.",
  "auth.errors.EMAIL_LINK_EXPIRED":
    "Ce lien a expiré (24 heures). Demandez un nouveau lien depuis votre profil.",
  "auth.errors.EMAIL_DELIVERY_FAILED":
    "L'e-mail n'a pas pu partir. Réessayez dans quelques minutes.",
  "auth.errors.PHONE_NUMBER_ALREADY_SET":
    "Votre compte a déjà un numéro de téléphone.",
  "auth.errors.PHONE_NUMBER_TAKEN":
    "Ce numéro est déjà utilisé par un autre compte. Déconnectez-vous, puis connectez-vous avec ce numéro.",
  "auth.errors.ACCOUNT_DELETED":
    "Votre compte est supprimé. Toutes ses données seront effacées sous 30 jours.",
  "auth.errors.ACCOUNT_DELETION_PENDING":
    "Ce compte est en cours de suppression. Il ne peut plus être utilisé.",
  "auth.errors.SIGN_IN_REQUIRED":
    "Votre session a expiré. Connectez-vous, puis recommencez.",
  "auth.errors.DELETION_REQUIRES_GOOGLE":
    "Votre compte n'a pas de numéro. Confirmez la suppression avec Google.",
  "auth.errors.GOOGLE_ACCOUNT_MISMATCH":
    "Ce n'est pas le compte Google lié à votre compte. Recommencez avec le bon compte Google.",
  "auth.errors.GOOGLE_ALREADY_LINKED":
    "Un compte Google est déjà lié à votre compte.",
  "auth.errors.GOOGLE_ACCOUNT_TAKEN":
    "Ce compte Google est déjà lié à un autre compte. Choisissez un autre compte Google.",
  "auth.errors.COUNTRY_CHANGE_TOO_SOON":
    "Vous avez changé de pays il y a moins de 30 jours. Réessayez plus tard.",
  "auth.errors.PAYMENT_PENDING":
    "Un paiement attend encore la réponse de l'opérateur. Réessayez dans quelques minutes.",

  // Confirmation de l'e-mail par lien (UC-009)
  "auth.emailConfirm.checking": "Confirmation de votre e-mail…",
  "auth.emailConfirm.successTitle": "E-mail confirmé",
  "auth.emailConfirm.successBody":
    "Votre adresse est maintenant vérifiée sur votre compte.",
  "auth.emailConfirm.failedTitle": "E-mail non confirmé",
  "auth.emailConfirm.missingToken":
    "Ce lien est incomplet. Ouvrez de nouveau le lien reçu par e-mail.",
  "auth.emailConfirm.open": "Ouvrir CV IA",

  // Barre du haut
  "auth.back": "Retour",
} as const;
