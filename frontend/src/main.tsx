import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { Provider } from "react-redux";
import { PersistGate } from "redux-persist/integration/react";
import { registerSW } from "virtual:pwa-register";

import { LanguageProvider } from "@/app/providers/LanguageProvider";
import { loadInitialLanguage } from "@/app/providers/languageStorage";
import { ThemeProvider } from "@/app/providers/ThemeProvider";
import { persistor, store } from "@/app/store/create-store";

import { AppLoader } from "@/components/feedback/Loaders";

import App from "./App";
import "./index.css";

// PWA : le service worker se met à jour tout seul (registerType: autoUpdate).
registerSW({ immediate: true });

// Les textes d'abord : le visuel de `index.html` reste affiché, sans écran blanc.
loadInitialLanguage()
  .then((language) => {
    createRoot(document.getElementById("root")!).render(
      <StrictMode>
        <ThemeProvider>
          <LanguageProvider initial={language}>
            <Provider store={store}>
              <PersistGate loading={<AppLoader />} persistor={persistor}>
                <App appStore={store} />
              </PersistGate>
            </Provider>
          </LanguageProvider>
        </ThemeProvider>
      </StrictMode>,
    );
  })
  // Aucun texte téléchargeable : on réessaie, le visuel reste à l'écran.
  .catch(() => window.setTimeout(() => window.location.reload(), 5000));
