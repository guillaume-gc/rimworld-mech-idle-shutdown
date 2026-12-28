using MechIdleShutdown.DevTools;
using UnityEngine;
using Verse;

namespace MechIdleShutdown;

// Gives access to the test tools. The mod has no settings: the game hides a mod without a category from its options, so
// players only see it in development mode.
public class MechIdleShutdownMod(ModContentPack content) : Mod(content)
{
    public override string SettingsCategory() =>
        Prefs.DevMode ? "MechIdleShutdown.SettingsCategory".Translate().ToString() : string.Empty;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        TestToolsWindow.DoOpenButton(listing);
        listing.End();
    }
}
