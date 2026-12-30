/* Personnes et réalisations inventées. Photos libres de droits (StockSnap, CC0) ; écrans d'applications dessinés pour la maquette. */
const DIM={foulard1:[1000,667],foulard2:[1000,667],foulard3:[1000,667],boutique1:[1000,667],boutique2:[750,1000],fete1:[1000,667],fete2:[667,1000],indigo1:[667,1000],indigo2:[667,1000],indigo3:[1000,667],jones1:[1000,690],jones2:[1000,667],fils1:[1000,334],fils2:[1000,666],pagne:[1000,667],pagne2:[1000,667],trajet:[500,1000,1],carnet:[500,1000,1],ecole:[1000,625,1],pharma:[1000,625,1]};
const FACE={
 mireille:()=>face({bg:'var(--tint)',skin:'#7a4a2e',shade:'#5b341f',hair:'#1d120e',top:'var(--field)',top2:'var(--acc)',cut:'wrap'}),
 serge:()=>face({bg:'var(--tint)',skin:'#6b3f27',shade:'#4c2b1a',hair:'#14100e',top:'var(--field)',top2:'var(--acc)',cut:'short'})};
const PEOPLE={
 mireille:{id:'mireille',first:'Mireille',last:'Etoa',slug:'mireille-etoa',job:'Couturière et créatrice textile',city:'Douala',years:11,
  headline:'Des tissus imprimés et des vêtements cousus à Douala.',
  intro:'Je dessine des imprimés, je les teins et je les couds. Onze ans de métier, un atelier à Akwa, et des commandes de Douala à Libreville.',
  skills:['Impression sur tissu','Patronage','Teinture indigo','Couture sur mesure','Broderie','Retouche'],
  exp:[['Atelier Etoa, à mon compte','Douala','Depuis 2019'],['Couturière, Maison Ndolè','Douala','2015 à 2019'],['CAP Industrie de l’habillement','Yaoundé','2015']],
  mail:'mireille@exemple.cm',tel:'+237 6 90 00 00 00',
  projects:[
   {id:'foulards',t:'Foulards Wouri',role:'Dessin et impression',y:'2026',place:'Collection personnelle',desc:'Douze foulards imprimés à la main. Les motifs viennent des pirogues et des filets du fleuve Wouri. Vendus en trois semaines.',imgs:['foulard1','foulard2','foulard3']},
   {id:'indigo',t:'Indigo, série bleue',role:'Teinture',y:'2025',place:'Commande, Yaoundé',desc:'Quarante mètres de coton teints en cuve, du bleu pâle au bleu nuit, pour les rideaux et les coussins d’une maison d’hôtes.',imgs:['indigo1','indigo2','indigo3']},
   {id:'boutique',t:'La boutique d’Akwa',role:'Collection et mise en place',y:'2025',place:'Douala',desc:'Une première boutique : quatre-vingts pièces cousues à l’atelier, le mobilier et la présentation en vitrine.',imgs:['boutique1','boutique2']},
   {id:'fete',t:'Pagne de fête',role:'Création',y:'2024',place:'Mariage à Kribi',desc:'Un tissu bordeaux et or pour soixante invités, coupé et cousu en cinq semaines.',imgs:['fete1','fete2']},
   {id:'jones',t:'La Jones de l’atelier',role:'Restauration',y:'2023',place:'Atelier',desc:'Une machine à coudre ancienne, démontée, nettoyée et remise en service. Elle coud encore les ourlets.',imgs:['jones1','jones2']}]},
 serge:{id:'serge',first:'Serge',last:'Ngassa',slug:'serge-ngassa',job:'Développeur mobile',city:'Yaoundé',years:6,
  headline:'Des applications simples, qui marchent avec peu de réseau.',
  intro:'Je conçois et je développe des applications pour des commerces, des écoles et des transporteurs. Six ans de métier, sept applications en service.',
  skills:['Flutter','Kotlin','React','API REST','PostgreSQL','Paiement mobile'],
  exp:[['Développeur mobile indépendant','Yaoundé','Depuis 2022'],['Développeur, Studio Mbala','Douala','2020 à 2022'],['Licence informatique','Yaoundé','2020']],
  mail:'serge@exemple.cm',tel:'+237 6 70 00 00 00',
  projects:[
   {id:'trajet',t:'Trajet',role:'Application complète',y:'2026',place:'Yaoundé',desc:'Commander une moto en trois gestes. La carte reste lisible hors connexion et le prix est fixé avant le départ.',imgs:['trajet']},
   {id:'ecole',t:'Tableau noir',role:'Interface et serveur',y:'2025',place:'Réseau de 4 écoles',desc:'Présences, notes et paiements d’une école sur un seul écran. L’appel d’une classe prend moins d’une minute.',imgs:['ecole']},
   {id:'carnet',t:'Le carnet',role:'Application complète',y:'2025',place:'Boutiques de quartier',desc:'Le cahier de ventes d’une boutique, sur téléphone. Les ventes sont notées sans réseau, puis envoyées.',imgs:['carnet']},
   {id:'pharma',t:'Pharmacie proche',role:'Site web',y:'2024',place:'Douala',desc:'Trouver la pharmacie qui a votre médicament, près de vous, avec la distance.',imgs:['pharma']}]}};
