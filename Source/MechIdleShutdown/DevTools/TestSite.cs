using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace MechIdleShutdown.DevTools;

// A square of open ground where a test runs, with its own mechanitor and mechs. The mechs are restricted to an allowed
// area that covers it, so the work and the sleep spots of the colony do not change the result. The home area is kept out
// of it, except where a test needs something to clean.
//
// Everything is found again from the map, by its tag or by the area's name, so that it still works after loading a save.
public sealed class TestSite
{
    private const string WorkMechKind = "Mech_Cleansweeper";
    private const string CombatMechKind = "Mech_Militor";
    private const string Charger = "BasicRecharger";
    private const string Workbench = "CraftingSpot";

    // Saved with the things that the tests add. The game only uses these tags for quests.
    private const string Tag = "MechIdleShutdownTest";
    private const string AreaName = "Mech Idle Shutdown test";

    // The site goes this far from its center, in cells.
    private const int Radius = 6;
    private const int MinDistanceToMapEdge = 16;

    // Looking at one cell out of this many, in each direction, is enough to find a center.
    private const int SearchStep = 3;

    private const int FilthCount = 5;

    private readonly Map map;
    private readonly IntVec3 center;
    private readonly Area_Allowed area;
    private readonly Pawn mechanitor;

    private TestSite(Map map, IntVec3 center, Area_Allowed area)
    {
        this.map = map;
        this.center = center;
        this.area = area;
        mechanitor = SpawnMechanitor();
    }

    // Removes the previous site, and prepares a new one. Returns null, after telling the player why, when it cannot.
    public static TestSite Create(Map map)
    {
        Remove(map);
        if (!TryFindCenter(map, out IntVec3 center))
        {
            Reject("MechIdleShutdown.TestTools.NoRoom");
            return null;
        }

        if (!map.areaManager.TryMakeNewAllowed(out Area_Allowed area))
        {
            Reject("MechIdleShutdown.TestTools.TooManyAreas");
            return null;
        }

        area.RenamableLabel = AreaName;
        foreach (IntVec3 cell in CellRect.CenteredOn(center, Radius))
        {
            area[cell] = true;
            cell.GetPlant(map)?.Destroy();
        }

        CameraJumper.TryJump(center, map);
        return new TestSite(map, center, area);
    }

    // Removes everything that the tests added to the map.
    public static void Remove(Map map)
    {
        Area area = FindArea(map);
        List<IntVec3> cells = area?.ActiveCells.ToList() ?? [];
        foreach (IntVec3 cell in cells)
        {
            // Before the walls, so that the roof does not collapse.
            map.roofGrid.SetRoof(cell, null);
        }

        // The mechs first: without their mechanitor, they would become uncontrolled.
        List<Thing> things = map.listerThings.AllThings
            .Where(IsFromTests)
            .OrderBy(thing => thing is Pawn { RaceProps.IsMechanoid: true } ? 0 : 1)
            .ToList();
        foreach (Thing thing in things)
        {
            if (!thing.Destroyed)
            {
                thing.Destroy();
            }
        }

        foreach (IntVec3 cell in cells)
        {
            map.areaManager.Home[cell] = false;
            map.areaManager.BuildRoof[cell] = false;
        }

        area?.Delete();
    }

    // Spawns filth to clean, as far as possible from the mechs so that they are seen going there. The game only lets it be
    // cleaned after 600 ticks, which is 10 seconds at normal speed.
    public static void GiveWork(Map map)
    {
        Area area = FindArea(map);
        Pawn mech = Mechs(map).FirstOrDefault();
        if (area == null || mech == null)
        {
            Reject("MechIdleShutdown.TestTools.NoTest");
            return;
        }

        List<IntVec3> cells = area.ActiveCells
            .Where(cell => cell.Standable(map) && cell.GetFirstBuilding(map) == null && cell.GetFirstPawn(map) == null)
            .OrderByDescending(cell => cell.DistanceToSquared(mech.Position))
            .Take(FilthCount)
            .ToList();
        foreach (IntVec3 cell in cells)
        {
            map.areaManager.Home[cell] = true;
            Spawn(map, ThingMaker.MakeThing(ThingDefOf.Filth_Blood), cell);
        }
    }

