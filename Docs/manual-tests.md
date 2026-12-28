# Manual tests in game

Run them before a release, and after an update of RimWorld. Turn development mode on, and keep the debug log open: nothing may log an error.

Use a mechanitor with a work mech, such as a lifter, and a combat mech, such as a militor, in "Work" mode with enough energy.

1. **No spot.** The work mech has no work: it shuts down where it is, or very close.
2. **Stays shut down.** Leave it without work for an in-game hour: it does not get up.
3. **Wakes up.** Give it work, such as something to haul: it gets up within a few seconds and does it.
4. **Spot.** Place a mech sleep spot. When the work mech runs out of work again, it goes to the spot and shuts down.
5. **Several mechs.** With several work mechs, all shut down around the same spot, each on its own tile, in the same room.
6. **Allowed area.** Exclude the spot from the mech's allowed area: the mech does not use it.
7. **Low energy.** With energy below its group's limit and a free charger, the mech charges instead of shutting down.
8. **Combat mech.** It still patrols.
9. **Other work modes.** Escort, recharge and dormant self-charging work as in the vanilla game.
10. **Loading a save.** Save while a mech is shut down, then load: it is still shut down, and wakes up when there is work.
11. **Removing the spot.** The next mechs to run out of work shut down where they are.
12. **French.** With the game in French, the spot's name and description are in French.
