const LEVEL = { a: "Très proches", b: "Proches", c: "Éloignées" };
const OFFRES = {
  assez: [
    ["Caissière principale", "Marché Exemple", "Douala", "hier", "a", "Trois ans de caisse en boutique, comme demandé."],
    ["Caissière polyvalente", "Pharmacie du Wouri", "Douala", "il y a 2 jours", "a", "Caisse et accueil des clients sont dans votre CV."],
    ["Hôtesse de caisse", "Maison Exemple", "Yaoundé", "il y a 3 jours", "a", "Même métier. Le poste est à Yaoundé."],
    ["Agent de caisse", "Station Littoral", "Douala", "il y a 4 jours", "b", "Travail de nuit demandé, à vérifier avec vous."],
    ["Caissière en restaurant", "Table d’Akwa", "Douala", "il y a 6 jours", "b", "La caisse correspond, pas le service en salle."],
    ["Responsable de caisse", "Tissus du Mfoundi", "Yaoundé", "il y a 8 jours", "b", "Une équipe à diriger, vous avez formé deux collègues."],
    ["Caissière comptable", "Cabinet Exemple", "Bafoussam", "il y a 9 jours", "c", "Un diplôme de comptabilité est demandé."],
    ["Guichetière", "Coopérative Exemple", "Garoua", "il y a 12 jours", "c", "Expérience en banque demandée."],
    ["Caissière à mi-temps", "Librairie Exemple", "Douala", "il y a 15 jours", "b", "Mi-temps seulement."],
    ["Agent de guichet", "Transport Exemple", "Kribi", "il y a 18 jours", "c", "Loin de votre ville."],
    ["Caissière de supermarché", "Rayons Exemple", "Yaoundé", "il y a 21 jours", "b", "Même métier, dans une plus grande équipe."],
    ["Hôtesse d’accueil et de caisse", "Clinique Exemple", "Douala", "il y a 24 jours", "b", "L’accueil est dans votre CV, pas le milieu médical."],
    ["Caissière de nuit", "Boulangerie Exemple", "Douala", "il y a 26 jours", "c", "Horaires de nuit seulement."],
    ["Agent d’encaissement", "Services Exemple", "Bertoua", "Date non précisée", "c", "Des déplacements chaque semaine."],
  ],
  peu: [
    ["Cuisinier", "Table des Hauts Plateaux", "Bafoussam", "hier", "a", "Cuisine locale et gestion du marché, comme dans votre CV."],
    ["Second de cuisine", "Hôtel Exemple", "Bafoussam", "il y a 5 jours", "a", "Deux ans en cuisine demandés, vous en avez quatre."],
    ["Aide cuisinier", "Cantine Exemple", "Bafoussam", "il y a 9 jours", "b", "Poste plus simple que votre dernier emploi."],
    ["Chef de partie", "Résidence Exemple", "Bafoussam", "il y a 14 jours", "b", "Pâtisserie demandée, absente de votre CV."],
  ],
  plus: [
    ["Cuisinier de collectivité", "Restauration Exemple", "Bafoussam", "il y a 3 jours", "a", "Service de 80 repas par jour, comme votre poste actuel."],
    ["Cuisinier traiteur", "Fêtes Exemple", "Bafoussam", "il y a 7 jours", "b", "Travail le week-end."],
    ["Commis de cuisine", "Auberge Exemple", "Bafoussam", "Date non précisée", "c", "Poste de débutant."],
  ],
};
const CAS = {
  assez: { nom: "Assez d’offres", metier: "Caissière", autres: ["Vendeuse", "Hôtesse d’accueil"], pays: "Cameroun", ville: "Toutes les villes", n: 14,
    titre: "Il y a assez d’offres", texte: "Les offres viennent de notre base, lue la nuit. Apify n’est pas appelé : cette recherche ne coûte que le tri par l’IA.",
    points: ["Le nombre d’offres s’affiche gratuitement, sans titre ni employeur.", "Le prix suit ce qui existe : 14 offres prêtes, 7 crédits au plus.", "Les offres s’affichent tout de suite, le tri selon le CV arrive ensuite."] },
  peu: { nom: "Peu d’offres", metier: "Cuisinier", autres: ["Pâtissier", "Serveur"], pays: "Cameroun", ville: "Bafoussam", n: 4,
    titre: "Il en manque", texte: "Le candidat paie d’abord les 4 offres prêtes. Il peut ensuite chercher les autres ailleurs, avec Apify.",
    points: ["C’est la question 5 de la fiche : ici, Apify part seulement si le candidat le demande.", "Le prix maximum est écrit. Ce qui n’est pas trouvé est rendu.", "Budget gratuit d’Apify épuisé : le bouton « Chercher ailleurs » disparaît."] },
  rien: { nom: "Aucune offre", metier: "Pâtissier", autres: ["Cuisinier", "Boulanger"], pays: "Cameroun", ville: "Ebolowa", n: 0,
    titre: "Rien dans la base", texte: "Sur vos 7 recherches d’essai, 3 n’avaient rien trouvé. Ici le candidat le sait avant de payer.",
    points: ["L’écran propose tout le pays et une période plus longue, avec leur nombre.", "Il peut quand même chercher ailleurs : rien trouvé, rien payé.", "Il peut être prévenu gratuitement quand une offre arrive."] },
  ferme: { nom: "Pays fermé", metier: "Caissière", autres: ["Vendeuse"], pays: "Portugal", ville: "Toutes les villes", n: null,
    titre: "Pays non préparé, budget épuisé", texte: "Ce pays n’est pas encore dans notre base et le budget gratuit d’Apify est fini jusqu’au 18 janvier.",
    points: ["Aucun crédit n’est pris, la date de réouverture est écrite.", "Les pays toujours ouverts sont proposés.", "Tant qu’il reste du budget gratuit, ce pays marche comme aujourd’hui."] },
  panne: { nom: "Tri en panne", metier: "Caissière", autres: ["Vendeuse"], pays: "Cameroun", ville: "Toutes les villes", n: 14,
    titre: "L’IA ne répond pas", texte: "Le candidat a payé des offres, pas le tri. Elles restent là, rangées par date.",
    points: ["« Réessayer » relance le tri, sans rien payer de plus."] },
  matin: { nom: "Alerte du matin", metier: "Caissière", autres: [], pays: "Cameroun", ville: "Douala", n: 9,
    titre: "Les alertes lisent aussi notre base", texte: "Aujourd’hui une alerte peut donner 10 offres gratuites par jour. Avec une base bien remplie, plus personne n’aurait besoin de payer.",
    points: ["C’est la question 6 de la fiche : ici, 3 offres gratuites par jour.", "Les autres sont annoncées avec leur nombre et leur prix.", "Les alertes n’appellent jamais Apify."] },
};
const ADMIN = {
  "admin-pays": { nom: "Pays", titre: "Où en est chaque pays", texte: "Un pays s’ouvre tout seul avec 5 sites actifs et 100 annonces (question 2 de la fiche). Vos 198 fichiers Excel s’importent un par un.",
    points: ["Un pays importé reste fermé tant que rien n’est contrôlé.", "Le budget gratuit d’Apify restant est toujours visible."] },
  "admin-sources": { nom: "Sites d’un pays", titre: "Les sites du Cameroun", texte: "Chaque site a un état : actif, à contrôler, en panne ou écarté avec sa raison.",
    points: ["Un site qui refuse les robots s’écarte tout seul, on ne le force pas.", "On touche un site pour le contrôler."] },
  "admin-controle": { nom: "Contrôler un site", titre: "Quatre vérifications avant d’activer", texte: "Essayez la lecture, cochez les conditions, puis activez.",
    points: ["L’essai lit 5 annonces au plus et n’en donne aucune aux candidats.", "Un champ absent de l’annonce reste vide : l’IA n’invente rien.", "Changer l’adresse oblige à refaire l’essai."] },
  "admin-nuit": { nom: "Rapport", titre: "La nuit, et le mois", texte: "Ce qui a été lu, ce qui est en panne, et ce que la recherche coûte et rapporte.",
    points: ["Un site en échec trois nuits de suite passe « en panne ».", "L’IA lit 300 annonces par nuit au plus, soit 210 FCFA (question 4)."] },
};
const PAYS = [
  ["Cameroun", "Ouvert", "14 sites actifs sur 100", "412 annonces", "ok"],
  ["Canada", "Ouvert", "9 sites actifs sur 100", "1 240 annonces", "ok"],
  ["Côte d’Ivoire", "En préparation", "3 sites actifs sur 97", "38 annonces", "att"],
  ["Sénégal", "En préparation", "0 site actif sur 84", "Aucune annonce", "att"],
  ["Gabon", "À importer", "59 sites dans le fichier", "Apify seulement", "non"],
  ["Bénin", "À importer", "58 sites dans le fichier", "Apify seulement", "non"],
];
const SITES = [
  ["KamerJob", "Site d’emploi", "À contrôler", "Jamais lu", "att"],
  ["Emploi.cm", "Site d’emploi", "Actif", "96 annonces, cette nuit", "ok"],
  ["MinaJobs", "Site d’emploi", "Actif", "71 annonces, cette nuit", "ok"],
  ["Fonds National de l’Emploi", "Service public", "Actif", "58 annonces, cette nuit", "ok"],
  ["Site d’exemple", "Employeur", "En panne", "Ne répond plus depuis 3 nuits", "ko"],
  ["ReliefWeb", "ONG", "À contrôler", "Autorisation à demander", "att"],
  ["Louma Jobs", "Site d’emploi", "Écarté", "Refuse les robots", "non"],
];
const LUES = [
  { Poste: "Chef de rayon", Employeur: "Magasin Exemple", Ville: "Douala", Contrat: "CDI", "Date limite": "15 janvier 2027", Contact: "trouvé, masqué ici" },
  { Poste: "Chauffeur livreur", Employeur: "Livraison Exemple", Ville: "Yaoundé", Contrat: "", "Date limite": "10 janvier 2027", Contact: "" },
  { Poste: "Assistante de direction", Employeur: "", Ville: "Douala", Contrat: "CDD de 6 mois", "Date limite": "", Contact: "trouvé, masqué ici" },
];
