using RimWorld;
using Verse;

namespace MechIdleShutdown;

// The mod's own defs. The game fills these fields at startup, by name.
[DefOf]
public static class MechIdleShutdownDefOf
{
    public static ThingDef MIS_MechSleepSpot;

    static MechIdleShutdownDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MechIdleShutdownDefOf));
}
