/** Les grandes villes d'un pays, par population ; la liste peut être vide. */
export interface CitiesReadGateway {
  listCities(countryCode: string, signal?: AbortSignal): Promise<string[]>;
}
