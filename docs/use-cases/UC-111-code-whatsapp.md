# UC-111 : envoyer les codes par l'API WhatsApp officielle

Décisions du user (2026-12-26) : API officielle de WhatsApp (Meta Cloud API) ; connexion par WhatsApp et Google seulement, sans SMS. Complète UC-002, UC-010 et UC-012. Mode light ; `backend-security` obligatoire.

| # | Règle |
|---|---|
| R1 | Un code part par WhatsApp, avec un modèle de message « authentification » approuvé par Meta, dans la langue de l'interface (fr ou en). |
| R2 | Le Cameroun n'a plus que le canal WhatsApp. L'écran ne propose plus de choix et dit que le numéro doit être sur WhatsApp ; Google reste l'autre moyen. |
| R3 | Envoi **certainement** raté (erreur de Meta, redirection, refus 4xx, connexion jamais établie) : `OTP_DELIVERY_FAILED`, rien n'est gardé ni compté (UC-002 R11), **sauf si quelqu'un a déjà essayé un code pendant l'envoi** : le code, ses essais et le blocage restent. Envoi **incertain** (pas de réponse en 5 secondes, coupure, toute réponse 5xx, succès sans identifiant de message) : le code est gardé et compté, la demande aboutit, car le message peut arriver. Jamais de second envoi automatique. |
| R4 | Budget d'envoi par pays sur 24 heures glissantes, réglable et obligatoire avec WhatsApp. Les demandes ordinaires s'arrêtent à **70 %** ; le reste va aux téléphones qui ont déjà confirmé leur numéro et au code de suppression d'un compte connecté. La priorité vaut pour les **5 premiers codes** d'un numéro sur 24 heures, suppression de compte comprise ; ensuite la demande redevient ordinaire. Elle ne dépend jamais de l'existence d'un compte. Atteint : refus « réessayez plus tard ». Alerte à 50 %, dès qu'une demande ordinaire est refusée, et à 100 %. |
| R7 | Un numéro reçoit au plus **20 codes sur 24 heures**. Un téléphone qui l'a confirmé depuis moins de **90 jours** n'y est ni soumis ni compté ; il a son propre plafond, **10 codes sur 24 heures**. Seuls les **3 derniers téléphones** à avoir confirmé un numéro sont connus : une nouvelle confirmation chasse la plus ancienne. |
| R8 | Une adresse IP fait au plus 300 demandes de code sur 24 heures, en plus de la limite par heure. Une demande refusée par la limite de l'heure ne compte pas dans celle du jour : beaucoup d'abonnés partagent une adresse. |
| R5 | Le code, le numéro et le jeton n'apparaissent dans aucun journal. |
| R6 | En Development et Test, l'envoi simulé par e-mail (Mailpit) reste possible. Ailleurs, l'API ne démarre qu'avec WhatsApp réglé. |
| R9 | Tant que Meta bloque (2027-01-02), l'envoi peut être **fermé exprès** (`Identity:Otp:Sender = Closed`), dans tous les environnements : l'API démarre sans WhatsApp, une demande de code répond 503 `OTP_SENDING_CLOSED`, rien n'est gardé ni compté, et seul Google connecte. Sans numéro vérifié, pas de crédits offerts (UC-021) ni de paiement (UC-023 R1). Ne pas revenir de `WhatsApp` à `Closed` une fois ouvert : un compte qui n'a qu'un numéro ne pourrait plus ni se connecter ni se supprimer. |

## Technique

- **En étapes** (`ICommandInSteps`, comme `StartPayment`) : `Request…Code` passe par `OtpCodeDelivery`, qui envoie une commande `Issue…Code` (transaction courte : verrou du numéro, limites, budget, écriture du code), puis appelle `IOtpSender` **hors transaction** et sans le jeton de l'appelant, puis `WithdrawOtpCode` si l'envoi a certainement échoué. Aucune connexion ni verrou tenus pendant l'appel à Meta ; un nouvel essai de la base ne renvoie pas de message.
- `IOtpSender` lève `OtpDeliveryFailed` seulement quand le message n'est certainement pas parti.
- `WhatsAppOtpSender : IOtpSender`, choisi par `Identity:Otp:Sender = WhatsApp`. Options `Identity:Otp:WhatsApp` : `PhoneNumberId`, `AccessToken` (secret), `ApiVersion`, `TemplateName`, `LanguageFr` (`fr`), `LanguageEn` (`en_US`).
- `POST https://graph.facebook.com/{version}/{PhoneNumberId}/messages`, `Authorization: Bearer`, corps `template` : le code dans le corps et dans le bouton « copier le code ». Journal `Error` pour ce qui demande un humain (190, 368, 80007, 130429, 131031, 131042, 131045, 131048, 133010, 132xxx, HTTP 401 et 403).
- Budget : `OtpSendBudget` (domaine). « Confirmé » se lit dans les vérifications déjà gardées (`one_time_code_completed_steps`, jamais purgées) : aucune table ajoutée. Refus : 429 `OTP_DAILY_BUDGET_REACHED`, `Retry-After`.
- R7 : `OneTimeCodeIssuance`, refus 422 `OTP_TOO_MANY_REQUESTS`. Réglage `Identity:Otp:MaxCodesPerNumberPerDay`.
- R8 : limiteur global, limites de l'heure et du jour chaînées (`CreateChained`, l'heure d'abord), `RateLimiting:OtpRequestsPerIpPerDay`. Tout 429 du limiteur porte `retryAfterSeconds` ; journée épuisée : 86 400.
- Retrait d'un code : sous le verrou du numéro, seulement s'il n'a aucune vérification.
- Alertes `Error` : budget plein, et demande ordinaire refusée avant le plein (une par heure et par pays). Refus d'un e-mail par le serveur SMTP : une ligne `Error` avec les codes seuls.
- Cookie `cvia_device` : chemin `/api/v1`, car les codes se demandent sous `/auth` et sous `/me`.
- Migrations : `countries.otp_channels` du Cameroun passe à `whatsapp` ; index `one_time_codes (sent_at)`.
- Limite connue : le texte d'un modèle « authentification » est imposé par Meta. Le code de suppression de compte n'y dit donc pas « SUPPRIMER » ; l'écran le dit.
- Limite acceptée jusqu'à l'ouverture au public : l'attaquant peut créer lui-même la condition des 70 %. Avec un budget de 250, 175 codes répartis sur 35 numéros (5 chacun) les privent de priorité, suppression de compte comprise, pendant 24 heures au plus ; une seule adresse IP suffit, en 6 heures environ. Google reste possible pour les comptes liés. La vraie parade est le contrôle anti-robot.
- Reporté : webhook d'état de Meta (savoir qu'un numéro n'est pas sur WhatsApp), contrôle anti-robot, alerte sur la part de codes confirmés.
