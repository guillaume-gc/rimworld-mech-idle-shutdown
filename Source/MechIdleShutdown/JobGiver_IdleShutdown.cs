using RimWorld;
using Verse;
using Verse.AI;

namespace MechIdleShutdown;

// Shuts an idle work mech down: near a sleep spot if there is one, otherwise where it is. Patches/Mechanoid.xml adds it
// to the mechs' think tree.
public class JobGiver_IdleShutdown : ThinkNode_JobGiver
{
    // How often a mech that is shut down, or charging while idle, looks for work (60 ticks = 1 second at normal speed).
    internal const int RecheckTicks = 250;

    private const float SpotRadius = 8.9f;

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!TryFindCell(pawn, out IntVec3 cell))
        {
            // The mech wanders, as in the vanilla game.
            return null;
        }

        Job job = JobMaker.MakeJob(JobDefOf.SelfShutdown, cell);
        // On expiry the game re-runs the think tree: work replaces this job, and if there is
        // still none the mech keeps sleeping without getting up.
        job.expiryInterval = RecheckTicks;
        job.checkOverrideOnExpire = true;
        return job;
    }

    private static bool TryFindCell(Pawn pawn, out IntVec3 cell)
    {
        // Already shutting down: keep the same cell, no need to search again.
        if (pawn.CurJobDef == JobDefOf.SelfShutdown)
        {
            cell = pawn.CurJob.targetA.Cell;
            return true;
        }

        Thing spot = GenClosest.ClosestThingReachable(
            pawn.Position, pawn.Map, ThingRequest.ForDef(MechIdleShutdownDefOf.MIS_MechSleepSpot),
            PathEndMode.Touch, TraverseParms.For(pawn, Danger.Some), 9999f,
            t => t.Faction == pawn.Faction && !t.IsForbidden(pawn));
        if (spot != null && TryFindCellAround(spot, pawn, out cell))
        {
            return true;
        }

        return RCellFinder.TryFindNearbyMechSelfShutdownSpot(pawn.Position, pawn, pawn.Map, out cell);
    }

    private static bool TryFindCellAround(Thing spot, Pawn pawn, out IntVec3 cell)
    {
        Map map = pawn.Map;
        Room room = spot.Position.GetRoom(map);
        foreach (IntVec3 c in GenRadial.RadialCellsAround(spot.Position, SpotRadius, useCenter: true))
        {
            if (c.InBounds(map) && c.GetRoom(map) == room && c.Standable(map)
                && !c.GetTerrain(map).dangerous && !c.IsForbidden(pawn)
                && (c == spot.Position || c.GetFirstBuilding(map) == null)
                && !IsInteractionCell(c, map)
                && pawn.CanReserveAndReach(c, PathEndMode.OnCell, Danger.Some))
            {
                cell = c;
                return true;
            }
        }
        cell = IntVec3.Invalid;
        return false;
    }

    // Do not sleep where someone has to stand to use a workbench.
    private static bool IsInteractionCell(IntVec3 c, Map map)
    {
        foreach (IntVec3 dir in GenAdj.CardinalDirections)
        {
            IntVec3 n = c + dir;
            if (!n.InBounds(map))
            {
                continue;
            }

            foreach (Thing t in n.GetThingList(map))
            {
                if (t.def.hasInteractionCell && t.InteractionCell == c)
                {
                    return true;
                }
            }
        }
        return false;
    }
}
