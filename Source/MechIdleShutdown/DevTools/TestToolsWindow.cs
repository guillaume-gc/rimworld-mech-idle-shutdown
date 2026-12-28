using RimWorld;
using UnityEngine;
using Verse;

namespace MechIdleShutdown.DevTools;

// The window with a button for each test of ShutdownTests. It stays open without pausing the game or blocking the map, so
// that the player can watch the test and read its expected result.
public class TestToolsWindow : Window
{
    private const float ButtonHeight = 26f;

    private const float ColumnGap = 10f;

    // The last started test, or null.
    private static ShutdownTest currentTest;

    // The game in which the player accepted the warning. Loading a save creates another one. A weak reference, so that
    // a game that is no longer played can be freed from memory.
    private static readonly System.WeakReference<Game> WarnedGame = new(null);

    public override Vector2 InitialSize => new(640f, 580f);

    // Null outside a game with a map.
    private static Map CurrentMap => Current.ProgramState == ProgramState.Playing ? Find.CurrentMap : null;

    private TestToolsWindow()
    {
        optionalTitle = "MechIdleShutdown.TestTools".Translate();
        doCloseX = true;
        draggable = true;
        forcePause = false;
        absorbInputAroundWindow = false;
        closeOnClickedOutside = false;

        // Closing the window ends the test: only its close button does it, not a key pressed to open the game's menu.
        closeOnCancel = false;
        closeOnAccept = false;
        preventCameraMotion = false;
    }

    // Draws the button of the mod's settings that opens this window. The tools change the current game, so the player
    // confirms before the window opens, once per game: again after loading a save.
    public static void DoOpenButton(Listing_Standard listing)
    {
        Map map = CurrentMap;
        if (map == null)
        {
            listing.Label("MechIdleShutdown.TestTools.NeedGame".Translate());
        }

        if (Button(listing, "MechIdleShutdown.TestTools.Open", map, "MechIdleShutdown.TestTools.Open.Tooltip"))
        {
            if (WarnedGame.TryGetTarget(out Game game) && game == Current.Game)
            {
                Open();
            }
            else
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "MechIdleShutdown.TestTools.Warning".Translate(), Open, destructive: true));
            }
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);

        Map map = CurrentMap;
        listing.Label("MechIdleShutdown.TestTools.Description".Translate());

        (Rect left, Rect right) = Columns(listing);
        if (Button(left, "MechIdleShutdown.TestTools.Reset", map))
        {
            currentTest = null;
            ShutdownTests.Cancel();
            MechIdleShutdownSettings.EndTest();
            TestSite.Remove(map);
        }

        if (Button(right, "MechIdleShutdown.TestTools.GiveWork", map, "MechIdleShutdown.TestTools.GiveWork.Tooltip"))
        {
            TestSite.GiveWork(map);
        }

        listing.GapLine();

        for (int i = 0; i < ShutdownTests.All.Count; i += 2)
        {
            (left, right) = Columns(listing);
            TestButton(left, ShutdownTests.All[i], map);
            if (i + 1 < ShutdownTests.All.Count)
            {
                TestButton(right, ShutdownTests.All[i + 1], map);
            }
        }

        if (currentTest != null)
        {
            listing.GapLine();
            listing.Label(currentTest.LabelKey.Translate());
            listing.Label(currentTest.ExpectedKey.Translate());
        }

        listing.End();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (CurrentMap != null)
        {
            ShutdownTests.Update();
        }
    }

    // What the running test still had to do is forgotten, and the player's setting applies again. What it added stays on
    // the map until the next test or a reset. Not called when a save is loaded, which removes every window at once.
    public override void PostClose()
    {
        base.PostClose();
        currentTest = null;
        ShutdownTests.Cancel();
        MechIdleShutdownSettings.EndTest();
    }

    // Closes the menus, so that the map is visible, and opens the window. The settings window is opened from the
    // options window, itself opened from the in-game menu.
    private static void Open()
    {
        WarnedGame.SetTarget(Current.Game);

        Find.WindowStack.TryRemove(typeof(Dialog_ModSettings), doCloseSound: false);
        Find.WindowStack.TryRemove(typeof(Dialog_Options), doCloseSound: false);
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);

        Find.WindowStack.TryRemove(typeof(TestToolsWindow), doCloseSound: false);
        Find.WindowStack.Add(new TestToolsWindow());
    }

    private static void TestButton(Rect rect, ShutdownTest test, Map map)
    {
        if (Button(rect, test.LabelKey, map))
        {
            currentTest = ShutdownTests.Start(test, map) ? test : null;
        }
    }

    // The next row of the listing, split into two buttons side by side.
    private static (Rect Left, Rect Right) Columns(Listing_Standard listing)
    {
        Rect row = Row(listing);
        float width = (row.width - ColumnGap) / 2f;
        return (new Rect(row.x, row.y, width, row.height), new Rect(row.xMax - width, row.y, width, row.height));
    }

    private static Rect Row(Listing_Standard listing)
    {
        Rect row = listing.GetRect(ButtonHeight);
        listing.Gap(listing.verticalSpacing);
        return row;
    }

    private static bool Button(Listing_Standard listing, string labelKey, Map map, string tooltipKey = null) =>
        Button(Row(listing), labelKey, map, tooltipKey);

    // Greyed out, and never pressed, without a map.
    private static bool Button(Rect rect, string labelKey, Map map, string tooltipKey = null)
    {
        if (tooltipKey != null)
        {
            TooltipHandler.TipRegion(rect, tooltipKey.Translate());
        }

        if (map == null)
        {
            DrawDisabledButton(rect, labelKey.Translate());
            return false;
        }

        return Widgets.ButtonText(rect, labelKey.Translate());
    }

    // The game draws an inactive button like any other, and highlights it under the mouse: draw it here instead.
    private static void DrawDisabledButton(Rect rect, string label)
    {
        Color previousColor = GUI.color;
        TextAnchor previousAnchor = Text.Anchor;
        bool previousWordWrap = Text.WordWrap;

        GUI.color = ColoredText.SubtleGrayColor;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.WordWrap = false;
        Widgets.DrawAtlas(rect, Widgets.ButtonBGAtlas);
        Widgets.Label(rect, label);

        GUI.color = previousColor;
        Text.Anchor = previousAnchor;
        Text.WordWrap = previousWordWrap;
    }
}
