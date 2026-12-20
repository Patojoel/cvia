---
name: security
description: "Invariants de sécurité du backend .NET CV IA : propriété des données par UserId (IDOR), OTP par SMS/WhatsApp, JWT et refresh token, Google OAuth, autorisation par défaut, crédits et paiements Mobile Money, webhooks signés, SSRF sur la lecture des liens d'offres, uploads, injection de prompt et sorties IA, données personnelles, secrets, SignalR. À charger avant d'écrire ou relire du code qui touche l'un de ces sujets, une route AllowAnonymous ou du SQL."
---

# Sécurité : invariants du backend

> Règle d'or : **ne jamais faire confiance à une entrée client**, ni à un texte d'offre, ni à une sortie d'IA. Une donnée n'est renvoyée que si elle appartient à l'utilisateur connecté, ou si c'est une donnée de référence publique.

## Propriété des données (risque n°1)

- Chaque CV, offre soumise, lettre, version, fichier, paiement, tâche IA et mouvement de crédits appartient à **un `UserId`**.
- **IDOR** : un id reçu dans l'URL ou le corps ne prouve rien. Charge **toujours filtré** (`GetOfOwner(userId, id)`, SQL `WHERE user_id = {userId}`). Si la ressource est absente ou à un autre, réponds **404**, identique, sans révéler son existence.
- Toute route qui prend un id le vérifie, y compris `duplicate`, `pdf`, `versions/{versionId}/restore`, `cover-letter` et `ai-jobs/{id}`. Pour une version, vérifie qu'elle appartient au CV, et que le CV appartient à l'utilisateur.
- Les ids sont des **UUID v7**, jamais un entier séquentiel exposé. Un UUID v7 n'est pas un secret.
- Un **id reçu du front** est validé puis inséré par `Add` strict. Jamais `Update` ni `Attach` sur la requête. Compte, OTP, jeton, paiement, mouvement de crédits et tâche IA ont un id généré par le **backend**.
- Le **cache d'offres** (R12) est partagé par URL : seule la partie publique de l'offre est partagée, jamais le score ni le CV d'un utilisateur.
- Les **fichiers** sont servis par une URL signée de courte durée, générée après vérification du propriétaire.

## Authentification

- **OTP** (AUTH-01) : 6 chiffres tirés par `RandomNumberGenerator.GetInt32(0, 1_000_000)`, **stocké haché** (HMAC-SHA256 avec un secret serveur), valable 5 min, 3 tentatives puis 15 min d'attente, à usage unique, invalidé par un nouveau code. Comparaison en temps constant (`CryptographicOperations.FixedTimeEquals`).
- **Anti-abus** : renvoi après 60 s ; limite de débit par numéro **et** par IP sur `/auth/otp/request`, car chaque SMS coûte de l'argent (SMS pumping) ; pays du numéro dans la liste des pays actifs. La réponse est **identique** que le numéro existe ou non.
- **JWT** : accès de courte durée (≈ 15 min), signature, émetteur, audience et durée de vie vérifiés, `ClockSkew` faible. Les claims sont minimaux (`sub`, rôle) : pas de téléphone ni d'e-mail.
- **Refresh token** : aléatoire (`RandomNumberGenerator`, 256 bits), **stocké haché**, à usage unique et rotatif. La réutilisation d'un jeton déjà utilisé révoque toute la famille. Il est révoqué à la déconnexion et à la suppression du compte. Côté web PWA, la recommandation est un cookie `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`, avec le jeton d'accès en mémoire, jamais dans `localStorage`. La décision se prend au cas d'usage Identity.
- **Google** : jeton d'identité validé (signature, `aud` = notre client, `iss`, expiration, `email_verified`).
- **E-mail** (AUTH-02) : vérifié par un lien à jeton aléatoire haché, expirable et à usage unique.
- **Bonus d'inscription** (AUTH-03) : une seule fois par numéro, garanti par une contrainte `UNIQUE`, même après suppression puis réinscription.

## Autorisation

- **Fermé par défaut** : la politique de repli exige un utilisateur authentifié, et une route ouverte porte `AllowAnonymous()` explicitement, avec une raison (OTP, webhook, packs publics, santé).
- L'**identité** vient des claims du JWT (`ICurrentUser`), jamais d'un `userId` dans le corps, la query ou un en-tête.
- L'**admin** passe par la politique `Admin`, vérifiée côté serveur. Les remboursements manuels et la modification des prix sont journalisés.
- Codes : **401** quand le jeton est absent ou expiré (le front rafraîchit), **403** quand le rôle est insuffisant.

## Crédits et paiements

- **Le prix est relu en base** (`credit_packs` du pays). Un montant, une devise ou un nombre de crédits envoyé par le client n'est jamais cru.
- **Seul un webhook signé crédite** le compte, jamais la page de retour ni un appel du front. Le statut peut aussi être confirmé par un appel serveur à l'API du fournisseur.
- **Webhook** (`/webhooks/payments/{provider}`) : signature HMAC vérifiée sur le **corps brut** en temps constant, horodatage borné (anti-rejeu), `provider_ref` unique ; réponse 200 rapide, puis traitement idempotent. Le fournisseur se choisit dans la route, sur une liste blanche.
- **Idempotence** : `Idempotency-Key` unique par utilisateur sur toute route qui débite ou crée un paiement. Un rejeu renvoie la même réponse, sans double débit.
- **Réservation** (R8) : réserver, puis débiter en cas de succès ou rembourser en cas d'échec. Deux réservations simultanées ne peuvent pas dépasser le solde (verrou optimiste + `CHECK (available >= 0)`).
- **Parrainage** (PAY-04) : on ne peut pas se parrainer soi-même (même numéro, même appareil si mesurable). Le bonus est versé une fois, après la **première recharge confirmée** du filleul.
- **Réconciliation quotidienne** avec le fournisseur, et un paiement « en attente » est visible par l'utilisateur.