    // Whether there are test mechs, and all of them are shut down.
    public static bool MechsAreShutDown(Map map)
    {
        bool any = false;
        foreach (Pawn mech in Mechs(map))
        {
            if (mech.needs?.energy is not { IsSelfShutdown: true })
            {
                return false;
            }

            any = true;
        }

        return any;
    }

    public static void RemoveSpots(Map map)
    {
        foreach (Thing spot in map.listerThings.ThingsOfDef(MechIdleShutdownDefOf.MIS_MechSleepSpot).Where(IsFromTests).ToList())
        {
            spot.Destroy();
        }
    }

    // As SpawnSpot, for a test that is already running.
    public static void AddSpotFarFromMechs(Map map)
    {
        Area area = FindArea(map);
        Pawn mech = Mechs(map).FirstOrDefault();
        if (area == null || mech == null)
        {
            Reject("MechIdleShutdown.TestTools.NoTest");
            return;
        }

        IntVec3 farthestCell = area.ActiveCells
            .Where(cell => cell.Standable(map) && cell.GetFirstPawn(map) == null)
            .MaxBy(cell => cell.DistanceToSquared(mech.Position));
        SpawnBuilding(map, MechIdleShutdownDefOf.MIS_MechSleepSpot, farthestCell);
    }

    // In "Work" mode, with full energy.
    public Pawn SpawnWorkMech(int x, int z) => SpawnMech(WorkMechKind, x, z);

    // Not restricted to the site: combat mechs patrol around the colony.
    public void SpawnCombatMech(int x, int z) =>
        SpawnMech(CombatMechKind, x, z).playerSettings.AreaRestrictionInPawnCurrentMap = null;

    // As for everything below, x and z are counted from the center of the site.
    public void SpawnSpot(int x, int z) => SpawnBuilding(map, MechIdleShutdownDefOf.MIS_MechSleepSpot, Cell(x, z));

    public void ForbidCell(int x, int z) => area[Cell(x, z)] = false;

    // Someone stands on the cell below it to use it.
    public void SpawnWorkbench(int x, int z) => SpawnBuilding(map, Named(Workbench), Cell(x, z));

    // A charger, and a full battery that is close enough for the game to connect them. It has power a moment later.
    public void SpawnPoweredCharger(int x, int z)
    {
        Thing battery = SpawnBuilding(map, ThingDefOf.Battery, Cell(x + 4, z));
        battery.TryGetComp<CompPowerBattery>().SetStoredEnergyPct(1f);
        SpawnBuilding(map, Named(Charger), Cell(x, z));
    }

    // A square room with walls, a roof, and a door on its south side.
    public void SpawnRoom(int centerX, int centerZ, int radius)
    {
        CellRect room = CellRect.CenteredOn(Cell(centerX, centerZ), radius);
        IntVec3 door = Cell(centerX, centerZ - radius);
        foreach (IntVec3 cell in room.EdgeCells)
        {
            SpawnBuilding(map, cell == door ? ThingDefOf.Door : ThingDefOf.Wall, cell);
        }

        // Otherwise colonists would come to build it.
        foreach (IntVec3 cell in room)
        {
            map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        }
    }

    public void SetWorkMode(MechWorkModeDef workMode)
    {
        foreach (MechanitorControlGroup group in mechanitor.mechanitor.controlGroups)
        {
            group.SetWorkMode(workMode);
        }
    }

    // Sets the energy of the mech, and the limits of its group: it goes to charge below the first one, up to the second.
    // All are shares of the maximum energy.
    public void SetEnergy(Pawn mech, float energy, float minLimit, float maxLimit)
    {
        mechanitor.mechanitor.GetControlGroup(mech).mechRechargeThresholds = new FloatRange(minLimit, maxLimit);
        mech.needs.energy.CurLevelPercentage = energy;
    }

