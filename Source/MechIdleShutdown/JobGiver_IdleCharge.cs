using RimWorld;
using Verse;
using Verse.AI;

namespace MechIdleShutdown;

// Sends an idle work mech to a charger, when the setting is on. Patches/Mechanoid.xml adds it just before
// JobGiver_IdleShutdown, which takes over when there is nothing to charge or no free charger.
public class JobGiver_IdleCharge : ThinkNode_JobGiver
{
    // How far below its limit the energy has to be to start charging, as a share of the maximum. Without it, a mech that
    // has just finished would go back to the charger for the energy spent leaving it.
    private const float MinMissingEnergy = 0.05f;

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!MechIdleShutdownSettings.ChargesWhenIdle)
        {
            return null;
        }

        Building_MechCharger charger = FindCharger(pawn);
        if (charger == null)
        {
            return null;
        }

        Job job = JobMaker.MakeJob(JobDefOf.MechCharge, charger);
        job.overrideFacing = Rot4.South;

        // As in JobGiver_IdleShutdown: the mech leaves the charger when there is work, otherwise it goes on charging.
        job.expiryInterval = JobGiver_IdleShutdown.RecheckTicks;
        job.checkOverrideOnExpire = true;
        return job;
    }

    private static Building_MechCharger FindCharger(Pawn pawn)
    {
        // Already charging, or on the way: go on until the job ends by itself, at the limit.
        if (pawn.CurJobDef == JobDefOf.MechCharge)
        {
            return pawn.CurJob.targetA.Thing as Building_MechCharger;
        }

        Need_MechEnergy energy = pawn.needs.energy;
        if (energy == null)
        {
            return null;
        }

        float missingEnergy = JobGiver_GetEnergy.GetMaxRechargeLimit(pawn) - energy.CurLevel;
        return missingEnergy < MinMissingEnergy * energy.MaxLevel
            ? null
            : JobGiver_GetEnergy_Charger.GetClosestCharger(pawn, pawn, forced: false);
    }
}
