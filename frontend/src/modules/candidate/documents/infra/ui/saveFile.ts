/** Enregistre le fichier sur l'appareil par un lien temporaire. */
export const saveFile = (url: string, name: string): void => {
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
};

/** Libère le fichier une fois le téléchargement parti. */
export const releaseFile = (url: string): void => {
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
};
