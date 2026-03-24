using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Adoption
{
    [HarmonyPatch(typeof(FloatMenuMakerMap), "AddHumanlikeOrders")]
    public static class Patch_PawnFloatMenu
    {
        public static void Postfix(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
        {
            // pawn = the selected colonist (potential adopter)
            if (pawn == null || !pawn.IsColonistPlayerControlled)
                return;

            // Find what was clicked
            IntVec3 cell = IntVec3.FromVector3(clickPos);
            List<Thing> things = cell.GetThingList(pawn.Map);

            foreach (Thing thing in things)
            {
                if (!(thing is Pawn target))
                    continue;
                if (target == pawn)
                    continue;
                if (!target.DevelopmentalStage.Juvenile())
                    continue;
                if (target.Faction != Faction.OfPlayer)
                    continue;

                string failReason;
                bool canAdopt = AdoptionUtility.CanAdopt(pawn, target, out failReason);
                bool isStep = AdoptionUtility.IsStepParentScenario(pawn, target);

                string label = isStep
                    ? "Become step-parent of " + target.Name.ToStringShort
                    : "Adopt " + target.Name.ToStringShort;

                if (canAdopt)
                {
                    Pawn capturedTarget = target;
                    opts.Add(new FloatMenuOption(label, delegate
                    {
                        AdoptionUtility.DoAdoption(pawn, capturedTarget);
                    }));
                }
                else if (failReason != null)
                {
                    opts.Add(new FloatMenuOption(label + " (" + failReason + ")", null));
                }
            }
        }
    }
}
