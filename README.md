# RimWorld Mech Idle Shutdown

Work mechs shut down when they have nothing to do, instead of wandering around the colony, and wake up when there is work.

A mech that is shut down uses no energy, and even regains a little.

## Compatibility

Mech Idle Shutdown targets RimWorld 1.7 and needs the Biotech DLC. It does not need Harmony.

It changes the vanilla "Work" mode only. Work modes added by other mods keep their own behaviour.

## Installation

1. Download the zip from the [releases](https://github.com/guillaume-gc/rimworld-mech-idle-shutdown/releases), and unzip it.
2. Copy the `MechIdleShutdown` folder into the game's `Mods` folder. To update the mod, delete the old folder first.
3. Enable Mech Idle Shutdown in the mod list, after Biotech.

If the game was running, restart it.

## Behaviour

1. A work mech in "Work" mode that finds no work shuts down.
2. While it is shut down, it looks for work every 250 ticks, which is about 4 seconds at normal speed. If there is none, it stays shut down without getting up.
3. When there is work, it gets up and does it.

### Mech sleep spot

The mech sleep spot chooses where idle mechs shut down. It is in the Biotech tab of the Architect menu, and costs nothing.

- Mechs go to the nearest spot that they can reach and that is in their allowed area.
- They shut down on the spot or around it, up to about 9 tiles away, in the same room. One spot serves many mechs.
- They leave free the tiles where someone has to stand to use a workbench.
- Without a spot, or without any room left around it, they shut down where they are, or on the nearest suitable tile.

### Charging idle mechs

This option is off by default. It is in Options > Mod options > Mech Idle Shutdown.

When it is on, a work mech that finds no work goes to the nearest free charger, instead of shutting down right away:

- It leaves the charger when there is work, even if it is not fully charged.
- Once it reaches the upper charging limit of its group, it leaves the charger and shuts down as described above.
- It only goes to charge when its energy is at least 5% below that limit. Otherwise, or when no charger is free, it shuts down. It goes to a charger later if one becomes free.

Charging uses power and produces wastepacks, as in the vanilla game. An idle mech that is charging also keeps its charger from a mech with low energy: build enough chargers.

### Special cases

- **Combat mechs**: patrol, as in the vanilla game.
- **Other work modes**, such as escort or recharge: work as in the vanilla game.
- **Low energy**: mechs still go to a charger when their energy is below the limit set for their group.
- **Mech already shut down when a spot is placed**: stays where it is. It goes to the spot the next time it runs out of work.

## Use of AI

This mod, including its icon, was written with an AI assistant. Its [tests in game](Docs/test-results.md) have not been run yet.

## License

[MIT](LICENSE)

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
