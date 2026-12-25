// UC-104 : chargé par le service worker (workbox.importScripts, vite.config.ts).
// La notification arrive vide : le texte est fixe, sans donnée personnelle (R3).
const TEXTS = {
  fr: "Nouvelles offres ou date limite proche",
  en: "New job offers or a deadline coming soon",
};

/** La langue laissée par l'application (languageStorage.ts), sinon celle du téléphone. */
async function language() {
  try {
    const saved = await caches.match("/cvia-language");
    const locale = saved ? await saved.text() : self.navigator.language;
    return locale.toLowerCase().startsWith("en") ? "en" : "fr";
  } catch {
    return "fr";
  }
}

self.addEventListener("push", (event) => {
  event.waitUntil(
    language().then((lang) =>
      self.registration.showNotification("CV IA", {
        body: TEXTS[lang],
        lang,
        icon: "/pwa-192x192.png",
        tag: "cvia-daily",
      }),
    ),
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  event.waitUntil(
    self.clients
      .matchAll({ type: "window", includeUncontrolled: true })
      .then((windows) => {
        // Une fenêtre ouverte revient devant, sans perdre une saisie en cours.
        const open =
          windows.find((w) => new URL(w.url).pathname === "/app/alerts") ??
          windows[0];
        return open ? open.focus() : self.clients.openWindow("/app/alerts");
      }),
  );
});