const TPL=[
 {id:'kiosque',n:'Kiosque',job:'Création, mode, artisanat',txt:'Votre nom en très grand, les réalisations en cartes qui se posent l’une sur l’autre.',pal:'soleil'},
 {id:'mosaique',n:'Mosaïque',job:'Tous les métiers',txt:'Des blocs de tailles différentes : qui vous êtes, vos chiffres, vos photos.',pal:'lagune'},
 {id:'defile',n:'Défilé',job:'Photo, mode, décoration',txt:'Les photos défilent de côté, chacune dans son format, jamais coupée.',pal:'hibiscus'},
 {id:'sommaire',n:'Sommaire',job:'Architecture, écriture, conseil',txt:'Une liste élégante. La photo apparaît quand on touche une ligne.',pal:'craie'},
 {id:'studio',n:'Studio',job:'Image, web, vidéo',txt:'Sombre. Chaque image grandit jusqu’à remplir l’écran.',pal:'nuit'},
 {id:'fil',n:'Fil',job:'Technique, bureau, gestion',txt:'Votre identité reste à gauche, le parcours et les projets défilent à droite.',pal:'foret'}];
const PAL={
 soleil:{n:'Soleil',bg:'#ffffff',ink:'#17130a',field:'#ffc21a',on:'#17130a',acc:'#c92a12',onacc:'#ffffff',tint:'#fff0c2'},
 lagune:{n:'Lagune',bg:'#e6f2f3',ink:'#06272e',field:'#0a6f7d',on:'#ffffff',acc:'#ff7350',onacc:'#26100a',tint:'#ffffff'},
 hibiscus:{n:'Hibiscus',bg:'#fff4f6',ink:'#2b0a17',field:'#b01450',on:'#ffffff',acc:'#b01450',onacc:'#ffffff',tint:'#ffd9e3'},
 craie:{n:'Craie',bg:'#ffffff',ink:'#111318',field:'#1f3bd6',on:'#ffffff',acc:'#1f3bd6',onacc:'#ffffff',tint:'#eef0f6'},
 nuit:{n:'Nuit',bg:'#101116',ink:'#f3f1ec',field:'#1c1e26',on:'#f3f1ec',acc:'#ff8464',onacc:'#26100a',tint:'#262933'},
 foret:{n:'Forêt',bg:'#f2f6f0',ink:'#0e2a1d',field:'#0f5a3c',on:'#f5fbf4',acc:'#0f5a3c',onacc:'#f5fbf4',tint:'#dbe8d9'}};
