using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional
#pragma warning disable CA1861 // Données de référence : chaque liste n'est insérée qu'une fois

namespace CvIa.Infrastructure.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CvChoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cv_choice_lists",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    choices = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cv_choice_lists", x => new { x.country_code, x.language, x.kind });
                    table.CheckConstraint("ck_cv_choice_lists_kind", "kind IN ('cities','degrees','languages')");
                    table.CheckConstraint("ck_cv_choice_lists_language", "language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_cv_choice_lists_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "occupations",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "char(2)", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    feminine_title = table.Column<string>(type: "text", nullable: true),
                    tasks = table.Column<string[]>(type: "text[]", nullable: false),
                    skills = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_occupations", x => new { x.country_code, x.language, x.position });
                    table.CheckConstraint("ck_occupations_language", "language IN ('fr','en')");
                    table.ForeignKey(
                        name: "fk_occupations_countries_country_code",
                        column: x => x.country_code,
                        principalTable: "countries",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "cv_choice_lists",
                columns: new[] { "country_code", "kind", "language", "choices" },
                values: new object[,]
                {
                    { "CM", "cities", "en", new[] { "Douala", "Yaoundé", "Bafoussam", "Garoua", "Bamenda", "Maroua", "Ngaoundéré", "Bertoua", "Kribi", "Limbe", "Buea", "Ebolowa" } },
                    { "CM", "degrees", "en", new[] { "First School Leaving Certificate", "GCE O Level", "GCE A Level", "HND", "BTS", "Bachelor's degree", "Master's degree", "PhD", "Short course" } },
                    { "CM", "languages", "en", new[] { "English", "French", "Pidgin", "Fulfulde", "Ewondo", "Duala" } },
                    { "CM", "cities", "fr", new[] { "Douala", "Yaoundé", "Bafoussam", "Garoua", "Bamenda", "Maroua", "Ngaoundéré", "Bertoua", "Kribi", "Limbe", "Buea", "Ebolowa" } },
                    { "CM", "degrees", "fr", new[] { "CEP", "BEPC", "CAP", "Probatoire", "Baccalauréat", "BTS", "HND", "Licence", "Master", "Doctorat", "Formation courte" } },
                    { "CM", "languages", "fr", new[] { "Français", "Anglais", "Pidgin", "Fulfulde", "Ewondo", "Duala" } }
                });

            migrationBuilder.InsertData(
                table: "occupations",
                columns: new[] { "country_code", "language", "position", "feminine_title", "skills", "tasks", "title" },
                values: new object[,]
                {
                    { "CM", "en", (short)1, null, new[] { "Customer service", "Negotiation", "Quick arithmetic", "Stock control", "Mobile Money", "People skills" }, new[] { "Welcome and advise customers", "Run the till", "Arrange the shelves", "Count the stock", "Take Mobile Money payments" }, "Sales assistant" },
                    { "CM", "en", (short)2, null, new[] { "Excel", "Sage", "Invoicing", "Tax returns", "Organisation", "Accuracy" }, new[] { "Record invoices", "Keep the cash book", "Follow up payments", "Prepare tax returns", "Reconcile bank statements" }, "Accountant" },
                    { "CM", "en", (short)3, null, new[] { "Word", "Excel", "Reception", "Good spelling", "Organisation", "Discretion" }, new[] { "Answer the phone", "Welcome visitors", "Write letters", "File documents", "Manage the diary" }, "Secretary" },
                    { "CM", "en", (short)4, null, new[] { "Driving licence B", "Safe driving", "Knowledge of the city", "Punctuality", "Basic mechanics", "Politeness" }, new[] { "Drive people around town", "Transport goods", "Look after the vehicle", "Keep to the schedule", "Fill in the logbook" }, "Driver" },
                    { "CM", "en", (short)5, null, new[] { "Local cooking", "Hygiene", "Speed", "Baking", "Teamwork", "Organisation" }, new[] { "Prepare meals", "Manage the kitchen stock", "Clean the kitchen", "Buy the ingredients", "Prepare orders" }, "Cook" },
                    { "CM", "en", (short)6, "Waitress", new[] { "Customer service", "Good memory", "Speed", "Friendly manner", "Teamwork", "Hygiene" }, new[] { "Welcome customers", "Take orders", "Serve at table", "Take payments", "Prepare the dining room" }, "Waiter" },
                    { "CM", "en", (short)7, null, new[] { "Quick arithmetic", "Honesty", "Till software", "Mobile Money", "Customer service", "Concentration" }, new[] { "Take payments from customers", "Give change", "Count the till in the evening", "Take Mobile Money payments", "Welcome customers" }, "Cashier" },
                    { "CM", "en", (short)8, null, new[] { "Cleanliness", "Discretion", "Punctuality", "Ironing", "Cleaning products", "Independence" }, new[] { "Clean offices and bedrooms", "Wash and iron clothes", "Empty the bins", "Disinfect the toilets", "Keep track of supplies" }, "Cleaner" },
                    { "CM", "en", (short)9, null, new[] { "Alertness", "Calm under pressure", "First aid", "Punctuality", "Physical fitness", "Politeness" }, new[] { "Check people coming in and out", "Patrol the site", "Keep the visitors' book", "Watch the cameras", "Raise the alarm in case of danger" }, "Security guard" },
                    { "CM", "en", (short)10, "Seamstress", new[] { "Sewing machine", "Cutting", "Alterations", "Embroidery", "Precision", "Creativity" }, new[] { "Take measurements", "Cut the fabric", "Sew made-to-measure clothes", "Make alterations", "Advise customers" }, "Tailor" },
                    { "CM", "en", (short)11, null, new[] { "Braiding", "Weaving", "Cutting", "Hair care", "Hygiene", "People skills" }, new[] { "Welcome customers", "Braid and weave hair", "Cut hair", "Advise on hair care", "Clean the salon" }, "Hairdresser" },
                    { "CM", "en", (short)12, null, new[] { "Bricklaying", "Tiling", "Formwork", "Plan reading", "Teamwork", "Stamina" }, new[] { "Build walls", "Mix concrete", "Cast slabs", "Lay tiles", "Read a simple plan" }, "Bricklayer" },
                    { "CM", "en", (short)13, null, new[] { "Woodwork", "Measuring", "Wood machines", "Varnishing", "Precision", "Creativity" }, new[] { "Make furniture", "Fit doors and windows", "Take measurements", "Repair furniture", "Prepare quotes" }, "Carpenter" },
                    { "CM", "en", (short)14, null, new[] { "Electrical installation", "Fault finding", "Diagram reading", "Safety", "Solar power", "Accuracy" }, new[] { "Wire a house", "Find and repair faults", "Fit sockets and lights", "Install generators", "Prepare quotes" }, "Electrician" },
                    { "CM", "en", (short)15, null, new[] { "Plumbing", "Welding", "Repairs", "Bathroom fitting", "Independence", "Speed" }, new[] { "Install pipes", "Repair leaks", "Fit bathrooms", "Unblock drains", "Prepare quotes" }, "Plumber" },
                    { "CM", "en", (short)16, null, new[] { "Car mechanics", "Motorbike mechanics", "Diagnosis", "Car electrics", "Tools", "Accuracy" }, new[] { "Find faults", "Change the oil", "Replace parts", "Repair brakes", "Test repaired vehicles" }, "Mechanic" },
                    { "CM", "en", (short)17, null, new[] { "Arc welding", "Gas welding", "Cutting", "Plan reading", "Safety", "Precision" }, new[] { "Weld gates and grilles", "Cut metal", "Take measurements", "Sand and paint", "Install at the customer's home" }, "Welder" },
                    { "CM", "en", (short)18, null, new[] { "Painting", "Filling", "Finishing", "Working at height", "Cleanliness", "Speed" }, new[] { "Prepare the walls", "Paint inside and outside", "Apply filler", "Protect and clean the site", "Advise on colours" }, "Painter and decorator" },
                    { "CM", "en", (short)19, null, new[] { "Driving licence A", "Knowledge of the city", "Punctuality", "Mobile Money", "Safe driving", "Politeness" }, new[] { "Deliver parcels by motorbike", "Plan the round", "Take payment on delivery", "Call customers", "Look after the motorbike" }, "Delivery rider" },
                    { "CM", "en", (short)20, null, new[] { "Negotiation", "Prospecting", "Public speaking", "Customer follow-up", "Excel", "Perseverance" }, new[] { "Find new customers", "Present the products", "Negotiate prices", "Follow up orders", "Report on sales" }, "Sales representative" },
                    { "CM", "en", (short)21, null, new[] { "Teaching methods", "Patience", "Classroom management", "Public speaking", "Organisation", "Listening" }, new[] { "Prepare lessons", "Teach the class", "Mark homework", "Support struggling pupils", "Meet parents" }, "Teacher" },
                    { "CM", "en", (short)22, null, new[] { "Nursing care", "First aid", "Hygiene", "Listening", "Calm under pressure", "Teamwork" }, new[] { "Welcome patients", "Give care and change dressings", "Give prescribed treatments", "Take blood pressure and temperature", "Keep patient records" }, "Nurse" },
                    { "CM", "en", (short)23, null, new[] { "Hygiene", "Listening", "Patience", "Discretion", "First aid", "Teamwork" }, new[] { "Help patients wash", "Serve meals", "Make the beds", "Accompany patients", "Tell the nurse about any problem" }, "Nursing assistant" },
                    { "CM", "en", (short)24, null, new[] { "Customer service", "French", "Booking software", "Smart appearance", "Organisation", "Discretion" }, new[] { "Welcome guests", "Take bookings", "Answer the phone", "Hand over the keys", "Prepare bills" }, "Receptionist" },
                    { "CM", "en", (short)25, null, new[] { "Stock control", "Excel", "Stocktaking", "Organisation", "Accuracy", "Physical fitness" }, new[] { "Receive goods", "Keep the store tidy", "Prepare orders", "Do the stocktaking", "Keep the stock cards" }, "Storekeeper" },
                    { "CM", "en", (short)26, null, new[] { "Patience", "Kindness", "Hygiene", "First aid", "Educational games", "Punctuality" }, new[] { "Look after children", "Prepare their meals", "Help with homework", "Give baths", "Take them to school" }, "Childminder" },
                    { "CM", "en", (short)27, null, new[] { "Good phone manner", "Listening", "Patience", "Fast typing", "French", "Self-control" }, new[] { "Answer customer calls", "Solve their problems", "Record requests", "Call customers back", "Present offers" }, "Call centre agent" },
                    { "CM", "en", (short)28, null, new[] { "Windows", "Troubleshooting", "Networks", "Maintenance", "Clear explanations", "Office" }, new[] { "Repair computers", "Install software", "Set up a network", "Help users", "Back up data" }, "IT technician" },
                    { "CM", "en", (short)29, null, new[] { "Photoshop", "Illustrator", "Canva", "Creativity", "Printing", "Meeting deadlines" }, new[] { "Create posters and logos", "Retouch photos", "Prepare files for printing", "Create images for social media", "Discuss needs with the customer" }, "Graphic designer" },
                    { "CM", "en", (short)30, null, new[] { "Food crops", "Livestock", "Watering", "Knowledge of the seasons", "Stamina", "Market selling" }, new[] { "Prepare the soil", "Sow and plant", "Look after the crops", "Harvest", "Sell the harvest" }, "Farmer" },
                    { "CM", "en", (short)31, null, new[] { "Facebook", "Instagram", "TikTok", "Canva", "Writing", "Creativity" }, new[] { "Post on social media", "Reply to messages", "Create visuals", "Follow the statistics", "Run an online community" }, "Community manager" },
                    { "CM", "fr", (short)1, "Vendeuse", new[] { "Accueil des clients", "Négociation", "Calcul rapide", "Gestion du stock", "Mobile Money", "Sens du contact" }, new[] { "Accueillir et conseiller les clients", "Tenir la caisse", "Ranger les rayons", "Compter le stock", "Encaisser par Mobile Money" }, "Vendeur" },
                    { "CM", "fr", (short)2, null, new[] { "Excel", "Sage", "Facturation", "Déclarations fiscales", "Organisation", "Rigueur" }, new[] { "Saisir les factures", "Tenir la caisse", "Suivre les paiements", "Préparer les déclarations fiscales", "Faire les rapprochements bancaires" }, "Comptable" },
                    { "CM", "fr", (short)3, null, new[] { "Word", "Excel", "Accueil", "Orthographe", "Organisation", "Discrétion" }, new[] { "Répondre au téléphone", "Accueillir les visiteurs", "Rédiger des courriers", "Classer les dossiers", "Gérer l'agenda" }, "Secrétaire" },
                    { "CM", "fr", (short)4, "Chauffeuse", new[] { "Permis B", "Conduite prudente", "Connaissance de la ville", "Ponctualité", "Petite mécanique", "Politesse" }, new[] { "Conduire des personnes en ville", "Transporter des marchandises", "Entretenir le véhicule", "Respecter les horaires", "Tenir le carnet de bord" }, "Chauffeur" },
                    { "CM", "fr", (short)5, "Cuisinière", new[] { "Cuisine locale", "Hygiène", "Rapidité", "Pâtisserie", "Travail en équipe", "Organisation" }, new[] { "Préparer les plats", "Gérer le stock de la cuisine", "Nettoyer la cuisine", "Faire les achats", "Préparer les commandes" }, "Cuisinier" },
                    { "CM", "fr", (short)6, "Serveuse", new[] { "Accueil", "Bonne mémoire", "Rapidité", "Sourire", "Travail en équipe", "Hygiène" }, new[] { "Accueillir les clients", "Prendre les commandes", "Servir à table", "Encaisser les clients", "Préparer la salle" }, "Serveur" },
                    { "CM", "fr", (short)7, "Caissière", new[] { "Calcul rapide", "Honnêteté", "Logiciel de caisse", "Mobile Money", "Accueil", "Concentration" }, new[] { "Encaisser les clients", "Rendre la monnaie", "Compter la caisse le soir", "Encaisser par Mobile Money", "Accueillir les clients" }, "Caissier" },
                    { "CM", "fr", (short)8, "Agente d'entretien", new[] { "Propreté", "Discrétion", "Ponctualité", "Repassage", "Produits d'entretien", "Autonomie" }, new[] { "Nettoyer les bureaux et les chambres", "Laver et repasser le linge", "Vider les poubelles", "Désinfecter les sanitaires", "Suivre le stock de produits" }, "Agent d'entretien" },
                    { "CM", "fr", (short)9, "Agente de sécurité", new[] { "Vigilance", "Sang-froid", "Premiers secours", "Ponctualité", "Bonne condition physique", "Politesse" }, new[] { "Contrôler les entrées et les sorties", "Faire des rondes", "Tenir le registre des visiteurs", "Surveiller les caméras", "Alerter en cas de danger" }, "Agent de sécurité" },
                    { "CM", "fr", (short)10, "Couturière", new[] { "Machine à coudre", "Coupe", "Retouches", "Broderie", "Précision", "Créativité" }, new[] { "Prendre les mesures", "Couper le tissu", "Coudre des vêtements sur mesure", "Faire les retouches", "Conseiller les clients" }, "Couturier" },
                    { "CM", "fr", (short)11, "Coiffeuse", new[] { "Tresses", "Tissage", "Coupe", "Soins des cheveux", "Hygiène", "Sens du contact" }, new[] { "Accueillir les clients", "Faire des tresses et des tissages", "Couper les cheveux", "Conseiller sur les soins", "Nettoyer le salon" }, "Coiffeur" },
                    { "CM", "fr", (short)12, "Maçonne", new[] { "Maçonnerie", "Carrelage", "Coffrage", "Lecture de plan", "Travail en équipe", "Endurance" }, new[] { "Monter des murs", "Préparer le béton", "Couler des dalles", "Poser des carreaux", "Lire un plan simple" }, "Maçon" },
                    { "CM", "fr", (short)13, "Menuisière", new[] { "Travail du bois", "Mesures", "Machines à bois", "Vernis", "Précision", "Créativité" }, new[] { "Fabriquer des meubles", "Poser des portes et des fenêtres", "Prendre les mesures", "Réparer des meubles", "Faire des devis" }, "Menuisier" },
                    { "CM", "fr", (short)14, "Électricienne", new[] { "Installation électrique", "Dépannage", "Lecture de schéma", "Sécurité", "Énergie solaire", "Rigueur" }, new[] { "Installer le courant dans une maison", "Trouver et réparer les pannes", "Poser des prises et des lampes", "Installer des groupes électrogènes", "Faire des devis" }, "Électricien" },
                    { "CM", "fr", (short)15, "Plombière", new[] { "Plomberie", "Soudure", "Dépannage", "Sanitaires", "Autonomie", "Rapidité" }, new[] { "Installer des tuyaux", "Réparer les fuites", "Poser des sanitaires", "Déboucher les canalisations", "Faire des devis" }, "Plombier" },
                    { "CM", "fr", (short)16, "Mécanicienne", new[] { "Mécanique auto", "Mécanique moto", "Diagnostic", "Électricité auto", "Outillage", "Rigueur" }, new[] { "Trouver les pannes", "Faire les vidanges", "Changer les pièces", "Réparer les freins", "Essayer les véhicules réparés" }, "Mécanicien" },
                    { "CM", "fr", (short)17, "Soudeuse", new[] { "Soudure à l'arc", "Soudure au gaz", "Découpe", "Lecture de plan", "Sécurité", "Précision" }, new[] { "Souder des portails et des grilles", "Couper le métal", "Prendre les mesures", "Poncer et peindre", "Installer chez le client" }, "Soudeur" },
                    { "CM", "fr", (short)18, null, new[] { "Peinture", "Enduit", "Finitions", "Travail en hauteur", "Propreté", "Rapidité" }, new[] { "Préparer les murs", "Peindre l'intérieur et l'extérieur", "Poser l'enduit", "Protéger et nettoyer le chantier", "Conseiller sur les couleurs" }, "Peintre en bâtiment" },
                    { "CM", "fr", (short)19, "Livreuse", new[] { "Permis A", "Connaissance de la ville", "Ponctualité", "Mobile Money", "Prudence", "Politesse" }, new[] { "Livrer des colis à moto", "Préparer la tournée", "Encaisser à la livraison", "Appeler les clients", "Entretenir la moto" }, "Livreur" },
                    { "CM", "fr", (short)20, "Commerciale", new[] { "Négociation", "Prospection", "Aisance à l'oral", "Suivi des clients", "Excel", "Persévérance" }, new[] { "Trouver de nouveaux clients", "Présenter les produits", "Négocier les prix", "Suivre les commandes", "Faire un rapport des ventes" }, "Commercial" },
                    { "CM", "fr", (short)21, "Enseignante", new[] { "Pédagogie", "Patience", "Gestion de classe", "Aisance à l'oral", "Organisation", "Écoute" }, new[] { "Préparer les cours", "Faire la classe", "Corriger les devoirs", "Suivre les élèves en difficulté", "Rencontrer les parents" }, "Enseignant" },
                    { "CM", "fr", (short)22, "Infirmière", new[] { "Soins infirmiers", "Premiers secours", "Hygiène", "Écoute", "Sang-froid", "Travail en équipe" }, new[] { "Accueillir les patients", "Faire les soins et les pansements", "Donner les traitements prescrits", "Prendre la tension et la température", "Tenir le dossier des patients" }, "Infirmier" },
                    { "CM", "fr", (short)23, "Aide-soignante", new[] { "Hygiène", "Écoute", "Patience", "Discrétion", "Premiers secours", "Travail en équipe" }, new[] { "Aider les patients à se laver", "Distribuer les repas", "Refaire les lits", "Accompagner les patients", "Prévenir l'infirmier d'un problème" }, "Aide-soignant" },
                    { "CM", "fr", (short)24, null, new[] { "Accueil", "Anglais", "Logiciel de réservation", "Présentation soignée", "Organisation", "Discrétion" }, new[] { "Accueillir les clients", "Prendre les réservations", "Répondre au téléphone", "Remettre les clés", "Préparer les factures" }, "Réceptionniste" },
                    { "CM", "fr", (short)25, "Magasinière", new[] { "Gestion du stock", "Excel", "Inventaire", "Organisation", "Rigueur", "Bonne condition physique" }, new[] { "Recevoir les marchandises", "Ranger le magasin", "Préparer les commandes", "Faire l'inventaire", "Tenir les fiches de stock" }, "Magasinier" },
                    { "CM", "fr", (short)26, null, new[] { "Patience", "Douceur", "Hygiène", "Premiers secours", "Jeux éducatifs", "Ponctualité" }, new[] { "Surveiller les enfants", "Préparer leurs repas", "Aider aux devoirs", "Donner le bain", "Accompagner à l'école" }, "Garde d'enfants" },
                    { "CM", "fr", (short)27, "Téléconseillère", new[] { "Aisance au téléphone", "Écoute", "Patience", "Saisie rapide", "Anglais", "Maîtrise de soi" }, new[] { "Répondre aux appels des clients", "Résoudre leurs problèmes", "Noter les demandes", "Rappeler les clients", "Présenter les offres" }, "Téléconseiller" },
                    { "CM", "fr", (short)28, "Technicienne informatique", new[] { "Windows", "Dépannage", "Réseaux", "Maintenance", "Pédagogie", "Office" }, new[] { "Réparer des ordinateurs", "Installer des logiciels", "Installer un réseau", "Aider les utilisateurs", "Sauvegarder les données" }, "Technicien informatique" },
                    { "CM", "fr", (short)29, null, new[] { "Photoshop", "Illustrator", "Canva", "Créativité", "Impression", "Respect des délais" }, new[] { "Créer des affiches et des logos", "Retoucher des photos", "Préparer les fichiers pour l'impression", "Créer des images pour les réseaux sociaux", "Discuter du besoin avec le client" }, "Infographiste" },
                    { "CM", "fr", (short)30, "Agricultrice", new[] { "Cultures vivrières", "Élevage", "Arrosage", "Connaissance des saisons", "Endurance", "Vente au marché" }, new[] { "Préparer le sol", "Semer et planter", "Entretenir les cultures", "Récolter", "Vendre la récolte" }, "Agriculteur" },
                    { "CM", "fr", (short)31, null, new[] { "Facebook", "Instagram", "TikTok", "Canva", "Rédaction", "Créativité" }, new[] { "Publier sur les réseaux sociaux", "Répondre aux messages", "Créer des visuels", "Suivre les statistiques", "Animer une communauté" }, "Community manager" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cv_choice_lists");

            migrationBuilder.DropTable(
                name: "occupations");
        }
    }
}