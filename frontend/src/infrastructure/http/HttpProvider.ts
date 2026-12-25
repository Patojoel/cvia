import { API_BASE_URL } from "@/app/config/env";
import InternalServerException from "@/shared/exceptions/InternalServerException";
import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";

import { interceptHttpException } from "./interceptHttpException";
import { isAuthRoute, isPublicRoute, refreshSession } from "./sessionRefresh";

export interface HttpProviderUrlOptions {
  url: string;
  signal?: AbortSignal;
}

export interface HttpProviderBodyOptions<TCommand extends object = object> {
  url: string;
  command: TCommand;
  signal?: AbortSignal;
  /**
   * Obligatoire sur toute requête qui débite des crédits ou crée un paiement
   * (CLAUDE.md, réseau instable) : un renvoi après coupure ne débite pas deux fois.
   * Réutiliser l'id de la commande, généré à l'ouverture du formulaire.
   */
  idempotencyKey?: string;
}

export interface HttpProviderFileOptions {
  url: string;
  data: FormData;
  signal?: AbortSignal;
  idempotencyKey?: string;
}

type HttpMethod = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

const CSRF_HEADER = "X-CvIa-Request";

/**
 * Base des gateways HTTP (`infra/repo/read|write/Http*Gateway.ts`).
 * Les URL relatives partent de `VITE_API_BASE_URL` (préfixe `/api/v1` compris).
 */
export abstract class HttpProvider {
  public async getWithResult<TResponse>({
    url,
    signal,
  }: HttpProviderUrlOptions): Promise<TResponse> {
    const response = await this.send("GET", url, { signal });

    return this.parseJson<TResponse>(response);
  }

  /** Réponse texte (ex. `/health`, qui ne renvoie pas de JSON). */
  public async getTextWithResult({
    url,
    signal,
  }: HttpProviderUrlOptions): Promise<string> {
    const response = await this.send("GET", url, {
      signal,
      accept: "text/plain",
    });

    return response.text();
  }

  public async postWithResult<TResponse, TCommand extends object = object>(
    options: HttpProviderBodyOptions<TCommand>,
  ): Promise<TResponse> {
    return this.sendJson<TResponse, TCommand>("POST", options);
  }

  public async putWithResult<TResponse, TCommand extends object = object>(
    options: HttpProviderBodyOptions<TCommand>,
  ): Promise<TResponse> {
    return this.sendJson<TResponse, TCommand>("PUT", options);
  }

  public async patchWithResult<TResponse, TCommand extends object = object>(
    options: HttpProviderBodyOptions<TCommand>,
  ): Promise<TResponse> {
    return this.sendJson<TResponse, TCommand>("PATCH", options);
  }

  public async deleteWithResult({
    url,
    signal,
  }: HttpProviderUrlOptions): Promise<void> {
    const response = await this.send("DELETE", url, { signal });

    await response.body?.cancel();
  }

  public async postFileWithResult<TResponse>({
    url,
    data,
    signal,
    idempotencyKey,
  }: HttpProviderFileOptions): Promise<TResponse> {
    const response = await this.send("POST", url, {
      body: data,
      signal,
      idempotencyKey,
    });

    return this.parseJson<TResponse>(response);
  }

  /** Remplace un fichier (ex. la photo du CV) : formulaire multipart en PUT. */
  public async putFileWithResult<TResponse>({
    url,
    data,
    signal,
  }: HttpProviderFileOptions): Promise<TResponse> {
    const response = await this.send("PUT", url, { body: data, signal });

    return this.parseJson<TResponse>(response);
  }

  public async download(url: string, signal?: AbortSignal): Promise<Blob> {
    const response = await this.send("GET", url, { signal, accept: "*/*" });

    return response.blob();
  }

  private async sendJson<TResponse, TCommand extends object>(
    method: HttpMethod,
    { url, command, signal, idempotencyKey }: HttpProviderBodyOptions<TCommand>,
  ): Promise<TResponse> {
    const response = await this.send(method, url, {
      body: JSON.stringify(command),
      contentType: "application/json",
      signal,
      idempotencyKey,
    });

    return this.parseJson<TResponse>(response);
  }

  private async send(
    method: HttpMethod,
    url: string,
    options: {
      body?: BodyInit;
      contentType?: string;
      accept?: string;
      signal?: AbortSignal;
      idempotencyKey?: string;
    } = {},
  ): Promise<Response> {
    const headers = new Headers({
      Accept: options.accept ?? "application/json",
    });

    if (options.contentType) {
      headers.set("Content-Type", options.contentType);
    }

    if (options.idempotencyKey) {
      headers.set("Idempotency-Key", options.idempotencyKey);
    }

    // Défense CSRF de l'API : toute écriture porte cet en-tête, qu'un formulaire
    // d'un autre site ne peut pas ajouter. Les cookies de session sont HttpOnly :
    // le front ne les lit jamais, le navigateur les envoie (même origine).
    if (method !== "GET") {
      headers.set(CSRF_HEADER, "1");
    }

    const call = async (): Promise<Response> => {
      try {
        return await fetch(this.resolveUrl(url), {
          method,
          headers,
          body: options.body,
          signal: options.signal,
          credentials: isPublicRoute(url) ? "omit" : "same-origin",
        });
      } catch (error: unknown) {
        if (error instanceof DOMException && error.name === "AbortError") {
          throw error;
        }

        throw new InternetErrorException();
      }
    };

    let response = await call();

    // Accès court échu (15 min) : on renouvelle la session une fois, puis on
    // rejoue la requête. Sans session valide, le 401 remonte (écran de connexion).
    if (
      response.status === 401 &&
      !isAuthRoute(url) &&
      !isPublicRoute(url) &&
      (await refreshSession())
    ) {
      response = await call();
    }

    await interceptHttpException(response);

    return response;
  }

  private async parseJson<TResponse>(response: Response): Promise<TResponse> {
    if (response.status === 204 || response.status === 205) {
      return undefined as TResponse;
    }

    try {
      return (await response.json()) as TResponse;
    } catch {
      throw new InternalServerException("Invalid JSON response");
    }
  }

  private resolveUrl(url: string): string {
    if (/^https?:\/\//i.test(url)) {
      return url;
    }

    return `${API_BASE_URL.replace(/\/+$/, "")}/${url.replace(/^\/+/, "")}`;
  }
}
