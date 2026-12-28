# Game internals

How the parts of RimWorld that this mod relies on behave, in our own words; no game code is copied. Checked against RimWorld 1.7.5041, December 2026. Check it again after an update of the game: [CONTRIBUTING.md](../CONTRIBUTING.md#reading-the-games-code) says how.

## Think tree

The `Mechanoid` think tree (`Core/Defs/ThinkTreeDefs/Mechanoid.xml`) chooses what a mech does. It tries its nodes in order, until one gives a job.

A mech that is already charging keeps charging before anything else. In the "Work" mode, a mech then goes to its allowed area, then to a charger if its energy is low, then looks for work. Combat mechs then fight or patrol. A work mech without work gets nothing from this block: it reaches the idle node further down, which makes it wander.

The mod adds its nodes at the end of the "Work" block, for work mechs only, so they run only when there is no work: first the one that charges, then the one that shuts down.

## Self-shutdown

The `SelfShutdown` job reserves a cell, walks to it, and lies down until something ends the job.

`RCellFinder.TryFindNearbyMechSelfShutdownSpot` finds the cell nearest to a position where a mech can shut down. It skips cells that hold a building, are in a prison cell, or are where someone stands to use a building. By default, it also skips cells outside the mech's allowed area. The mod uses it when there is no sleep spot. If it finds nothing, the mod gives no job, and the mech wanders as in the vanilla game.

| State | Energy per day, before the mech's own factor |
|---|---|
| Active | -10 |
| Idle | -3 |
| Shut down | +1, without any factor |

## Charging

The `MechCharge` job reserves a charger, walks to it, and charges until the upper limit of the mech's group. It adds 50 energy per day, and produces waste in proportion.

- Each group has two limits, 5% and 100% by default. A mech goes to charge by itself below the lower one.
- `JobGiver_GetEnergy_Charger.GetClosestCharger` finds the nearest charger that is powered, free, not full of waste, and made for the mech's weight class.
- The node that keeps a charging mech on its charger only gives a job below the lower limit. Above it, the think tree goes on to look for work, so a charging job that expires lets the mech leave for work. The vanilla job never expires: it always goes on to the upper limit.

## Waking up

A job expires on a tick that depends on the mech, so that all mechs do not look for work at once. With the mod's interval of 250 ticks, the first check comes 250 to 500 ticks after the job starts, then every 250 ticks.

When a job with `checkOverrideOnExpire` expires, the game runs the think tree again:

- If it gives another kind of job, that job replaces the current one.
- If the same node gives the same kind of job, the current job goes on. The mech does not get up, and the new target is ignored.

This is why a mech already shut down does not move to a new sleep spot.

## Cleaning

The test tools use filth as work. Mechs only clean it in the home area, and once 600 ticks have passed since it appeared or last got thicker.
