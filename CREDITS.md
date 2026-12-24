# Credits and licences

## What the MIT licence covers

The [MIT licence](LICENSE) covers Heartwood Defense's own source code and
configuration — everything under `Assets/Scripts`, `Assets/Editor`,
`Assets/Prefabs`, `Assets/Scenes`, `Assets/Materials`, `Assets/Animations`,
`Assets/Art` and `ProjectSettings`.

Third-party art, audio, fonts and SDKs bundled in this repository keep their own
licences. They are listed below, pack by pack.

## 3D art

| Pack | Author | Licence |
| --- | --- | --- |
| [KayKit Adventurers Character Pack](https://kaylousberg.itch.io/kaykit-adventurers) | Kay Lousberg | CC0 1.0 |
| [KayKit Character Pack: Skeletons](https://kaylousberg.itch.io/kaykit-skeletons) | Kay Lousberg | CC0 1.0 |
| [Castle Kit](https://kenney.nl/assets/castle-kit) | Kenney | CC0 1.0 |

Crediting Kay Lousberg is optional under CC0, but the packs carry most of this
game's visual identity, so it is offered gladly.

## UI and fonts

| Asset | Author | Licence |
| --- | --- | --- |
| [UI Pack: Adventure](https://kenney.nl/assets/ui-pack-adventure) | Kenney | CC0 1.0 |
| [Luckiest Guy](https://fonts.google.com/specimen/Luckiest+Guy) | Astigmatic | Apache License 2.0 |
| TextMesh Pro | Unity Technologies | Unity Companion License |

## Audio

Sound effects are CC0 1.0, sourced through the
[Open Game SFX Index](https://github.com/Mcamento8/open-game-sfx-index).
Upstream authors are Kenney (impact, interface and RPG audio) and OpenGameArt
contributors (battle, RPG and level-up packs). Full details in
`Assets/Audio/SFX/License.txt`.

## SDKs

| SDK | Author | Licence |
| --- | --- | --- |
| [Firebase Unity SDK](https://firebase.google.com/docs/unity/setup) | Google | Apache License 2.0 |
| [External Dependency Manager for Unity](https://github.com/googlesamples/unity-jar-resolver) | Google | Apache License 2.0 |

## Not included in this repository

**Low Poly Nature Pack Lite** by Augusto Micheli Debard supplies the trees,
bushes, rocks and flowers that decorate both levels. It is distributed through
the Unity Asset Store, whose EULA does not permit redistributing assets in
source form - this restriction applies to free assets too. So the pack is
excluded from version control via `.gitignore`.

Clone the repo and both levels load and play correctly, but the scenery will be
missing. To restore it:

1. Grab [Low Poly Nature Pack Lite](https://assetstore.unity.com/packages/3d/environments/landscapes/low-poly-nature-pack-lite-288596) from the Unity Asset Store (free).
2. In Unity, open **Window > Package Manager > My Assets**, then import it into
   `Assets/Low Poly Nature Pack Lite`.

The pack carries its own `.meta` files, so the GUIDs the scenes reference are
restored on import and every prop snaps back into place. No manual fix-up.
