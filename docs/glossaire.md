# Glossaire : métier → code

Un terme = un mot. Tout nouveau terme entre ici **avant** d'être codé. Le code est en anglais.

| Métier (FR) | Code | Remarque |
|---|---|---|
| CV global | `MasterCv` | exactement un par compte (R1) |
| CV adapté | `TailoredCv` | copie indépendante liée à une offre et à une version du CV global (R2) |
| Version d'un CV | `CvVersion` | historique, 20 dernières conservées (EDIT-03). Faux ami : la `Version` de concurrence |
| Offre d'emploi | `JobOffer` | source : lien, image ou texte |
| Fiche de l'offre | `JobOfferDetails` | données extraites (OFF-04) |
| Score de correspondance | `MatchScore` | 0 à 100, offre ↔ CV |
| Score de qualité | `QualityScore` | 0 à 100, CV global seul. Faux ami avec le précédent |
| Lettre de motivation | `CoverLetter` | ton : formel, administratif, moderne |
| Modèle de mise en page | `Template` | faux ami : le modèle d'IA (`AiModel`) |
| Crédit | `Credit` | unité de paiement à l'usage |
| Pack de crédits | `CreditPack` | prix par pays, en devise locale (R11) |
| Recharge | `TopUp` | achat d'un pack |
| Paiement | `Payment` | confirmé par le fournisseur uniquement |
| Réservation de crédits | `CreditReservation` | puis débit ou remboursement (R8) |
| Grand livre des crédits | `CreditLedger` / `CreditEntry` | immuable |
| Parrainage | `Referral` | parrain `Referrer`, filleul `Referee` |
| Tâche IA | `AiJob` | génération en tâche de fond |
| Instruction de modification | `AiEditInstruction` | 1 crédit (EDIT-02) |
| Moyen de paiement | `PaymentMethod` | opérateur (MTN MoMo, Orange Money…) |
| Fournisseur de paiement | `PaymentProvider` | agrégateur (Campay, CinetPay…) |
| Pays | `Country` | ISO 3166, devise ISO 4217 |
| Code OTP | `OneTimeCode` | 6 chiffres, 5 min |
