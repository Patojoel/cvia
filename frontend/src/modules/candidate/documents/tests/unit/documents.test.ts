import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";
import { cvsApi } from "@/modules/candidate/cvs/infra/api/cvsApi";
import { aiJobDestination } from "@/modules/candidate/cvs/models/AiJob";
import { CvsFactory } from "@/modules/candidate/cvs/infra/repo/factory/CvsFactory";
import { FakeCvsReadGateway } from "@/modules/candidate/cvs/tests/unit/FakeCvsReadGateway";

import { documentsApi } from "../../infra/api/documentsApi";
import { DocumentsFactory } from "../../infra/repo/factory/DocumentsFactory";
import { documentsApiRoutes } from "../../infra/repo/api-routes/documents-api-routes";
import { chooseCvPhotoAsync } from "../../usecases/choose-cv-photo/ChooseCvPhotoAsync";
import { downloadMyDataAsync } from "../../usecases/download-my-data/DownloadMyDataAsync";
import { downloadCvDocumentAsync } from "../../usecases/download-cv-document/DownloadCvDocumentAsync";
import { requestPhotoRetouchAsync } from "../../usecases/request-photo-retouch/RequestPhotoRetouchAsync";
import { DEFAULT_CV_STYLE } from "../../models/CvStyle";
import { saveCvLayoutAsync } from "../../usecases/save-cv-layout/SaveCvLayoutAsync";
import { saveCvStyleAsync } from "../../usecases/save-cv-style/SaveCvStyleAsync";
import { uploadCvPhotoAsync } from "../../usecases/upload-cv-photo/UploadCvPhotoAsync";
import { FakeDocumentsReadGateway } from "./FakeDocumentsReadGateway";
import { FakeDocumentsWriteGateway } from "./FakeDocumentsWriteGateway";

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

function setup() {
  const read = new FakeDocumentsReadGateway();
  const write = new FakeDocumentsWriteGateway();
  const cvsRead = new FakeCvsReadGateway();
  const { store, dispatch } = createTestStore({
    candidate: {
      documents: { documentsReadGateway: read, documentsWriteGateway: write },
      cvs: { cvsReadGateway: cvsRead },
    },
  });
  return { store, dispatch, read, write, cvsRead };
}

describe("Photo du CV (UC-040)", () => {
  it("sans photo, la lecture rend « aucune » plutôt qu'une erreur", async () => {
    const { store, dispatch } = setup();
    await dispatch(documentsApi.endpoints.getMyCvPhoto.initiate());
    expect(
      documentsApi.endpoints.getMyCvPhoto.select()(store.getState()).data,
    ).toBeNull();
  });

  it("envoyer une photo relit son état", async () => {
    const { dispatch, read, write } = setup();
    const sub = dispatch(documentsApi.endpoints.getMyCvPhoto.initiate());
    await sub;
    read.photo = {
      uploadedAt: "2026-12-22T10:00:00Z",
      hasRetouch: false,
      usesRetouched: false,
    };

    await dispatch(uploadCvPhotoAsync({ photo: new Blob(["jpeg"]) })).unwrap();
    await settle();

    expect(write.uploads).toHaveLength(1);
    expect(read.calls.photo).toBe(2);
    sub.unsubscribe();
  });
});

describe("Modèle et format (UC-041, UC-045)", () => {
  it("mémoriser le choix relit la mise en page", async () => {
    const { dispatch, read, write } = setup();
    const sub = dispatch(documentsApi.endpoints.getMyCvLayout.initiate());
    await sub;

    await dispatch(
      saveCvLayoutAsync({
        template: "modern",
        format: "canada",
        showPhoto: false,
      }),
    ).unwrap();
    await settle();

    expect(write.layouts).toEqual([
      { template: "modern", format: "canada", showPhoto: false },
    ]);
    expect(read.calls.layout).toBe(2);
    sub.unsubscribe();
  });

  it("un modèle ou un format inconnu de ce front est ignoré", () => {
    const layout = DocumentsFactory.layoutFromApi({
      template: "futuriste",
      format: "mars",
      showPhoto: true,
      templates: ["futuriste", "modern"],
      formats: ["africa_fr", "mars"],
      suggestedFormat: "africa_fr",
      isSaved: true,
    });
    expect(layout.template).toBe("modern");
    expect(layout.format).toBe("africa_fr");
    expect(layout.templates).toEqual(["modern"]);
    expect(layout.formats).toEqual(["africa_fr"]);
  });

  it("l'aperçu et le fichier demandent le modèle, le format, la photo et la langue", () => {
    const options = {
      template: "elegant",
      format: "france",
      showPhoto: true,
      language: "en",
    } as const;
    expect(documentsApiRoutes.myCvPreview(options)).toBe(
      "me/cv/preview?template=elegant&format=france&showPhoto=true&language=en",
    );
    expect(documentsApiRoutes.myCvDocument("docx", options)).toBe(
      "me/cv/document.docx?template=elegant&format=france&showPhoto=true&language=en",
    );
  });
});

