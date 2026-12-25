import type { AdminDependencies } from "@/modules/admin/config/AdminDependencies";
import type { AuthDependencies } from "@/modules/auth/config/AuthDependencies";
import type { CandidateDependencies } from "@/modules/candidate/config/CandidateDependencies";
import type { PublicDependencies } from "@/modules/public/config/PublicDependencies";
import type { SystemDependencies } from "@/modules/system/config/SystemDependencies";

/**
 * Tous les gateways de l'application, injectés dans les thunks et les lectures
 * RTK Query par `extraArgument`. Un espace ou un module = une clé.
 */
export interface AppDependencies {
  admin: AdminDependencies;
  auth: AuthDependencies;
  candidate: CandidateDependencies;
  public: PublicDependencies;
  system: SystemDependencies;
}
