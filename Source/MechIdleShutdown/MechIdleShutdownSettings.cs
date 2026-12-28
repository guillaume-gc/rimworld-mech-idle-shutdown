using Verse;

namespace MechIdleShutdown;

public class MechIdleShutdownSettings : ModSettings
{
    public bool chargeWhenIdle;

    // The value chosen by the running test, which replaces the player's without being saved, and the game it applies to:
    // loading a save closes the test tools without telling them. A weak reference, so that a game that is no longer played
    // can be freed from memory.
    private static bool? testValue;
    private static readonly System.WeakReference<Game> TestGame = new(null);

    // Read each time an idle mech looks for something to do.
    public static bool ChargesWhenIdle =>
        testValue is { } value && TestGame.TryGetTarget(out Game game) && game == Current.Game
            ? value
            : MechIdleShutdownMod.Settings.chargeWhenIdle;

    public static void UseForTest(bool chargeWhenIdle)
    {
        testValue = chargeWhenIdle;
        TestGame.SetTarget(Current.Game);
    }

    public static void EndTest() => testValue = null;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref chargeWhenIdle, "chargeWhenIdle", defaultValue: false);
    }
}
