# Heartwood Defense

A low-poly 3D tower defense game for Android, built in Unity 6. Skeletons march a
forest path toward your camp, you spend gold on towers to stop them, and your best
run goes up on a global leaderboard.

![Main menu](Screenshots/01-main-menu.png)

![Unity](https://img.shields.io/badge/Unity-6000.5.1f1-black?logo=unity)
![Platform](https://img.shields.io/badge/platform-Android%20arm64-brightgreen)
![Render pipeline](https://img.shields.io/badge/render-URP-blue)
![License](https://img.shields.io/badge/code-MIT-yellow)

## Download

Grab the latest APK from the [Releases page](https://github.com/mhd-Hammad/HeartwoodDefense/releases/latest).

Requires Android 8.0 (API 26) or newer on a 64-bit device. The build is signed with
a debug key, so Android will warn you about installing from an unknown source.

## Gameplay

You start each level with **220 gold** and **100 camp health**. Six waves of skeletons
follow a fixed path from their spawn gate to your camp. Every skeleton that reaches
the camp costs you health; losing all of it ends the run. Kills pay gold, and gold
buys more towers.

Build plots sit along the path, marked with signposts. Tap one to open a radial menu
and pick a tower. Level 2 stays locked until you win Level 1.

### Towers

| Tower | Projectile | Role |
| --- | --- | --- |
| Archer | Arrow | Cheap, fast single-target damage |
| Mage | Bolt | Pierces armour |
| Artillery | Boulder | Slow, heavy, splash damage |

Each tower is tuned on six axes: gold cost, damage, range, shots per second, splash
radius and armour piercing. The base tower costs 70 gold and fires 1.1 shots per
second for 9 damage at 11 units of range; each prefab adjusts from there.

### Enemies

Four skeleton types — Grunt, Scout, Brute, and a Boss Brute with 700 health that
closes out the final wave.

### Quality of life

- Hint bubbles walk first-time players through placing a tower
- A leak warning fires when an enemy is about to reach the camp
- Gold reward popups show what each kill paid
- Pinch or scroll to zoom the camera
- Pause, sound toggle, and an instructions screen
- Clearing a wave early banks the leftover time

## Screenshots

| Level 1 | Level 2 |
| --- | --- |
| ![Level 1 build menu](Screenshots/02-level01-build-menu.png) | ![Level 2 build menu](Screenshots/05-level02-build-menu.png) |
| ![Level 1 battle](Screenshots/03-level01-battle.png) | ![Level 2 battle](Screenshots/06-level02-battle.png) |

Level 1 runs along an open S-curve. Level 2 wraps the path into a loop, so towers
placed inside the ring cover two lanes at once.

![Towers firing on level 1](Screenshots/04-level01-towers.png)

## Online leaderboard

Scores are written to Cloud Firestore through the Firebase Unity SDK, with anonymous
authentication so nobody has to sign up. The main menu shows your best total across
both levels, and the leaderboard screen lists the global top scores.

If you fork this, point it at your own Firebase project: replace
`Assets/google-services.json` and `Assets/StreamingAssets/google-services-desktop.json`
with the files from your own console. The committed config refers to this project's
Firebase instance and its Firestore rules will reject writes from your build.

## Building from source

**You need** Unity `6000.5.1f1` with the Android Build Support module (including the
OpenJDK and Android SDK/NDK sub-modules).

```bash
git clone https://github.com/mhd-Hammad/HeartwoodDefense.git
```

1. Open the project in Unity Hub. First import takes a while — it rebuilds the
   `Library/` cache from scratch.
2. Import the missing nature pack (see below), or skip it and accept bare levels.
3. `File > Build Settings`, switch the platform to **Android**, then build.

For a headless build, `Assets/Editor/CommandLineBuild.cs` exposes a batch-mode entry
point:

```bash
Unity -quit -batchmode -projectPath . -executeMethod CommandLineBuild.BuildAndroid
```

### One asset pack is not in this repo

The trees, bushes, rocks and flowers come from **Low Poly Nature Pack Lite**, which
is distributed through the Unity Asset Store. Its EULA does not allow redistributing
assets in source form — free assets included — so the folder is gitignored.

Both levels load and play correctly without it; they just look bare. To restore the
scenery, download [Low Poly Nature Pack Lite](https://assetstore.unity.com/packages/3d/environments/landscapes/low-poly-nature-pack-lite-288596)
(free) and import it to `Assets/Low Poly Nature Pack Lite`. The pack ships its own
`.meta` files, so the GUIDs the scenes reference resolve on import and every prop
returns to its place without any manual fix-up.

## Project structure

```
Assets/
├─ Scripts/
│  ├─ Core/        game state, level path, audio, camera, leaderboard client
│  ├─ Enemies/     enemy behaviour and wave spawning
│  ├─ Defenses/    tower targeting and projectiles
│  ├─ Build/       build plots and purchase logic
│  ├─ UI/          HUD, menus, popups, hints
│  └─ VFX/         small visual helpers
├─ Prefabs/        towers, enemies, projectiles, UI, environment
├─ Scenes/         MainMenu, Level01, Level02
├─ Art/            textures, icons, generated level meshes
├─ Materials/      URP materials
├─ Animations/     animator controllers
├─ Audio/SFX/      CC0 sound effects
├─ Settings/       URP mobile and PC pipeline assets
├─ Editor/         batch-mode build script
└─ Firebase/       Firebase Unity SDK
```

Gameplay reads as a small set of singletons talking to each other: `GameManager`
owns gold and health, `WaveManager` drives spawning against `LevelPath`,
`EnemyRegistry` keeps the live enemy list that `Tower` queries for targets, and
`BuildManager` mediates purchases between `BuildPlot` and the UI.

## About this project

Heartwood Defense was built as a semester project for the Game Development course at
**COMSATS University Islamabad, Lahore Campus**, under the supervision of
**Sir Mohsin Mehdi**.

| | |
| --- | --- |
| Course | Game Development |
| University | COMSATS University Islamabad, Lahore Campus |
| Supervisor | Sir Mohsin Mehdi |
| Engine | Unity 6 (`6000.5.1f1`), Universal Render Pipeline |
| Target | Android arm64, API 26+, IL2CPP |

## Credits

The 3D characters, castle kit, UI pack and sound effects are CC0 work by Kay
Lousberg, Kenney and OpenGameArt contributors. Full attribution and per-pack licences
are in [CREDITS.md](CREDITS.md).

## Licence

The game's own code and configuration are MIT licensed — see [LICENSE](LICENSE).
Fork it, modify it, ship it. Bundled third-party art, audio and SDKs keep their own
licences, listed in [CREDITS.md](CREDITS.md).

---

<sub>Note on the commit history: the original development history was lost when the
cloud session holding it was deleted. The project source survived intact, and this
repository's history was reconstructed afterwards by committing the finished project
in logical stages. The commits reflect how the game is put together, not the order it
was originally written in.</sub>
