using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoNight;

/// <summary>Les annonces inventées de la démonstration : assez longues pour être lues, sauf une sur dix, comme sur les vrais sites.</summary>
internal static class DemoPostings
{
    private static readonly (string Title, string[] Missions, string[] Skills)[] Jobs =
    [
        ("Comptable",
            ["Saisir les factures et suivre les règlements", "Préparer les déclarations fiscales du mois", "Faire le rapprochement des comptes en banque"],
            ["Sage", "Excel", "Fiscalité"]),
        ("Chauffeur",
            ["Livrer les clients de la ville et des environs", "Vérifier le véhicule chaque matin", "Faire signer les bons de livraison"],
            ["Permis C", "Conduite en ville", "Entretien courant"]),
        ("Infirmier",
            ["Accueillir les patients et prendre leurs constantes", "Faire les soins prescrits par le médecin", "Tenir à jour les dossiers"],
            ["Soins infirmiers", "Hygiène", "Écoute"]),
        ("Commercial",
            ["Trouver de nouveaux clients dans le quartier", "Présenter les produits et négocier les prix", "Suivre les commandes jusqu'à la livraison"],
            ["Prospection", "Négociation", "Relation client"]),
        ("Développeur",
            ["Écrire et tester les nouvelles pages du site", "Corriger les erreurs signalées par les clients", "Documenter le travail fait"],
            ["JavaScript", "SQL", "Git"]),
        ("Secrétaire",
            ["Répondre au téléphone et accueillir les visiteurs", "Préparer les courriers et les comptes rendus", "Classer les dossiers"],
            ["Word", "Excel", "Organisation"]),
        ("Électricien",
            ["Poser les câbles et les tableaux électriques", "Chercher les pannes et les réparer", "Respecter les règles de sécurité du chantier"],
            ["Lecture de plans", "Habilitation électrique", "Dépannage"]),
        ("Caissier",
            ["Encaisser les achats et rendre la monnaie", "Compter la caisse à l'ouverture et à la fermeture", "Renseigner les clients"],
            ["Tenue de caisse", "Calcul", "Accueil"]),
        ("Cuisinier",
            ["Préparer les plats du jour", "Gérer les stocks de la cuisine", "Garder le poste de travail propre"],
            ["Cuisine locale", "Hygiène alimentaire", "Travail en équipe"]),
        ("Maçon",
            ["Monter les murs et couler les dalles", "Lire les plans avec le chef de chantier", "Préparer le mortier et le béton"],
            ["Maçonnerie", "Lecture de plans", "Coffrage"]),
        ("Vendeur",
            ["Conseiller les clients du magasin", "Ranger les rayons et poser les prix", "Prévenir quand un produit manque"],
            ["Vente", "Accueil", "Tenue de rayon"]),
        ("Magasinier",
            ["Recevoir et contrôler les marchandises", "Ranger le dépôt et préparer les commandes", "Faire l'inventaire chaque mois"],
            ["Gestion de stock", "Chariot élévateur", "Excel"]),
        ("Enseignant",
            ["Préparer et donner les cours", "Corriger les devoirs et suivre les élèves", "Rencontrer les parents chaque trimestre"],
            ["Pédagogie", "Préparation de cours", "Écoute"]),
    ];

    public static CatalogPosting At(int n, string country, string host, string town, DateOnly night)
    {
        var (title, missions, skills) = Jobs[n % Jobs.Length];
        var company = FormattableString.Invariant($"Entreprise inventée {n % 9 + 1}");
        // Une annonce sur huit ne dit pas sa date.
        var postedOn = n % 8 == 7 ? (DateOnly?)null : night.AddDays(-(n % 20));
        var body = n % 10 == 9 ? $"{title} à {town}. Annonce de démonstration." : Body(title, company, town, missions, skills);
        var sheet = new JobOfferSheet(title, company, town, n % 3 == 0 ? "cdd" : "cdi", missions, skills, "", "", "fr", Deadline: null);
        return new CatalogPosting(
            country,
            CatalogPosting.FingerprintOf(country, sheet, body),
            IsRemote: n % 13 == 12,
            IsResidentsOnly: n % 11 == 10,
            postedOn,
            PostingLifetime.VisibleUntil(deadline: null, postedOn, night),
            sheet,
            body,
            Salary: null,
            n % 2 == 0 ? FormattableString.Invariant($"recrutement{n}@{host}.exemple.test") : null,
            Phone: null);
    }

    private static string Body(string title, string company, string town, string[] missions, string[] skills) =>
        $"""
        {company} recherche pour son équipe de {town} : {title} (F/H).

        Vos missions :
        - {string.Join("\n- ", missions)}

        Votre profil :
        - Une première expérience à un poste semblable
        - {string.Join("\n- ", skills)}

        Poste à pourvoir rapidement. Annonce de démonstration, inventée.
        """;
}