using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using PipeSystem;
using RimWorld;
using Verse;

namespace NutrientPasteSoup
{
    [StaticConstructorOnStartup]
    internal static class Bootstrap
    {
        static Bootstrap()
        {
            try
            {
                var harmony = new Harmony("Firemogle.NutrientPasteSoup");
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                Log.Message("[Nutrient Paste Soup] Bootstrap loaded; Harmony PatchAll completed.");

                LogPatchStatus(AccessTools.Method(typeof(Bill_Production), nameof(Bill_Production.ShouldDoNow)), "Bill_Production.ShouldDoNow");
                LogPatchStatus(AccessTools.Method(typeof(WorkGiver_DoBill), "TryFindBestBillIngredients"), "WorkGiver_DoBill.TryFindBestBillIngredients");
                LogPatchStatus(AccessTools.Method(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts)), "GenRecipe.MakeRecipeProducts");
            }
            catch (System.Exception exception)
            {
                Log.Error("[Nutrient Paste Soup] Bootstrap or Harmony patching failed: " + exception);
            }
        }

        private static void LogPatchStatus(MethodBase target, string label)
        {
            if (target == null)
            {
                Log.Error("[Nutrient Paste Soup] Patch target not found: " + label);
                return;
            }

            var info = Harmony.GetPatchInfo(target);
            int count = info == null ? 0 : info.Prefixes.Count + info.Postfixes.Count + info.Transpilers.Count + info.Finalizers.Count;
            Log.Message("[Nutrient Paste Soup] Patch status " + label + ": " + count + " Harmony patch(es) registered.");
        }
    }

    internal static class SoupRecipeUtility
    {
        private static readonly HashSet<string> DiagnosticMessages = new HashSet<string>();

        internal static void LogOnce(string key, string message)
        {
            lock (DiagnosticMessages)
            {
                if (DiagnosticMessages.Add(key))
                    Log.Message("[Nutrient Paste Soup] " + message);
            }
        }

        internal static bool TryGetRequiredPaste(RecipeDef recipe, out float amount)
        {
            amount = 0f;
            if (recipe == null) return false;
            switch (recipe.defName)
            {
                case "NPS_PrepareSimpleSoup": amount = 8f; return true;
                case "NPS_PrepareFineSoup": amount = 12f; return true;
                case "NPS_PrepareLavishSoup": amount = 15f; return true;
                case "NPS_PrepareGourmetSoup": amount = 20f; return true;
                default: return false;
            }
        }

        internal static PipeNet GetPipeNet(IBillGiver billGiver)
        {
            Thing thing = billGiver as Thing;
            return thing?.TryGetComp<CompResource>()?.PipeNet;
        }

        internal static List<ThingDef> GetNetworkIngredientDefs(PipeNet net)
        {
            var result = new List<ThingDef>();
            if (net == null) return result;
            for (int i = 0; i < net.storages.Count; i++)
            {
                Thing parent = net.storages[i].parent;
                CompIngredients comp = parent?.TryGetComp<CompIngredients>();
                if (comp == null) continue;
                for (int j = 0; j < comp.ingredients.Count; j++)
                {
                    ThingDef ingredient = comp.ingredients[j];
                    if (ingredient != null && !result.Contains(ingredient)) result.Add(ingredient);
                }
            }
            return result;
        }

        internal static IEnumerable<Thing> AddNetworkIngredients(IEnumerable<Thing> products, List<ThingDef> ingredientDefs)
        {
            foreach (Thing product in products)
            {
                CompIngredients productIngredients = product?.TryGetComp<CompIngredients>();
                if (productIngredients != null)
                    for (int i = 0; i < ingredientDefs.Count; i++)
                        productIngredients.RegisterIngredient(ingredientDefs[i]);
                yield return product;
            }
        }
    }

    [HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.ShouldDoNow))]
    internal static class Patch_Bill_ShouldDoNow
    {
        private static void Postfix(Bill_Production __instance, ref bool __result)
        {
            if (!SoupRecipeUtility.TryGetRequiredPaste(__instance.recipe, out float required)) return;

            PipeNet net = SoupRecipeUtility.GetPipeNet(__instance.billStack?.billGiver);
            bool canRun = net != null && net.Stored >= required;
            SoupRecipeUtility.LogOnce(
                "bill:" + __instance.recipe.defName,
                __instance.recipe.defName + " bill eligibility override reached; pipe network " +
                (net == null ? "not found" : "contains " + net.Stored + " paste; requires " + required) +
                "; eligible=" + canRun + ".");
            // Preserve RimWorld's repeat-mode, remaining-count, target-count,
            // pause and suspension decisions. The pipe network is an additional
            // requirement, not a reason to reactivate a completed or paused bill.
            __result = __result && canRun;
        }
    }


    [HarmonyPatch(typeof(WorkGiver_DoBill), "TryFindBestBillIngredients")]
    internal static class Patch_WorkGiver_DoBill_TryFindBestBillIngredients
    {
        // Pipe-fed recipes have no physical nutrient-paste ingredient. Bypass
        // the vanilla ingredient search for those bills, but only when their
        // connected VNPE network can currently supply the required amount.
        private static bool Prefix(
            ref bool __result,
            Bill bill,
            Pawn pawn,
            Thing billGiver,
            List<ThingCount> chosen,
            List<IngredientCount> missingIngredients)
        {
            if (bill?.recipe == null || pawn == null || billGiver == null) return true;

            switch (bill.recipe.defName)
            {
                case "NPS_PrepareSimpleSoup":
                case "NPS_PrepareFineSoup":
                case "NPS_PrepareLavishSoup":
                    break;
                default:
                    return true;
            }

            PipeNet net = SoupRecipeUtility.GetPipeNet(billGiver as IBillGiver);
            if (net == null || !SoupRecipeUtility.TryGetRequiredPaste(bill.recipe, out float required) || net.Stored < required)
            {
                SoupRecipeUtility.LogOnce(
                    "ingredients:" + bill.recipe.defName,
                    bill.recipe.defName + " ingredient-selection bypass reached but pipe network is missing or has insufficient paste.");
                __result = false;
                return false;
            }

            SoupRecipeUtility.LogOnce(
                "ingredients:" + bill.recipe.defName,
                bill.recipe.defName + " ingredient-selection bypass reached; network contains " + net.Stored + " paste.");
            chosen?.Clear();
            missingIngredients?.Clear();
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
    internal static class Patch_GenRecipe_MakeRecipeProducts
    {
        private static bool Prefix(
            RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, Thing dominantIngredient,
            IBillGiver billGiver, ref IEnumerable<Thing> __result, out List<ThingDef> __state)
        {
            __state = null;
            if (!SoupRecipeUtility.TryGetRequiredPaste(recipeDef, out float required)) return true;

            SoupRecipeUtility.LogOnce("products:" + recipeDef.defName, recipeDef.defName + " product-generation patch reached.");
            PipeNet net = SoupRecipeUtility.GetPipeNet(billGiver);
            if (net == null || net.Stored < required)
            {
                Log.Warning("[Nutrient Paste Soup] The VNPE pipe network no longer has enough paste to finish " + recipeDef.defName + ".");
                __result = Enumerable.Empty<Thing>();
                return false;
            }

            // Match VNPE's tap behavior: draw first, then collect provenance from
            // the network's ingredient-registering storage comps.
            net.DrawAmongStorage(required, net.storages);
            __state = SoupRecipeUtility.GetNetworkIngredientDefs(net);
            return true;
        }

        private static void Postfix(ref IEnumerable<Thing> __result, List<ThingDef> __state)
        {
            if (__state != null && __state.Count > 0 && __result != null)
                __result = SoupRecipeUtility.AddNetworkIngredients(__result, __state);
        }
    }
}