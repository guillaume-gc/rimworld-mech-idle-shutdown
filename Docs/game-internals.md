# Game internals

How the parts of RimWorld that this mod relies on behave, in our own words; no game code is copied. Checked against RimWorld 1.7.5041, December 2026. Check it again after an update of the game.

## Think tree

The `Mechanoid` think tree (`Core/Defs/ThinkTreeDefs/Mechanoid.xml`) chooses what a mech does. It tries its nodes in order, until one gives a job.

In the "Work" mode, a mech goes to its allowed area, then to a charger if its energy is low, then looks for work. Combat mechs then fight or patrol. A work mech without work gets nothing from this block: it reaches the idle node further down, which makes it wander.

The mod adds its node at the end of the "Work" block, for work mechs only, so it runs only when there is no work.

## Self-shutdown

The `SelfShutdown` job reserves a cell, walks to it, and lies down until something ends the job.

| State | Energy per day, before the mech's own factor |
|---|---|
| Active | -10 |
| Idle | -3 |
| Shut down | +1, without any factor |

## Waking up

When a job with `checkOverrideOnExpire` expires, the game runs the think tree again:

- If it gives another kind of job, that job replaces the current one.
- If the same node gives the same kind of job, the current job goes on. The mech does not get up, and the new target is ignored.

This is why a mech already shut down does not move to a new sleep spot.