    private Pawn SpawnMech(string kindName, int x, int z)
    {
        Pawn mech = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed(kindName), Faction.OfPlayer);
        Spawn(map, mech, Cell(x, z));
        mechanitor.relations.AddDirectRelation(PawnRelationDefOf.Overseer, mech);
        mechanitor.mechanitor.GetControlGroup(mech).SetWorkMode(MechWorkModeDefOf.Work);
        mech.playerSettings.AreaRestrictionInPawnCurrentMap = area;
        mech.needs.energy.CurLevelPercentage = 1f;
        return mech;
    }

    // A new colonist, without relations to the others. Drafted, and not cleaning, to leave the work to the mechs.
    private Pawn SpawnMechanitor()
    {
        Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
            PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false));

        // Before the pawn is spawned, so that the game sends no letter about it.
        pawn.health.AddHediff(HediffDefOf.MechlinkImplant, pawn.health.hediffSet.GetBrain());
        Spawn(map, pawn, Cell(-Radius, -Radius));
        pawn.workSettings.Disable(WorkTypeDefOf.Cleaning);
        pawn.drafter.Drafted = true;
        return pawn;
    }

    private IntVec3 Cell(int x, int z) => center + new IntVec3(x, 0, z);

    private static Thing SpawnBuilding(Map map, ThingDef def, IntVec3 cell)
    {
        Thing building = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        building.SetFactionDirect(Faction.OfPlayer);

        // The game can add the surroundings of a new building to the home area: the mechs would find work there.
        PlaySettings playSettings = Find.PlaySettings;
        bool autoHomeArea = playSettings.autoHomeArea;
        playSettings.autoHomeArea = false;
        try
        {
            Spawn(map, building, cell);
        }
        finally
        {
            playSettings.autoHomeArea = autoHomeArea;
        }

        return building;
    }

    private static void Spawn(Map map, Thing thing, IntVec3 cell)
    {
        QuestUtility.AddQuestTag(thing, Tag);
        GenSpawn.Spawn(thing, cell, map);
    }

    private static ThingDef Named(string defName) => DefDatabase<ThingDef>.GetNamed(defName);

    private static bool IsFromTests(Thing thing) => thing.questTags != null && thing.questTags.Contains(Tag);

    private static IEnumerable<Pawn> Mechs(Map map) => map.mapPawns.SpawnedColonyMechs.Where(IsFromTests);

    private static Area FindArea(Map map) => map.areaManager.GetLabeled(AreaName);

    // The nearest free ground to the colony.
    private static bool TryFindCenter(Map map, out IntVec3 center)
    {
        IntVec3 colony = map.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.Position ?? map.Center;
        foreach (IntVec3 cell in map.AllCells
                     .Where(cell => cell.x % SearchStep == 0 && cell.z % SearchStep == 0
                                    && cell.DistanceToEdge(map) >= MinDistanceToMapEdge)
                     .OrderBy(cell => cell.DistanceToSquared(colony)))
        {
            if (CellRect.CenteredOn(cell, Radius).Cells.All(siteCell => IsFree(siteCell, map)))
            {
                center = cell;
                return true;
            }
        }

        center = IntVec3.Invalid;
        return false;
    }

    // Plants are allowed, since the site removes them.
    private static bool IsFree(IntVec3 cell, Map map)
    {
        TerrainDef terrain = cell.GetTerrain(map);
        return !cell.Fogged(map)
               && cell.Walkable(map)
               && !cell.Roofed(map)
               && !terrain.IsWater
               && !terrain.dangerous
               && !map.areaManager.Home[cell]
               && cell.GetZone(map) == null
               && cell.GetFirstBuilding(map) == null
               && cell.GetFirstItem(map) == null
               && cell.GetFirstPawn(map) == null;
    }

    private static void Reject(string messageKey) =>
        Messages.Message(messageKey.Translate(), MessageTypeDefOf.RejectInput, historical: false);
}
