{
  const $ = (s, r = document) => r.querySelector(s);
  const ic = (n) => `<svg class="i" viewBox="0 0 24 24" aria-hidden="true">${ICONES[n] || ""}</svg>`;
  const pl = (n, mot) => `${n} ${mot}${n > 1 ? "s" : ""}`;
  const prix = (n) => Math.ceil(n / 2);
  const app = $("#app"), cadre = $("#cadre");
  let ecran = "assez", etape = "form", choix = 10, tri = false, suite = null, filtre = "Tous", essai = 0, lu = false, actif = false, prevenu = false, raison = "", ecarter = false, importe = false, adresse = "";
  let rate = false;
  const minuteries = [];
  const plusTard = (f, ms) => minuteries.push(setTimeout(f, ms));

  const polo = (titre, texte) => `<div class="carte polo entre" role="status"><img src="mascotte.svg" alt=""><div><h3>${titre}</h3><p class="pt">${texte}</p></div></div>`;
  const cote = (admin) => `<div class="cote"><b>${admin ? "Administration" : "CV IA"}</b>${(admin
    ? [["globe", "Sources d’offres", 1], ["user", "Comptes"], ["package", "Packs"], ["coins", "Coûts IA"], ["chart-column", "Indicateurs"]]
    : [["house", "Accueil"], ["file-text", "Mon CV"], ["search", "Trouver", 1], ["briefcase", "Mes offres"], ["coins", "Crédits"]])
    .map(([i, t, la]) => `<span class="${la ? "la" : ""}">${ic(i)}${t}</span>`).join("")}</div>`;
  const page = (titre, corps, bas = "", { admin = false, etroit = true, retour = "" } = {}) => {
    const haut = $(".corps", app)?.scrollTop || 0, meme = app.dataset.titre === titre;
    app.innerHTML = `${cote(admin)}<div class="vue"><div class="tete"><button type="button" class="rond" aria-label="Retour" data-a="${retour || "refaire"}">${ic("chevron-left")}</button><h2>${titre}</h2></div>
      <div class="corps ${etroit ? "etroit" : ""}">${corps}</div>${bas ? `<div class="bas">${bas}</div>` : ""}</div>`;
    app.dataset.titre = titre;
    if (meme) $(".corps", app).scrollTop = haut;
  };

  /* Candidat */
  const cas = () => CAS[ecran];
  const formulaire = () => {
    const c = cas();
    const champ = (i, a, b) => `<button type="button" class="ligne" data-a="rien">${ic(i)}<span><small>${a}</small><b>${b}</b></span>${ic("chevron-down")}</button>`;
    const haut = `<section class="carte"><label class="lb" for="metier">Métier</label><input class="ch" id="metier" value="${c.metier}" readonly>
      <div class="puces">${c.autres.map((a) => `<button type="button" class="puce" data-a="rien">${a}</button>`).join("")}</div></section>
      <section class="carte">${champ("map", "Pays", c.pays)}${champ("map-pin", "Ville", c.ville)}${champ("calendar-days", "Annonces publiées", c.periode || "30 derniers jours")}${champ("file-text", "Chercher avec", "CV global")}</section>`;
    let pret, bas;
    if (c.n === null) {
      pret = `<section class="carte"><h3>La recherche au Portugal rouvre le 18 janvier</h3><p class="pt" style="margin-top:6px">Dans ce pays, le nombre de recherches est limité chaque mois. Aucun crédit n’est pris.</p>
        <h3 style="margin-top:14px">Ouverts maintenant</h3><div class="puces"><button type="button" class="puce" data-a="ouvert">Cameroun, 14 offres</button><button type="button" class="puce" data-a="rien">Canada, 126 offres</button><button type="button" class="puce" data-a="rien">À distance, 31 offres</button></div></section>`;
      bas = `<button type="button" class="b pl" disabled>${ic("search")}Chercher</button><p class="pt">Changez de pays pour chercher maintenant.</p>`;
    } else if (c.n === 0) {
      pret = `<section class="carte pret"><strong>0</strong><div><h3>Aucune offre prête à Ebolowa</h3><p class="pt">Vous n’avez rien à payer.</p></div></section>
        <section class="carte"><h3>En cherchant plus large</h3><div class="puces">
        <button type="button" class="puce" data-a="toutes">Tout le Cameroun : 6 offres</button><button type="button" class="puce" data-a="toutes">Depuis 60 jours : 1 offre</button></div></section>
        <section class="carte"><button type="button" class="ligne" data-a="prevenir">${ic(prevenu ? "check" : "bell")}<span><b>${prevenu ? "Alerte créée" : "Me prévenir quand une offre arrive"}</b><small>${prevenu ? "Pâtissier à Ebolowa, un message le matin" : "Gratuit, un message le matin"}</small></span></button></section>`;
      bas = `<button type="button" class="b clair pl" data-a="chercher-ailleurs">${ic("globe")}Chercher ailleurs <span class="prix">5 crédits au plus</span></button><p class="pt">Rien trouvé, rien payé.</p>`;
    } else {
      const assez = c.n >= 10;
      pret = `<section class="carte pret"><strong>${c.n}</strong><div><h3>offres de ${c.metier.toLowerCase()} prêtes</h3>${assez ? "" : `<p class="pt">Vous pourrez ensuite en chercher d’autres ailleurs.</p>`}</div></section>
        ${assez ? `<section class="carte"><h3>Combien d’offres ?</h3><div class="nb">${[[10, "10 offres"], [c.n, `Les ${c.n} offres`]].map(([n, t]) => `<button type="button" aria-pressed="${choix === n}" data-a="nombre" data-n="${n}"><b>${t}</b><span class="prix">${pl(prix(n), "crédit")}</span></button>`).join("")}</div></section>` : ""}`;
      bas = assez
        ? `<button type="button" class="b pl" data-a="voir">${ic("search")}Voir ${choix === 10 ? "10" : "les " + choix} offres <span class="prix">${pl(prix(choix), "crédit")}</span></button>`
        : `<button type="button" class="b pl" data-a="voir">${ic("search")}Voir les ${c.n} offres <span class="prix">${pl(prix(c.n), "crédit")}</span></button>`;
    }
    page("Trouver des offres", haut + pret, bas);
  };
  const offre = ([t, e, v, q, n, r]) => `<button type="button" class="carte offre entre" data-a="rien"><b>${t}</b><span class="pt">${e}, ${v}. ${q === "Date non précisée" ? q : ("Publiée " + q).replaceAll(" ", "\u00a0")}</span>${tri ? `<span class="pq" style="display:block">${r}</span>` : ""}</button>`;
  const resultats = () => {
    const c = cas(), base = (OFFRES[ecran] || OFFRES.assez).slice(0, choix);
    const l = suite === "fini" ? [...base, ...OFFRES.plus] : base;
    const corps = [];
    if (rate) corps.push(`<div class="dit att entre"><h3>Le tri selon votre CV n’a pas marché</h3><p style="margin:4px 0 10px">Vos offres sont là, rangées par date.</p><button type="button" class="b clair" data-a="retrier">${ic("refresh-cw")}Réessayer, gratuit</button></div>`);
    else if (!tri) corps.push(polo("On compare avec votre CV", "Quelques secondes. Vous pouvez déjà lire les offres."));
    if (suite === "fini") corps.push(`<p class="dit entre">3 offres de plus. En tout 7 offres pour 4 crédits : 1 crédit vous est rendu.</p>`);
    const liste = tri ? ["a", "b", "c"].map((n) => [n, l.filter((o) => o[4] === n)]).filter(([, x]) => x.length).map(([n, x]) => `<h3>${LEVEL[n]}</h3>${x.map(offre).join("")}`).join("") : `<h3>Les plus récentes d’abord</h3>${l.map(offre).join("")}`;
    corps.push(`<section class="liste">${liste}</section>`);
    if (ecran === "peu" && tri && !suite) corps.push(`<section class="carte entre"><h3>Il en manque pour arriver à 10</h3><p class="pt" style="margin:4px 0 10px">On peut en chercher 6 autres sur d’autres sites. Ce qui n’est pas trouvé est rendu.</p><button type="button" class="b" data-a="plus">${ic("globe")}Chercher ailleurs <span class="prix">3 crédits au plus</span></button></section>`);
    if (suite === "cours") corps.push(polo("On cherche 6 autres offres", "Une minute au plus. Vous pouvez quitter cet écran."));
    page(`${pl(l.length, "offre")} de ${c.metier.toLowerCase()}`, corps.join(""), "", { etroit: false, retour: "form" });
  };
  const trier = () => { rate = false; tri = false; dessiner(); plusTard(() => { tri = true; dessiner(); }, 2400); };
  const matin = () => page("Votre alerte", `<p class="pt">Caissière à Douala, ce matin</p><section class="liste"><h3>3 offres offertes</h3>${OFFRES.assez.filter((o) => o[2] === "Douala").slice(0, 3).map((o) => offre([...o.slice(0, 3), "cette nuit", o[4], o[5]])).join("")}</section>
    <section class="carte pret"><strong>6</strong><div><h3>autres offres vous attendent</h3><p class="pt">Demain, 3 nouvelles offres seront de nouveau gratuites.</p></div></section>`,
    `<button type="button" class="b pl" data-a="rien">${ic("search")}Voir les 6 offres <span class="prix">3 crédits</span></button>`);

  /* Administration */
  const etat = (t, c) => `<span class="etat ${c}">${t}</span>`;
  const pays = () => page("Sources d’offres", `${importe ? `<p class="dit entre">Gabon : 57 sites ajoutés, 1 en double, 1 sans adresse. Tous sont à contrôler.</p>` : ""}<section class="kpi">${[["1 690", "annonces ouvertes"], ["184", "nouvelles cette nuit"], ["4 100", "FCFA d’IA ce mois"], ["1", "site en panne"]].map(([a, b]) => `<div class="carte"><strong>${a}</strong><span class="pt">${b}</span></div>`).join("")}</section>
    <section class="carte"><h3>Budget gratuit d’Apify</h3><div class="jauge"><i style="width:64%"></i></div><p class="pt">Reste 3,20 $ sur 5. Il se renouvelle le 18 janvier. Rien ne sera facturé.</p></section>
    <section class="carte">${PAYS.map((p) => (importe && p[0] === "Gabon" ? ["Gabon", "En préparation", "0 site actif sur 57", "Aucune annonce", "att"] : p)).map(([n, e, s, a, c], i) => `<button type="button" class="ligne" data-a="${i ? "rien" : "sites"}">${ic("globe")}<span><b>${n}</b><small>${s}, ${a.toLowerCase().replace("apify", "Apify")}</small></span>${etat(e, c)}</button>`).join("")}</section>`,
    `<button type="button" class="b pl" data-a="importer" ${importe ? "disabled" : ""}>${ic("upload")}Importer la liste du Gabon</button><p class="pt">Excel ou JSON, un pays à la fois.</p>`, { admin: true, etroit: false });
  const sites = () => {
    const F = [["Tous", 100], ["Actif", 14], ["À contrôler", 80], ["En panne", 1], ["Écarté", 5]];
    const l = SITES.filter((s) => filtre === "Tous" || s[2] === filtre);
    page("Sites du Cameroun", `<div class="filtres">${F.map(([f, n]) => `<button type="button" class="puce" aria-pressed="${filtre === f}" data-a="filtre" data-f="${f}">${f} ${n}</button>`).join("")}</div>
      <section class="carte">${l.map((s) => `<button type="button" class="ligne" data-a="${s[0] === "KamerJob" ? "controler" : "rien"}">${ic({ ok: "check", ko: "triangle-exclamation-point", non: "ban", att: "clock" }[s[4]])}<span><b>${s[0]}</b><small>${s[1]}. ${s[3]}</small></span>${etat(s[2], s[4])}</button>`).join("")}</section>
      <p class="pt">Exemple : ${l.length} ligne${l.length > 1 ? "s" : ""} montrée${l.length > 1 ? "s" : ""}.</p>`, "", { admin: true, etroit: false, retour: "pays" });
  };
  const controle = () => {
    const pas = (fait, titre, corps) => `<section class="carte pas"><span class="${fait ? "ok" : "non"}">${ic(fait ? "check" : "clock")}</span><div><h3>${titre}</h3>${corps}</div></section>`;
    const manque = [essai < 2 && "essayer la lecture", !lu && "lire les conditions"].filter(Boolean);
    page("KamerJob", [
      actif ? `<p class="dit entre">KamerJob est actif. Première lecture cette nuit.</p>` : raison ? `<p class="dit att entre">KamerJob est écarté : ${raison.toLowerCase()}. Il ne sera pas lu.</p>` : "",
      pas(true, "Adresse des offres", `<input class="ch" id="adresse" aria-label="Adresse des offres" value="${adresse}"><p class="pt">Lecture : page web, sans navigateur.</p>`),
      pas(true, "Le site accepte les robots", `<p class="pt">Vérifié à l’instant dans son fichier robots.txt. On attend 5 secondes entre deux pages.</p>`),
      pas(lu, "Conditions d’utilisation", `<button type="button" class="b clair" data-a="rien">${ic("external-link")}Ouvrir les conditions</button><label class="case"><input type="checkbox" id="lu" ${lu ? "checked" : ""}><span>Je les ai lues : rien n’interdit la lecture automatique ni n’oblige à montrer le lien.</span></label>`),
      pas(essai === 2, "Essai de lecture", essai === 0 ? `<p class="pt">Lit 5 annonces au plus, environ 4 FCFA. Rien n’est donné aux candidats.</p><button type="button" class="b" data-a="essayer">${ic("play")}Essayer</button>`
        : essai === 1 ? `<div class="polo"><img src="mascotte.svg" alt=""><p>On lit une page de KamerJob</p></div>`
        : `<p class="pt">24 annonces trouvées, 3 lues pour l’essai (2 FCFA).</p>${LUES.map((o) => `<dl class="lue">${Object.entries(o).map(([k, v]) => `<dt>${k}</dt><dd class="${v ? "" : "vide"}">${v || "non écrit"}</dd>`).join("")}</dl>`).join("")}`),
    ].join(""), raison ? `<button type="button" class="b clair pl" data-a="reprendre">Remettre à contrôler</button><p class="pt">Seulement avec un accord écrit du site.</p>` : actif ? `<button type="button" class="b clair pl" data-a="arreter">${ic("power")}Arrêter la lecture</button>`
      : `<button type="button" class="b pl" data-a="activer" ${manque.length ? "disabled" : ""}>${ic("power")}Activer ce site</button><p class="pt">${manque.length ? "Il reste à " + manque.join(" et à ") + "." : "Il sera lu chaque nuit."}</p>${ecarter ? `<h3>Pourquoi l’écarter ?</h3><div class="puces" style="margin:0">${["Les conditions l’interdisent", "Le lien doit être montré", "Annonces trop anciennes"].map((t) => `<button type="button" class="puce" data-a="raison">${t}</button>`).join("")}</div>` : `<button type="button" class="b clair pl" data-a="ecarter">${ic("ban")}Écarter ce site</button>`}`, { admin: true, retour: "sites" });
  };
  const nuit = () => {
    const som = (t, l) => `<section class="carte"><h3>${t}</h3>${l.map(([a, b]) => `<div class="som"><span>${a}</span><b>${b}</b></div>`).join("")}</section>`;
    page("Rapport", `<section class="carte"><h3>Site d’exemple ne répond plus</h3><p class="pt" style="margin:4px 0 10px">Trois nuits de suite. Il n’est plus lu. Après 7 nuits, ses annonces ne seront plus proposées.</p><div class="puces"><button type="button" class="puce" data-a="rien">Arrêter ce site</button></div></section>`
      + `<div class="liste">${som("Cette nuit, de 0 h à 1 h 10", [["Sites lus", "26 sur 27"], ["Annonces nouvelles", "184"], ["Doublons écartés", "41"], ["Annonces périmées retirées", "96"], ["Annonces qui demandent de l’argent", "3 refusées"], ["IA, plafond 210 FCFA", "129 FCFA"]])}`
      + `${som("Décembre", [["Recherches", "214"], ["Notre base seule", "119"], ["Notre base, puis Apify", "34"], ["Apify seul, autres pays", "52"], ["Sans résultat, tout rendu", "9"], ["IA payée", "4 100 FCFA"], ["Apify, offre gratuite", "1,80 $ sur 5"], ["Crédits achetés, dépensés ici", "256"], ["Crédits offerts, dépensés ici", "640"]])}</div>`, "", { admin: true, etroit: false, retour: "pays" });
  };

  const dessiner = () => {
    if (ecran === "admin-pays") pays();
    else if (ecran === "admin-sources") sites();
    else if (ecran === "admin-controle") controle();
    else if (ecran === "admin-nuit") nuit();
    else if (ecran === "matin") matin();
    else if (etape === "form") formulaire();
    else resultats();
  };
  const ouvrir = (id) => {
    minuteries.splice(0).forEach(clearTimeout);
    ecran = CAS[id] || ADMIN[id] ? id : "assez";
    etape = "form"; choix = 10; tri = false; suite = null; essai = 0; lu = false; actif = false; prevenu = false; raison = ""; ecarter = false; importe = false; adresse = "https://www.kamerjob.com/offres"; filtre = "Tous"; app.dataset.titre = "";
    rate = ecran === "panne"; if (rate) etape = "res";
    const n = CAS[ecran] || ADMIN[ecran];
    $("#nt").textContent = n.titre; $("#nx").textContent = n.texte;
    $("#nl").innerHTML = n.points.map((p) => `<li>${p}</li>`).join("");
    document.querySelectorAll("nav a").forEach((a) => (a.hash === "#" + ecran ? a.setAttribute("aria-current", "page") : a.removeAttribute("aria-current")));
    dessiner();
  };
  const aller = (id) => { if (location.hash === "#" + id) ouvrir(id); else location.hash = id; };
  const gestes = {
    refaire: () => ouvrir(ecran), form: () => { minuteries.splice(0).forEach(clearTimeout); etape = "form"; suite = null; dessiner(); },
    nombre: (b) => { choix = +b.dataset.n; dessiner(); },
    voir: () => { etape = "res"; trier(); }, retrier: trier,
    plus: () => { suite = "cours"; dessiner(); $(".corps", app).scrollTop = 9999; plusTard(() => { suite = "fini"; dessiner(); $(".corps", app).scrollTop = 0; }, 2800); },
    importer: () => { importe = true; dessiner(); $(".corps", app).scrollTop = 0; },
    ecarter: () => { ecarter = true; dessiner(); }, raison: (b) => { raison = b.textContent; ecarter = false; dessiner(); $(".corps", app).scrollTop = 0; }, reprendre: () => { raison = ""; lu = false; essai = 0; dessiner(); },
    "chercher-ailleurs": () => { page("Trouver des offres", polo("On cherche ailleurs", "Une minute au plus. Vous pouvez quitter cet écran.")); plusTard(() => page("Trouver des offres", `<p class="dit att entre">Rien trouvé ailleurs non plus. Vos 5 crédits sont rendus.</p><section class="carte"><button type="button" class="ligne" data-a="prevenir">${ic("bell")}<span><b>Me prévenir quand une offre arrive</b><small>Gratuit, un message le matin</small></span></button></section>`, `<button type="button" class="b pl" data-a="refaire">Changer de recherche</button>`), 2600); },
    toutes: () => aller("assez"), ouvert: () => aller("assez"), prevenir: () => { prevenu = !prevenu; etape = "form"; dessiner(); },
    pays: () => aller("admin-pays"), sites: () => aller("admin-sources"), controler: () => aller("admin-controle"),
    filtre: (b) => { filtre = b.dataset.f; dessiner(); },
    essayer: () => { essai = 1; dessiner(); plusTard(() => { essai = 2; dessiner(); }, 1800); },
    activer: () => { actif = true; dessiner(); $(".corps", app).scrollTop = 0; }, arreter: () => { actif = false; dessiner(); },
  };
  app.addEventListener("click", (e) => { const b = e.target.closest("[data-a]"); if (b && !b.disabled) gestes[b.dataset.a]?.(b); });
  app.addEventListener("change", (e) => { if (e.target.id === "lu") { lu = e.target.checked; dessiner(); $("#lu").focus(); } });
  app.addEventListener("input", (e) => { if (e.target.id !== "adresse") return; adresse = e.target.value; if (!essai && !actif) return; const ou = e.target.selectionStart; essai = 0; actif = false; dessiner(); $("#adresse").focus(); $("#adresse").setSelectionRange(ou, ou); });
  $("#refaire").addEventListener("click", () => ouvrir(ecran));
  const taille = (d) => { cadre.className = d; document.querySelectorAll("#taille button").forEach((b) => b.setAttribute("aria-pressed", b.dataset.d === d)); };
  $("#taille").addEventListener("click", (e) => { const b = e.target.closest("button"); if (b) taille(b.dataset.d); });
  const liens = (o) => Object.entries(o).map(([k, v]) => `<a href="#${k}">${v.nom}</a>`).join("");
  $("#nc").innerHTML = liens(CAS); $("#na").innerHTML = liens(ADMIN);
  taille("tel");
  addEventListener("hashchange", () => ouvrir(location.hash.slice(1)));
  ouvrir(location.hash.slice(1));
}