## Lecture des liens d'offres (SSRF, OFF-01)

Une URL fournie par l'utilisateur est **la porte d'entrée la plus dangereuse** du projet.

- Seuls `http` et `https` sont acceptés, sur les ports 80 et 443. Aucun identifiant dans l'URL (`user:pass@`).
- Le DNS est résolu **avant** la connexion, et toute IP privée, de loopback, link-local, multicast, CGNAT ou de **métadonnées cloud** (`169.254.169.254`, `fd00:ec2::254`) est bloquée, en IPv4 et en IPv6. La connexion se fait à l'IP vérifiée (`SocketsHttpHandler.ConnectCallback`), contre le DNS rebinding.
- Les redirections sont suivies **à la main**, 3 au plus, avec une nouvelle vérification à chaque saut.
- La durée est bornée à 15 s et la taille de la réponse plafonnée. Les types de contenu sont en liste blanche (`text/html`, `application/pdf`).
- Le navigateur sans tête de secours tourne isolé (conteneur sans accès au réseau interne), avec les mêmes règles.
- On ne contourne **pas** les protections d'un site (connexion, CAPTCHA, robots) : on propose la capture ou le texte à la place (PRD §14).

## Uploads (CVG-03, OFF-02)

- 10 Mo au plus, limité **par le serveur** (Kestrel et l'endpoint).
- Le type est vérifié par **signature** (magic bytes) côté serveur : PDF, DOCX (ZIP + structure OOXML), JPG, PNG ou WEBP. Le type annoncé par le client ne compte pas.
- Le nom est régénéré, le stockage se fait hors webroot et chiffré au repos, avec une expiration (offres à 90 jours).
- Un DOCX s'ouvre avec Open XML SDK sans macro ni lien externe, avec une protection contre les bombes ZIP (taille décompressée bornée). Un PDF se lit avec PdfPig sans exécuter de JavaScript. Les images sont ré-encodées et leurs métadonnées EXIF retirées (photo de CV).

## IA : injection de prompt et sorties

- Le **texte d'une offre, d'un CV importé ou d'une instruction utilisateur est une donnée, pas une instruction** : il est délimité dans le prompt, et le prompt système rappelle R5.
- La sortie est **validée par schéma** (R7), puis passe le contrôle **anti-invention en code** (R5) : tout employeur, diplôme, date ou compétence doit exister dans le CV global ou dans les réponses de l'utilisateur. La sortie n'est jamais exécutée, jamais utilisée pour choisir une action, et toujours échappée à l'affichage (PDF ou HTML).
- Le prompt ne contient que les données de **l'utilisateur concerné**, et aucun secret. Les clés du fournisseur restent côté backend, car le client n'appelle jamais l'IA.
- Des limites de débit et des plafonds de tokens s'appliquent par utilisateur. Le coût est enregistré par action.

## Données personnelles (PRD §7)

- Les réponses sont des projections minimales, sans hash, jeton, champ interne ni donnée d'un autre utilisateur.
- Les erreurs passent par ProblemDetails avec un `code` et un message métier. Le détail technique reste dans les logs, sans stack trace pour le client.
- Les **logs** (Serilog) masquent `authorization`, `cookie`, `phone`, `email`, `otp`, `token`, `refresh_token` et le contenu des CV. Aucune donnée personnelle dans une URL.
- La **suppression du compte** (AUTH-05) se confirme par OTP, révoque les jetons, est logique tout de suite et définitive sous 30 jours, fichiers compris. Un **export** des données est possible, avec un consentement explicite.
- La conformité est vérifiée pays par pays avant chaque lancement (NDPA au Nigeria, DPA au Kenya…).

## Secrets et configuration

- Aucun secret dans le dépôt : `dotnet user-secrets` en local, variables d'environnement ou coffre ailleurs. Les options sont validées au démarrage.
- HTTPS partout, HSTS, CORS en **liste blanche** d'origines, en-têtes de sécurité.
- Les dépendances se contrôlent avec `dotnet list package --vulnerable --include-transitive` ; les versions sont centralisées.

## Injection et entrées

- Le SQL est toujours paramétré (skill `ef-query`) : aucun `*Raw` avec une valeur venue de l'extérieur.
- La validation intégrée s'applique sur chaque `Request`, les membres inconnus sont refusés, et les longueurs sont bornées (offre jusqu'à 15 000 caractères, OFF-03).
- Pas d'assignation en masse : la `Command` liste ses champs.

## Temps réel (SignalR)

La connexion est authentifiée par JWT (jeton en query string uniquement pour le hub, et absent des logs). Le groupe `user:<id>` est rejoint côté serveur. Aucune méthode du hub n'accepte un id d'utilisateur, et un message ne révèle rien que le destinataire ne peut pas lire.

## Checklist

- [ ] Ressource chargée filtrée par `UserId`, avec un 404 identique hors propriété ?
- [ ] Route fermée par défaut, `AllowAnonymous` justifié et limité en débit ?
- [ ] OTP et jetons aléatoires, hachés, expirables, à usage unique, avec une réponse anti-énumération ?
- [ ] Prix relu en base ; crédit par webhook signé seulement ; idempotence ; solde jamais négatif ?
- [ ] URL d'offre protégée contre le SSRF ; upload vérifié par signature et borné ?
- [ ] Sortie IA validée et contrôlée par R5 ; texte d'offre traité comme une donnée ?
- [ ] Aucune donnée sensible dans une réponse, une erreur, une URL ou un log ?
