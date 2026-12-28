# Contributing

## Requirements

- RimWorld 1.7 with Biotech, to test the mod and to read the game's code. Building does not need the game.
- The .NET 10 SDK. On macOS with Homebrew: `brew install dotnet@10`.

## Build

```sh
dotnet build MechIdleShutdown.slnx -c Release
```

The mod's assembly is written to `1.7/Assemblies/MechIdleShutdown.dll`, which is not committed.

- Warnings fail the build: fix them rather than hiding them.
- The game's assemblies come from the `Krafs.Rimworld.Ref` package, which holds signatures only, so no game file is needed or committed.
- The version comes from `modVersion` in `About/About.xml`.
- Package versions are pinned in each project's `packages.lock.json`, and CI fails if it is out of date. After changing one on purpose, run `dotnet restore` and commit the lock file.

## Unit tests

```sh
dotnet test --solution MechIdleShutdown.slnx
```

They check what builds without any error but fails in game: the target of the patch, the names that the XML files and the code share, the textures and the translations. The behaviour depends on the game, so it is tested in game.

## Testing in game

Local mods go in the `Mods` folder of the game's install folder. On macOS with Steam, link the repository there, so each build is picked up on the next game start:

```sh
mods="$HOME/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods"
mkdir -p "$mods"
ln -s "$PWD" "$mods/MechIdleShutdown"
```

Remove any other copy of the mod from that folder first. If a `MechIdleShutdown` folder is already there, `ln` creates the link inside it, and the game keeps loading the old copy.

In development mode, the mod's settings (Options > Mod options > Mech Idle Shutdown) have an "Open the test tools" button. It only works in a game with a map. The window has a button for each test of [Docs/manual-tests.md](Docs/manual-tests.md), which sets up its situation and shows the expected result. The tests change the current game: use a test colony.

## Reading the game's code

The game's code is needed to check what the patch and the job giver rely on. Decompile only the types you need, outside the repository, and never commit the result.

1. Install the decompiler: `dotnet tool install -g ilspycmd`.
2. Decompile one type. On macOS with Homebrew and Steam:

   ```sh
   export DOTNET_ROOT=/opt/homebrew/opt/dotnet@10/libexec
   game="$HOME/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app"
   ~/.dotnet/tools/ilspycmd -t RimWorld.JobDriver_SelfShutdown "$game/Contents/MacOS/Assembly-CSharp.dll"
   ```

The game's XML files, such as its think trees, are in the `Data` folder next to `Mods`.

What has been learnt from them is written in [Docs/game-internals.md](Docs/game-internals.md).

## Changelog

[CHANGELOG.md](CHANGELOG.md) tells players what changes in each version, in simple words. Use one section per version, `## 1.2.3`, the newest first. It is also the version's release notes on GitHub.

Only write what players can notice: leave out documentation, tests, refactoring, the build and the test tools.

## Release

GitHub Actions builds a release when a version tag is pushed.

1. Run the [manual tests](Docs/manual-tests.md), and write their results in [Docs/test-results.md](Docs/test-results.md).
2. Check that `CHANGELOG.md` has a section for the new version, that the description in `About/About.xml` matches `README.md`, and that what `README.md` says about releases and tests is still true.
3. Set `modVersion` in `About/About.xml`, and commit it.
4. Tag that commit with the same version, and push it with the branch:

   ```sh
   git tag -a v1.2.3 -m "v1.2.3"
   git push --follow-tags
   ```

The workflow fails if the tag does not match `modVersion`, or if the changelog has no section for it. Versions 0.x are published as pre-releases.

## Commits

Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): message`, one intention per commit, no body.
