using System.Linq;
using RimWorld;
using Verse;

namespace Adoption
{
    public static class AdoptionUtility
    {
        // Opinion thresholds
        private const int MinOpinionForAdoption = 20;
        private const int MinOpinionForYoungChild = 0; // Young children are easier
        private const int YoungChildAge = 5;
        private const int MinDaysInColony = 30;

        public static bool CanAdopt(Pawn adopter, Pawn child, out string reason)
        {
            reason = null;

            // Basic checks
            if (adopter == null || child == null)
            {
                reason = "Invalid pawns";
                return false;
            }

            if (!adopter.RaceProps.Humanlike || !child.RaceProps.Humanlike)
            {
                reason = "Not humanlike";
                return false;
            }

            if (!adopter.ageTracker.Adult)
            {
                reason = adopter.Name.ToStringShort + " is not an adult";
                return false;
            }

            if (!child.DevelopmentalStage.Juvenile())
            {
                reason = child.Name.ToStringShort + " is not a child";
                return false;
            }

            // Already a parent of this child (biological or adoptive)
            PawnRelationDef adoptiveParentDef = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Adoption_AdoptiveParent");
            if (child.relations.DirectRelations.Any(r =>
                (r.def == PawnRelationDefOf.Parent || r.def == adoptiveParentDef)
                && r.otherPawn == adopter))
            {
                reason = "Already a parent";
                return false;
            }

            // Check if this is a step-parent situation
            bool isStepParent = IsStepParentScenario(adopter, child);

            if (!isStepParent)
            {
                // For regular adoption: child must have no living parent in the colony
                bool hasLivingParentInColony = child.relations.DirectRelations.Any(r =>
                    (r.def == PawnRelationDefOf.Parent || r.def == adoptiveParentDef)
                    && r.otherPawn != null
                    && !r.otherPawn.Dead
                    && r.otherPawn.Faction == Faction.OfPlayer);

                if (hasLivingParentInColony)
                {
                    reason = child.Name.ToStringShort + " already has a parent in the colony";
                    return false;
                }
            }

            // Opinion check — young children are easier to adopt
            int requiredOpinion = child.ageTracker.AgeBiologicalYears < YoungChildAge
                ? MinOpinionForYoungChild
                : MinOpinionForAdoption;

            if (adopter.relations.OpinionOf(child) < requiredOpinion)
            {
                reason = "Opinion too low (need " + requiredOpinion + "+)";
                return false;
            }

            // Child must have been in colony for a while
            float timeInColony = child.records.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal);
            if (timeInColony < MinDaysInColony * 60000f)
            {
                int daysLeft = MinDaysInColony - (int)(timeInColony / 60000f);
                reason = child.Name.ToStringShort + " needs " + daysLeft + " more days in the colony";
                return false;
            }

            return true;
        }

        public static bool IsStepParentScenario(Pawn adopter, Pawn child)
        {
            // Check if adopter's partner is the child's ONLY living parent in the colony
            Pawn partner = adopter.relations.GetFirstDirectRelationPawn(PawnRelationDefOf.Spouse)
                ?? adopter.relations.GetFirstDirectRelationPawn(PawnRelationDefOf.Lover)
                ?? adopter.relations.GetFirstDirectRelationPawn(PawnRelationDefOf.Fiance);

            if (partner == null)
                return false;

            PawnRelationDef adoptiveParentDef = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Adoption_AdoptiveParent");

            // Partner must be a parent of this child
            bool partnerIsParent = child.relations.DirectRelations.Any(r =>
                (r.def == PawnRelationDefOf.Parent || r.def == adoptiveParentDef)
                && r.otherPawn == partner);

            if (!partnerIsParent)
                return false;

            // Partner must be the ONLY living parent in the colony
            int livingParentsInColony = child.relations.DirectRelations.Count(r =>
                (r.def == PawnRelationDefOf.Parent || r.def == adoptiveParentDef)
                && r.otherPawn != null
                && !r.otherPawn.Dead
                && r.otherPawn.Faction == Faction.OfPlayer);

            return livingParentsInColony == 1;
        }

        public static void DoAdoption(Pawn adopter, Pawn child)
        {
            bool isStepParent = IsStepParentScenario(adopter, child);

            // Create adoptive parent relation (stored on the child)
            PawnRelationDef adoptiveParent = DefDatabase<PawnRelationDef>.GetNamed("Adoption_AdoptiveParent");
            child.relations.AddDirectRelation(adoptiveParent, adopter);

            // Mood boosts
            ThoughtDef adoptedThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Adoption_Adopted");
            ThoughtDef adoptedChildThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Adoption_AdoptedChild");

            if (adoptedThought != null)
                adopter.needs?.mood?.thoughts?.memories?.TryGainMemory(adoptedThought);
            if (adoptedChildThought != null)
                child.needs?.mood?.thoughts?.memories?.TryGainMemory(adoptedChildThought);

            // Social bond
            ThoughtDef parentBond = DefDatabase<ThoughtDef>.GetNamedSilentFail("Adoption_ParentBond");
            if (parentBond != null)
            {
                Thought_MemorySocial adopterThought = (Thought_MemorySocial)ThoughtMaker.MakeThought(parentBond);
                adopterThought.permanent = true;
                adopter.needs?.mood?.thoughts?.memories?.TryGainMemory(adopterThought, child);

                Thought_MemorySocial childThought = (Thought_MemorySocial)ThoughtMaker.MakeThought(parentBond);
                childThought.permanent = true;
                child.needs?.mood?.thoughts?.memories?.TryGainMemory(childThought, adopter);
            }

            // Letter
            string label = isStepParent
                ? adopter.Name.ToStringShort + " became a step-parent"
                : adopter.Name.ToStringShort + " adopted " + child.Name.ToStringShort;

            string text = isStepParent
                ? adopter.Name.ToStringShort + " has become " + child.Name.ToStringShort
                    + "'s step-parent, strengthening their family bond."
                : adopter.Name.ToStringShort + " has adopted " + child.Name.ToStringShort
                    + ". They are now family.";

            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.PositiveEvent, adopter);
        }
    }
}
