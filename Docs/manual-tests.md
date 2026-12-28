# Manual tests in game

The [unit tests](../Source/MechIdleShutdown.Tests) only check the mod's XML files and texts. These tests check its behaviour: that it reaches the game's think tree, and that mechs behave as [game-internals.md](game-internals.md) says.

Run them before a release, and after an update of RimWorld. Write the results in [test-results.md](test-results.md).

## Setup

- Turn development mode on, and keep the debug log open (the bug icon): nothing may log an error.
- Launching the game with the `-quicktest` argument starts a new test colony directly, without the menus.
- Open the test tools with the button in Options > Mod options > Mech Idle Shutdown. The button is only shown in development mode.

## Tests

Each test runs with one button of the test tools. It removes the previous test, sets up its situation on free ground near the colony, moves the camera there, and shows the expected result in the window. Only tests 8, 12 and 13 need more: pressing "Give work", and saving then loading for test 12.

Each test has its own mechanitor and mechs, which only go to the ground of the test, so the player's colonists, mechs and sleep spots do not take part. The work is blood to clean, which the game only lets mechs clean 10 seconds after it appears, at normal speed. A mech of the colony that cleans may come and do it first: use a colony without one.

Closing the window keeps what the test added. "Remove everything" removes it, also after loading a save.

1. **No sleep spot.** The mech shuts down where it is, or very close. It does not get up during the next in-game hour.
2. **Wakes up for work.** The mech shuts down. Blood then appears on the ground: about 10 to 15 seconds later at normal speed, the mech gets up and cleans it, then shuts down again.
3. **Goes to the sleep spot.** The mech walks to the sleep spot, and shuts down on it.
4. **Several mechs in a room.** The six mechs enter the room and shut down inside, each on its own tile. None of them shuts down in the doorway or behind the walls.
5. **Workbench kept usable.** The sleep spot is where someone stands to use the crafting spot: the mech shuts down next to it, not on it.
6. **Spot outside the allowed area.** The sleep spot is outside the mech's allowed area: the mech does not go there, and shuts down where it is.
7. **Spot removed.** The mech shuts down on the sleep spot, which then disappears while blood appears on the ground. The mech gets up, cleans it, then shuts down near the last stain.
8. **Spot placed later.** The mech shuts down, then a sleep spot appears: the mech does not move. Press "Give work": it gets up, cleans, then goes to the sleep spot.
9. **Low energy.** The mech appears after a second, with little energy: it goes to the charger, not to the sleep spot.
10. **Combat mech.** The militor patrols, as in the vanilla game. It never shuts down.
11. **Escort mode.** The mech goes to its mechanitor and stays close, as in the vanilla game. It never shuts down.
12. **Loading a save.** The game pauses once the mech is shut down: save, load that save, then unpause. The mech is still shut down. Open the test tools again and press "Give work": it gets up and cleans.
13. **Idle mech charges.** The mech has half of its energy: it goes to the charger, not to the sleep spot. Press "Give work": about 10 to 15 seconds later at normal speed, it leaves the charger and cleans, then goes back to the charger.
14. **Idle mech done charging.** The mech charges up to the limit of its group, 50%, in about 2 minutes at normal speed. It then leaves the charger, shuts down on the sleep spot, and does not go back.
15. **Idle charging turned off.** The mech has half of its energy, but the setting is off: it goes to the sleep spot, not to the charger, and shuts down.

The tests use their own value of the setting "Charge idle mechs": on for tests 13 and 14, off for the others. The player's value applies again once the test tools are closed.

No button tests the setting itself. It is off by default, and shown without development mode. Turn it on, close the settings and restart the game: it is still on.
