export interface TrySourceCommand {
  sourceId: string;
  /** Gardée tant que la demande n'a pas abouti : un renvoi ne lit pas le site deux fois. */
  idempotencyKey: string;
}
