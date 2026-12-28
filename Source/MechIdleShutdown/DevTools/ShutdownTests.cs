using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MechIdleShutdown.DevTools;

// A test of Docs/manual-tests.md that runs with one button. The player checks the expected result. setUp adds what the
// test needs to a new site.
public sealed class ShutdownTest(string labelKey, string expectedKey, Action<TestSite> setUp)
{
    public string LabelKey => labelKey;

    public string ExpectedKey => expectedKey;

    public Action<TestSite> SetUp => setUp;

    // The setting during the test, instead of the player's.
    public bool ChargeWhenIdle { get; init; }

    // What the test does by itself once it is running, if anything: Next runs once, as soon as NextIsDue returns true for
    // the number of ticks since the start.
    public Func<TestSite, Map, int, bool> NextIsDue { get; init; }

    public Action<TestSite, Map> Next { get; init; }
}

// The tests, in the order of Docs/manual-tests.md. They run one at a time, each on a new site.
public static class ShutdownTests
{
    // Long enough to see the mechs shut down: 3 seconds at normal speed.
    private const int TicksBeforeNext = 180;

    // Long enough for the charger to have power: 1 second at normal speed.
    private const int TicksBeforePower = 60;

    // As many as the bandwidth of a mechanitor without equipment allows.
    private const int SeveralMechs = 6;

    public static readonly IReadOnlyList<ShutdownTest> All =
    [
        new("MechIdleShutdown.Test.NoSpot", "MechIdleShutdown.Test.NoSpot.Expected",
            site => site.SpawnWorkMech(0, -3)),

        new("MechIdleShutdown.Test.WakesUp", "MechIdleShutdown.Test.WakesUp.Expected",
            site => site.SpawnWorkMech(0, -3))
        {
            NextIsDue = OnceShutDown,
            Next = (_, map) => TestSite.GiveWork(map),
        },

        new("MechIdleShutdown.Test.Spot", "MechIdleShutdown.Test.Spot.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.SpawnWorkMech(0, -4);
            }),

        // The spot is in a corner of the room: some cells on the other side of the walls are nearer than the last free
        // ones inside.
        new("MechIdleShutdown.Test.Room", "MechIdleShutdown.Test.Room.Expected",
            site =>
            {
                site.SpawnRoom(0, 3, radius: 2);
                site.SpawnSpot(1, 4);
                for (int i = 0; i < SeveralMechs; i++)
                {
                    site.SpawnWorkMech(i - 3, -4);
                }
            }),

        // The spot is where someone stands to use the workbench.
        new("MechIdleShutdown.Test.Workbench", "MechIdleShutdown.Test.Workbench.Expected",
            site =>
            {
                site.SpawnWorkbench(0, 5);
                site.SpawnSpot(0, 4);
                site.SpawnWorkMech(0, -4);
            }),

