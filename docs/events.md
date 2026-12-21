# Événements

| Événement | `Type` (integration) | Domain / Integration | Émis par | Abonnés | Même transaction ? |
|---|---|---|---|---|---|
| `UserRegistered` (écrit, lots 3 et 5) | `identity.user_registered` | Integration (outbox) | `User.RegisterWithPhone` (UC-003), `User.RegisterWithGoogle` (UC-004). Contenu : `UserId`, `CountryCode`, `UiLanguage`, `SignUpMethod` (`phone`, `google`), `ReferralCode` facultatif, `OccurredAt` | aucun pour l'instant (plus tard : `Referral`) | non |
| `PhoneNumberVerified` (écrit, lot 3) | `identity.phone_number_verified` | Integration (outbox) | `User.RegisterWithPhone` (UC-003) et `User.AddVerifiedPhoneNumber` (UC-012, compte Google qui ajoute son numéro ; un rejeu n'annonce rien). Contenu : `UserId`, `PhoneNumberFingerprint` (HMAC-SHA256 du numéro, base64), `OccurredAt` | aucun pour l'instant (plus tard : `Billing`, 10 crédits offerts une fois par empreinte) | non |

Sans abonné, le relais d'outbox marque le message traité aussitôt. Aucun numéro ni e-mail dans un événement.

Aucun événement pour `RenewSession` (UC-005) ni `LogOut` (UC-006) : la révocation pour rejeu est journalisée (avertissement `SESSION_REVOKED`), pas publiée.
