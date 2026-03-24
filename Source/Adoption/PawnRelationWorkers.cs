using RimWorld;
using Verse;

namespace Adoption
{
    // The adoptive parent relation is stored on the CHILD
    // (child has direct relation "AdoptiveParent" pointing to the parent)
    public class PawnRelationWorker_AdoptiveParent : PawnRelationWorker
    {
        public override bool InRelation(Pawn me, Pawn other)
        {
            // "me" is the child, "other" is the parent
            // This checks: does "me" have a direct AdoptiveParent relation pointing to "other"?
            return me.relations.DirectRelationExists(def, other);
        }
    }

    // The adoptive child relation is the inverse — looked up from the parent's perspective
    public class PawnRelationWorker_AdoptiveChild : PawnRelationWorker
    {
        public override bool InRelation(Pawn me, Pawn other)
        {
            // "me" is the parent, "other" is the child
            // Check if "other" (the child) has AdoptiveParent pointing to "me"
            PawnRelationDef adoptiveParent = DefDatabase<PawnRelationDef>.GetNamedSilentFail("Adoption_AdoptiveParent");
            if (adoptiveParent == null)
                return false;
            return other.relations.DirectRelationExists(adoptiveParent, me);
        }
    }
}
