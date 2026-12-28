# CLAUDE.md

Mech Idle Shutdown is a RimWorld mod that shuts work mechs down when they have nothing to do. Its expected behaviour is described in `README.md`.

## Rules

- Keep the mod simple: only implement what the "Behaviour" section of `README.md` describes.
- No game files, decompiled game code or other mods' assets are committed to this repository.
- Before changing the patch or the job giver, read `Docs/game-internals.md`. After an update of RimWorld, check the facts you rely on against the current code, and update that file when something changed.

## Performance and reliability

- Know how often the code runs: every idle mech looks for work, then runs the job giver, each time its job expires. Check the cheapest conditions first, and return as soon as the answer is known.
- Prefer an XML patch to a Harmony patch, to stay compatible with other mods and with game updates.
- When something is missing, fall back to the vanilla behaviour. Do not hide errors with an empty or catch-all `catch`.
- Check changes in game with `Docs/manual-tests.md`, including the cases that the mod must leave unchanged. A new manual test also gets its button in the test tools (`DevTools/`).
- Keep unit tests to the XML files and the texts. Do not split the code only to test it without the game.

## Conventions

- Code, comments, docs and commits are in English.
- The English texts of defs are in `Defs/`, and the others in `Languages/English/`. The French ones are in `Languages/French/`. Change both languages in the same commit.
- Keep `README.md` to what players need to know.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): message`, one intention per commit, no body.
- Versions follow [Semantic Versioning](https://semver.org/). While the version is 0.x, a breaking change only raises the minor version.
- Never add a `Co-Authored-By` trailer or any other Claude attribution to commit messages or pull request descriptions.
- Only commit when the user asks.

## Development

@CONTRIBUTING.md
