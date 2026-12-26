# silksong-health-bar

Enemy health bars for **Hollow Knight: Silksong**, for the native Linux build, with no separate mod loader to install.

The mod runs from inside this clone. There is no install step and no second copy: `just build` produces `out/`, and Steam's launch options point straight into it. Uninstalling is deleting the clone. Nothing is written into the game folder, and nothing is written outside your home directory.

This is a fork of [ShowDamage&HealthBar](https://github.com/jcx515250418qq/Silksong_HealthBar) by @小海 Xiaohai, cut down to health bars alone.

## What it does

- Hit a normal enemy and a red bar appears above it, showing `current/max`. It fades 1.5 seconds after the last hit.
- Hit something with more than 105 health and a wide bar appears at the bottom of the screen instead. It stays up while you are near the fight.
- The bar for an enemy you have not hit stays hidden, so nothing is spoiled and nothing clutters the screen.

## What was removed, and why

| Removed | Reason |
|---|---|
| BepInEx | The mod loads itself. See [How it works](#how-it-works). |
| The in-game config panel | It was mouse-driven, and the machine this was written for has no mouse and no graphical shell. |
| The config file, and all 40 settings | The upstream defaults are compiled in. There is nothing to configure and nothing to switch on. |
| Floating damage numbers | Not wanted. |
| Custom health bar textures | Off by default upstream, so the default look never used them. |
| Rounded corners | Upstream forced square corners whenever no custom texture was loaded, which was always. |
| The boss's name above the boss bar | It cost a journal lookup, a fuzzy name match, and a localization dependency, for a label. |
| Windows and macOS support | Not needed, and dropping them removed most of the launcher. |

## Requirements

- The **native Linux build** of Silksong on Steam, x86\_64.
- Nix with flakes, for the build toolchain. Nothing needs to be added to your system configuration.

Steam must _not_ be forcing a compatibility tool for Silksong. Under Proton the game is a Windows binary, and a Linux loader cannot reach it. The launcher detects this and says so rather than failing silently.

## Build

The compile needs Silksong's own UnityEngine assemblies, so it has to happen on the machine the game is installed on. Clone it somewhere under your home directory, so the Steam runtime container can see it.

```sh
git clone https://github.com/larry0x/silksong-health-bar
cd silksong-health-bar
just build
```

`just build` enters the Nix dev shell automatically (so the host only needs `nix` and `just`; if `direnv` is enabled, `.envrc` also loads the shell on `cd`), and finds the game by reading Steam's `libraryfolders.vdf`, so a game on a second drive is found too. If it cannot work the path out, it says where it looked; set `SILKSONG_MANAGED` to the `..._Data/Managed` folder and run it again.

The result is `out/`, which is the mod, ready to run.

```plain
out/
├── run.sh          -> ../runtime/run.sh
├── libdoorstop.so  -> ../third_party/libdoorstop.so
└── SilksongHealthBar.dll
```

Two of the three are symlinks back into the tracked tree, so there is only ever one copy of each. Editing `runtime/run.sh` changes what the next launch runs, with no rebuild in between.

Note that `nix develop` fetches the .NET SDK into the Nix store but does not root it there. A weekly `nix-collect-garbage --delete-older-than 30d` can remove it, and the next `nix develop` downloads it again.

## Set up Steam

Two things, under Silksong's **Properties**. `just setup` prints them both.

1. **General → Launch Options**. Run `just launch-option` and paste what it prints:

   ```plain
   /path/to/silksong-health-bar/out/run.sh %command%
   ```

   The path has to be absolute. Steam splits this string itself instead of handing it to a shell, so `~` is not expanded and `$HOME` is not substituted. It also depends on where the clone lives, so run `just launch-option` again if you ever move it.

2. **Compatibility**, override switched **off**, so Steam runs the native Linux build.

Launch the game. `just doctor` checks the install if something looks wrong.

If reaching Properties through Big Picture is awkward, the same field lives in `~/.local/share/Steam/userdata/<id>/config/localconfig.vdf`, under the entry for app `1030300`. Close Steam before editing it, or your change is overwritten on exit.

## Uninstall

Delete the clone, and clear Silksong's launch options in Steam. Leaving the launch options pointing at a script that is gone stops the game from starting at all.

To turn the mod off without deleting anything, clear the launch options alone.

## How it works

Unity Mono games can be entered through `LD_PRELOAD`, which is what Unity Doorstop does: it hooks the Mono runtime as it initializes and calls a method in an assembly of your choosing, before any game code runs. Doorstop is the one piece here that could not be written in C#, so it is the one binary this project vendors, unmodified, from its upstream release.

Everything above it is ours.

```plain
Steam launch options
  └─ run.sh
       ├─ refuses to continue if Steam is launching the Windows build
       ├─ splices itself back into Steam's bootstrap chain, immediately
       │  before the game binary, so LD_PRELOAD reaches the game and not
       │  Steam's 32-bit helpers
       └─ LD_PRELOAD=libdoorstop.so, DOORSTOP_TARGET_ASSEMBLY=<the mod>
            └─ the game starts, Doorstop hooks mono_jit_init_version
                 └─ Doorstop.Entrypoint.Start()        no Unity yet
                      └─ wait for Assembly-CSharp to load
                           └─ subscribe to three Unity events
                                └─ first one to fire creates the manager
                                     └─ manager scans for enemies 4x a second
```

The last step replaces what upstream did with Harmony. Upstream patched `HealthManager.Awake` to attach a bar the moment an enemy spawned; polling instead costs a scan every quarter second and removes a megabyte of third-party code from the boot chain. The delay never shows, because a bar stays hidden until its enemy is hit, and nothing spawns and gets hit inside a quarter of a second.

The mod's whole contact surface with the game is one type and one field, `HealthManager.hp`, both reached by reflection. So the build references only UnityEngine, which does not change when Team Cherry ships a patch, and a game update usually needs no rebuild at all.

## When something is wrong

Both the launcher and the mod append to `out/health-bar.log`. Read it with `just last-log`, or watch a launch live with `just log`. How far it gets says what broke.

| The log | What it means |
|---|---|
| No file at all | `run.sh` never ran. The launch options are wrong, or the path in them is not absolute. |
| `run.sh ... FAILED: Proton chain detected` | Steam is launching the Windows build. Turn off the compatibility override. |
| `run.sh ... exec`, then nothing | Doorstop did not inject. See below. |
| `loader entrypoint reached` | Doorstop worked. |
| `loader waiting for Assembly-CSharp` and no more | The game's assembly was never seen. Report this; it means the boot chain needs work. |
| `loader manager created via ...` | The mod is running. |
| `bars first bars attached: N of M` | Bars are being handed out. If you still see none, you have not hit anything yet. |

When it stops after `exec`, swap in Doorstop's verbose build, which reports what it found to stderr. `third_party/README.md` has the commands.

## After a Silksong update

Usually nothing. The mod does not reference the game's own assembly, so a patch that changes game code does not invalidate the build.

Rebuild if the game moves to a new Unity version, which can change the UnityEngine assemblies the mod is compiled against. `just build` is the whole procedure; the launch options keep pointing at the same place.

## Credits

The original mod, its bar design, and every default value the bars are drawn with are the work of **@小海 Xiaohai** ([Bilibili](https://space.bilibili.com/2055787437)), released under CC BY 4.0.

[Unity Doorstop](https://github.com/NeighTools/UnityDoorstop) by NeighTools, LGPL-2.1, is bundled unmodified and does the injection.

See [LICENSE](LICENSE) for the details.