describe("Téléchargement (UC-042, UC-043)", () => {
  it("le fichier est demandé avec les réglages choisis, sans rien enregistrer", async () => {
    const { dispatch, write } = setup();
    const file = await dispatch(
      downloadCvDocumentAsync({
        kind: "pdf",
        template: "classic",
        format: "africa_fr",
        showPhoto: true,
        language: "fr",
      }),
    ).unwrap();

    expect(file.url).toBe("blob:pdf");
    expect(write.downloads[0]).toMatchObject({ kind: "pdf", language: "fr" });
    expect(write.layouts).toHaveLength(0);
  });
});

describe("Mes données (UC-107)", () => {
  it("rend le fichier à enregistrer, sans rien envoyer", async () => {
    const { dispatch, write } = setup();

    const file = await dispatch(downloadMyDataAsync()).unwrap();

    expect(file.url).toBe("blob:data");
    expect(write.dataDownloads).toBe(1);
  });
});

describe("Retouche (UC-046)", () => {
  it("la demande part avec sa clé d'idempotence et relit le solde", async () => {
    const { dispatch, write } = setup();
    const response = await dispatch(
      requestPhotoRetouchAsync({ attire: true, idempotencyKey: "key-1" }),
    ).unwrap();

    expect(response.jobId).toBe("job-retouch-1");
    expect(write.retouches).toEqual([
      { attire: true, idempotencyKey: "key-1" },
    ]);
  });

  it("une retouche terminée mène à son résultat et relit la photo", async () => {
    const { dispatch, read, cvsRead } = setup();
    const sub = dispatch(documentsApi.endpoints.getMyCvPhoto.initiate());
    await sub;
    const job = {
      id: "job-retouch-1",
      kind: "photo.retouch",
      status: "succeeded",
      errorCode: null,
    } as const;
    cvsRead.jobs.set(job.id, job);

    await dispatch(cvsApi.endpoints.getMyAiJob.initiate("job-retouch-1"));
    await settle();

    expect(aiJobDestination(job)).toEqual({ to: "photoRetouch" });
    expect(read.calls.photo).toBe(2);
    expect(
      CvsFactory.aiJobFromApi({
        id: "j",
        kind: "photo.retouch",
        status: "failed",
        errorCode: "PHOTO_CHANGED",
      }).kind,
    ).toBe("photo.retouch");
    sub.unsubscribe();
  });

  it("R7 : choisir la retouche relit la photo", async () => {
    const { dispatch, read, write } = setup();
    const sub = dispatch(documentsApi.endpoints.getMyCvPhoto.initiate());
    await sub;

    await dispatch(chooseCvPhotoAsync({ retouched: true })).unwrap();
    await settle();

    expect(write.choices).toEqual([{ retouched: true }]);
    expect(read.calls.photo).toBe(2);
    sub.unsubscribe();
  });
});

describe("Apparence du CV (UC-048)", () => {
  it("mémoriser l'apparence relit l'apparence, donc l'aperçu", async () => {
    const { dispatch, read, write } = setup();
    const sub = dispatch(documentsApi.endpoints.getMyCvStyle.initiate());
    await sub;
    const style = {
      ...DEFAULT_CV_STYLE,
      font: "merriweather",
      accent: "#1E3A8A",
    } as const;

    await dispatch(saveCvStyleAsync(style)).unwrap();
    await settle();

    expect(write.styles).toEqual([style]);
    expect(read.calls.style).toBe(2);
    sub.unsubscribe();
  });

  it("une valeur inconnue de ce front reprend le réglage des modèles", () => {
    const style = DocumentsFactory.styleFromApi({
      font: "comic-sans",
      textSize: "huge",
      spacing: "airy",
      photoShape: "round",
      accent: "#1e3a8a",
      textColor: "rouge",
      background: null,
      isSaved: true,
    });
    expect(style).toEqual({
      ...DEFAULT_CV_STYLE,
      spacing: "airy",
      photoShape: "round",
      accent: "#1E3A8A",
    });
  });
});
