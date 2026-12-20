using HarmonyLib;
using static Ovoni.Mods.PiTweak.PiOptions;
using Work = NuclearResearchCenterWorkable;
using Station = NuclearResearchCenter;

namespace Ovoni.Mods.PiTweak
{
    // Materials Study Terminals use radbolts and their own state machine.
    [HarmonyPatch]
    internal static class ParticleResearch
    {
        private delegate bool Tick(Work target, WorkerBase worker, float dt);

        [HarmonyPostfix, HarmonyPatch(typeof(Station.States), nameof(Station.States.InitializeStates))]
        private static void States(Station.States __instance)
        {
            if (Active.ResearchFree)
                __instance.requirements.highEnergyParticlesNeeded.GoTo(__instance.requirements.noResearchSelected);
            if (!Active.ResearchAuto) return;

            var advance = AccessTools.MethodDelegate<Tick>(AccessTools.Method(typeof(Work), "OnWorkTick"));
            __instance.ready.idle.GoTo(__instance.ready.working);
            __instance.ready.working.Update((Station.StatesInstance smi, float dt) =>
            {
                var work = smi.GetComponent<Work>();
                if (work != null && Research.Instance.GetActiveResearch() != null)
                    advance(work, null, dt);
            }, UpdateRate.SIM_1000ms);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Station.StatesInstance), nameof(Station.StatesInstance.CreateChore))]
        private static bool Create() => !Active.ResearchAuto;

        [HarmonyPrefix, HarmonyPatch(typeof(Station.StatesInstance), nameof(Station.StatesInstance.DestroyChore))]
        private static bool Destroy() => !Active.ResearchAuto;

        [HarmonyPrefix, HarmonyPatch(typeof(Work), "OnWorkTick")]
        private static bool Free(Station ___nrc, float dt, ref float ___pointsProduced, ref bool __result)
        {
            if (!Active.ResearchFree) return true;
            var research = Research.Instance;
            var tech = research.GetActiveResearch();
            __result = tech == null || tech.PercentageCompleteResearchType(___nrc.researchTypeID) >= 1f;
            if (__result) return false;
            ___pointsProduced += dt / ___nrc.timePerPoint;
            if (___pointsProduced >= 1f)
            {
                int points = (int)___pointsProduced;
                ___pointsProduced -= points;
                research.AddResearchPoints(___nrc.researchTypeID, points);
                __result = research.GetActiveResearch() != tech ||
                    tech.PercentageCompleteResearchType(___nrc.researchTypeID) >= 1f;
            }
            return false;
        }
    }
}
