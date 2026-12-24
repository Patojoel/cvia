# Événements

| Événement | `Type` (integration) | Domain / Integration | Émis par | Abonnés | Même transaction ? |
|---|---|---|---|---|---|
| `UserRegistered` (écrit, lots 3 et 5) | `identity.user_registered` | Integration (outbox) | `User.RegisterWithPhone` (UC-003), `User.RegisterWithGoogle` (UC-004). Contenu : `UserId`, `CountryCode`, `UiLanguage`, `SignUpMethod` (`phone`, `google`), `ReferralCode` facultatif, `OccurredAt` | aucun pour l'instant (plus tard : `Referral`) | non |
| `PhoneNumberVerified` (écrit, lot 3) | `identity.phone_number_verified` | Integration (outbox) | `User.RegisterWithPhone` (UC-003) et `User.AddVerifiedPhoneNumber` (UC-012, compte Google qui ajoute son numéro ; un rejeu n'annonce rien). Contenu : `UserId`, `PhoneNumberFingerprint` (HMAC-SHA256 du numéro, base64), `CountryCode` (pays du compte, ajouté par UC-020 ; absent des messages plus anciens : aucun crédit), `OccurredAt` | `Billing` : `WhenPhoneNumberVerified` (consommateur `billing.grant_welcome_bonus`) → `GrantWelcomeBonus`, crédits de bienvenue une fois par empreinte (UC-020) | non |
| `PaymentConfirmed` (écrit, UC-023) | `billing.payment_confirmed` | Integration (outbox) | `Payment.Settle` quand le fournisseur confirme le montant et la devise figés (webhook signé ou état redemandé). Contenu : `PaymentId`, `UserId`, `Credits`, `OccurredAt` | `Billing` : `WhenPaymentConfirmed` (consommateur `billing.credit_purchase`) → `PurchaseCredits`, crédits sans échéance, une fois par paiement ; plus tard `Referral` (première recharge) | non |
| `GlobalCvDeleted` (écrit, UC-037) | `cv.global_cv_deleted` | Integration (outbox) | `GlobalCv.Delete`. Contenu : `GlobalCvId`, `UserId`, `OccurredAt` | `Documents` : `WhenGlobalCvDeleted` (consommateur `documents.forget_layout`) → `ForgetCvLayout`, la mise en page est oubliée | non |

| `AdminRoleGranted` (écrit, UC-070) | aucun (`IAdministrativeAction`, action `admin_role.granted`) | Domain | `User.GrantAdminRole`. Contenu : `UserId`, `ActorId` (vide : l'exploitant), `OccurredAt` | `Admin` : `WhenAdministrativeActionTaken` → `RecordAdminAction` | oui (RC3) |
| `AdminRoleRevoked` (écrit, UC-071) | aucun (`IAdministrativeAction`, action `admin_role.revoked`) | Domain | `User.RevokeAdminRole`. Même contenu | `Admin` : `WhenAdministrativeActionTaken` → `RecordAdminAction` | oui (RC3) |

Événements synchrones : le repository les confie à `DomainEventBuffer` ; la commande la plus externe du dispatcher les distribue aux `IDomainEventSubscriber<T>` (interface comprise) avant son unique `SaveChanges`. Un événement synchrone sans abonné fait échouer la commande. Une action d'administration (`IAdministrativeAction`) est distribuée ici même si elle est aussi un événement d'intégration (elle part alors aux deux). Un événement resté en attente là où personne ne le distribue (commande en étapes, consommateur d'outbox hors du dispatcher) lève une `InvalidOperationException` et rien de ce consommateur n'est écrit.

Sans abonné, le relais d'outbox marque le message traité aussitôt. Aucun numéro ni e-mail dans un événement.

Aucun événement pour `RenewSession` (UC-005) ni `LogOut` (UC-006) : la révocation pour rejeu est journalisée (avertissement `SESSION_REVOKED`), pas publiée.

UC-024, UC-025, UC-010, UC-011, UC-013 et UC-007b (2026-12-21) n'émettent aucun événement. Un message encore en attente pour un compte effacé (UC-011) trouve un compte absent : voir m5 de `docs/use-cases/UC-010-011-013-007b-cycle-du-compte.md`.
