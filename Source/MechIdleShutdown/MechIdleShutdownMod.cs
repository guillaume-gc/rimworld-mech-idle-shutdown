using MechIdleShutdown.DevTools;
using UnityEngine;
using Verse;

namespace MechIdleShutdown;

// Shows the mod's settings, and gives access to the test tools in development mode.
public class MechIdleShutdownMod : Mod
{
    public static MechIdleShutdownSettings Settings { get; private set; }

    public MechIdleShutdownMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<MechIdleShutdownSettings>();
    }

    public override string SettingsCategory() => "MechIdleShutdown.SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.CheckboxLabeled(
            "MechIdleShutdown.ChargeWhenIdle".Translate(),
            ref Settings.chargeWhenIdle,
            "MechIdleShutdown.ChargeWhenIdle.Tooltip".Translate());

        if (Prefs.DevMode)
        {
            listing.GapLine();
            TestToolsWindow.DoOpenButton(listing);
        }

        listing.End();
    }
}