        new("MechIdleShutdown.Test.SpotNotAllowed", "MechIdleShutdown.Test.SpotNotAllowed.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.ForbidCell(0, 4);
                site.SpawnWorkMech(0, -4);
            }),

        new("MechIdleShutdown.Test.SpotRemoved", "MechIdleShutdown.Test.SpotRemoved.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.SpawnWorkMech(0, -4);
            })
        {
            NextIsDue = OnceShutDown,
            Next = (_, map) =>
            {
                TestSite.RemoveSpots(map);
                TestSite.GiveWork(map);
            },
        },

        // The player gives work with the button, after checking that the mech does not move.
        new("MechIdleShutdown.Test.SpotPlacedLater", "MechIdleShutdown.Test.SpotPlacedLater.Expected",
            site => site.SpawnWorkMech(0, -4))
        {
            NextIsDue = OnceShutDown,
            Next = (_, map) => TestSite.AddSpotFarFromMechs(map),
        },

        // The mech comes once the charger has power: before that, it would shut down first.
        new("MechIdleShutdown.Test.LowEnergy", "MechIdleShutdown.Test.LowEnergy.Expected",
            SetUpChargerAndSpot)
        {
            NextIsDue = OncePowered,
            Next = (site, _) => site.SetEnergy(site.SpawnWorkMech(0, -4), 0.3f, 0.5f, 1f),
        },

        new("MechIdleShutdown.Test.CombatMech", "MechIdleShutdown.Test.CombatMech.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.SpawnCombatMech(0, -4);
            }),

        new("MechIdleShutdown.Test.Escort", "MechIdleShutdown.Test.Escort.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.SpawnWorkMech(0, -4);
                site.SetWorkMode(MechWorkModeDefOf.Escort);
            }),

        new("MechIdleShutdown.Test.Loading", "MechIdleShutdown.Test.Loading.Expected",
            site =>
            {
                site.SpawnSpot(0, 4);
                site.SpawnWorkMech(0, -4);
            })
        {
            // Pauses once the mech is shut down, so that the save holds it in this state.
            NextIsDue = OnceShutDown,
            Next = (_, _) =>
            {
                Find.TickManager.Pause();
                Messages.Message("MechIdleShutdown.Test.Loading.Save".Translate(), MessageTypeDefOf.CautionInput, historical: false);
            },
        },

        // In the next three, the mech comes once the charger has power, as for low energy, but has enough energy to work.
        new("MechIdleShutdown.Test.IdleCharge", "MechIdleShutdown.Test.IdleCharge.Expected", SetUpChargerAndSpot)
        {
            ChargeWhenIdle = true,
            NextIsDue = OncePowered,
            Next = (site, _) => site.SetEnergy(site.SpawnWorkMech(0, -4), 0.5f, 0.05f, 1f),
        },

        // A little more than the missing energy at which an idle mech starts charging, so that it is soon done.
        new("MechIdleShutdown.Test.IdleChargeEnds", "MechIdleShutdown.Test.IdleChargeEnds.Expected", SetUpChargerAndSpot)
        {
            ChargeWhenIdle = true,
            NextIsDue = OncePowered,
            Next = (site, _) => site.SetEnergy(site.SpawnWorkMech(0, -4), 0.44f, 0.05f, 0.5f),
        },

        new("MechIdleShutdown.Test.IdleChargeOff", "MechIdleShutdown.Test.IdleChargeOff.Expected", SetUpChargerAndSpot)
        {
            NextIsDue = OncePowered,
            Next = (site, _) => site.SetEnergy(site.SpawnWorkMech(0, -4), 0.5f, 0.05f, 1f),
        },
    ];

    private static ShutdownTest pendingTest;
    private static TestSite pendingSite;
    private static Map pendingMap;
    private static int startTick;

    // Returns false when the test cannot start.
    public static bool Start(ShutdownTest test, Map map)
    {
        Cancel();
        TestSite site = TestSite.Create(map);
        if (site == null)
        {
            return false;
        }

        MechIdleShutdownSettings.UseForTest(test.ChargeWhenIdle);
        test.SetUp(site);
        if (test.Next != null)
        {
            pendingTest = test;
            pendingSite = site;
            pendingMap = map;
            startTick = Find.TickManager.TicksGame;
        }

        return true;
    }

    // Forgets what the running test still had to do.
    public static void Cancel()
    {
        pendingTest = null;
        pendingSite = null;
        pendingMap = null;
    }

    // Called every frame while the test tools are open.
    public static void Update()
    {
        if (pendingTest == null)
        {
            return;
        }

        // The map can be left, or belong to a game that is no longer played.
        if (!Find.Maps.Contains(pendingMap))
        {
            Cancel();
            return;
        }

        if (!pendingTest.NextIsDue(pendingSite, pendingMap, Find.TickManager.TicksGame - startTick))
        {
            return;
        }

        (ShutdownTest test, TestSite site, Map map) = (pendingTest, pendingSite, pendingMap);
        Cancel();
        test.Next(site, map);
    }

    private static void SetUpChargerAndSpot(TestSite site)
    {
        site.SpawnPoweredCharger(0, 2);
        site.SpawnSpot(-4, 4);
    }

    private static bool OncePowered(TestSite site, Map map, int ticks) => ticks >= TicksBeforePower;

    private static bool OnceShutDown(TestSite site, Map map, int ticks) =>
        ticks >= TicksBeforeNext && TestSite.MechsAreShutDown(map);
}
