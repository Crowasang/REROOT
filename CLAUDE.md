# REROOT — Claude guide

Solo Unity game: front-facing quarter view (camera pitch 45°, no yaw, perspective) active-incremental tree chopping. Portfolio piece, aiming for a Steam release (overseas too).
Unity 6000.3, URP 3D (Universal Renderer, Forward+), New Input System, VContainer, UniTask, R3, Cinemachine 3, Newtonsoft JSON.
- Our assets: `Assets/_Project/`, scripts: `Assets/_Project/Scripts/`
- Docs: `Docs/` — game design (stages, currency, upgrades, prestige, ending) [Docs/GAME_DESIGN.md](Docs/GAME_DESIGN.md), structure [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md), code [Docs/CODE_CONVENTION.md](Docs/CODE_CONVENTION.md), git [Docs/GIT_CONVENTION.md](Docs/GIT_CONVENTION.md), nature/map art [Docs/자연물 설계의 기본 원리.md](<Docs/자연물 설계의 기본 원리.md>), textures [Docs/텍스쳐관련 기본 가이드라인.md](<Docs/텍스쳐관련 기본 가이드라인.md>)
- **Write replies, code comments and commit messages in Korean.** In-game UI text is written in English and translated through `LocalizationTable` (English / Korean, picked in the ESC menu).

## Rule #1: never rebuild existing systems

Do NOT create new managers, save, upgrade, stat, game flow, pause, scene loading, object pool, sound, localization or settings systems.
They exist in `Scripts/Core`, `Scripts/Upgrade`, `Scripts/Audio`, `Scripts/Tree`. Read [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md) before coding and build on it.

| Need | Use |
|---|---|
| Currency (wood, World Tree Seeds) | `IWallet` (`Wallet`, Root); an upgrade's `Currency` picks which one buys it |
| Prestige (REROOT) | `IPrestigeService` (`PrestigeService`, Root): run wood, condition (per-count required stage unlock + wood in `PrestigeSettings`), reset, damage multiplier per prestige (applied in `StatService`); permanent upgrades are Seed-currency `UpgradeData`; their passives (`AxeThrowSkill`, `LightningSkill`) hook `PlayerAttack.OnSwingHit`; the wood upgrade Splinter (`SplinterSkill`) hooks felled hits from `PlayerAttack.OnDamageDealt` |
| Upgrade level / cost / purchase | `IUpgradeService` (`UpgradeService`, Root) |
| Final stat value after upgrades | `IStatService.Evaluate(StatType, baseValue)` (`StatService`, Root) |
| Lifetime records | `IPlayerRecords` (`PlayerRecords`, Root) |
| Save now / reset save | `ISaveService` (`SaveService`, Root) |
| Make something saveable | implement `ISaveable`, add a property to `SaveData`, register in `RootLifetimeScope` |
| Scene change | `ISceneLoader.LoadAsync(SceneId)` (saves first) |
| Game phase (forest / result / upgrade skill tree) | `IGameStateMachine.ChangeState<T>()`, new phase = new `IGameState` class |
| Session start/end, result, timer | `ISessionService`, `ISessionTimer` |
| Pause | `IPauseService` (`IsPaused`, `Pause()`, `Resume()`); ESC opens `PausePanel` (resume, leave to upgrades, volume, language) |
| Language (English / Korean) | `ILocalizationService` (`LocalizationService`, Root, saved): pass the English text, get the current language (`Text`, `Format`); entries in `Data/Localization/LocalizationTable_01_Default`; fixed texts get a `LocalizedText` component bound by their view (`LocalizedText.BindAll`) |
| Settings (volume) | `ISettingsService` (`SettingsService`, Root, saved); `AudioManager` applies it |
| Trees on the map | `IForest` (`TreeSpawner` + `TreePool`), mixed per stage by `StageData` (`Data/Stages/`) |
| Stage unlock / selection | `IStageService` (`StageService`, scene): unlock = the stage's unlock `UpgradeData` level (stages 4/6/8 also need prestiges: `UpgradeData.RequiredPrestiges`; every stage unlock also needs the previous stage open: `StageUnlockOrder`; both checked by `UpgradeState`), picked in the upgrade screen (◀ ▶ or the stage list window) |
| Something the axe can hit | implement `IDamageable` |
| Player from outside | `IPlayerSpawner` → `IPlayerControl` (`PlayerController` facade) |
| Co-op connect / leave | `IConnectionService` (`RelayConnectionService`, Root, with the Root `NetworkManager` prefab `Prefabs/Core/NetworkManager`, scene management on; Unity Relay join codes, needs the project linked to Unity Cloud): `StartHost`, `StartClient(code)`, `Shutdown`, `OnConnected`, `OnDisconnected(reason)`, `JoinCode`, `IsHost`; the connect window is on the main screen (`ConnectPresenter` in `TitleLifetimeScope`); `CoopSessionFlow` (Root, `ICoopSession`) opens `CoopScene` through NGO when the host connects (clients follow) and returns to the title with the reason on disconnect; players are spawned by `CoopPlayerSpawner` after the scene loads; the Leave button is `LeavePresenter` (do not reuse `PausePanel`/`IPauseService`, they stop game time) |
| Co-op local player | `ILocalPlayer` (`LocalPlayerRegistry`, scene): `Player` is null with no session; HUD, lobby camera and cursor follow it |
| Co-op team money | `ITeamMoney` (`TeamMoneySync`, scene NetworkObject): same value on every computer; the host writes it from `IWallet.Wood` (the co-op team wallet) |
| Co-op team upgrades | `CoopLifetimeScope` registers its own `Wallet`/`UpgradeService`/`StatService` with `UpgradeCatalog_02_Coop` (not saved yet, reset when hosting); `ITeamUpgrades` (`TeamUpgradeSync`, scene NetworkObject): clients request purchases, the host buys and shares levels; Tab opens `CoopUpgradePanel` anywhere (`CoopUpgradePresenter`); co-op stats `BackpackCapacity`, `GrindSpeed`, `MoneyPerWood` |
| Co-op forest sync | `NetworkForest` (scene NetworkObject): host seed, hits and snapshot over `IForest`; do not add another tree spawner |
| Co-op wood on the floor | `IWoodChunkSpawner` (`WoodChunkSpawner`, server only); networked prefabs get `InjectingPrefabHandler` pools from `CoopNetworkBootstrap`; scene NetworkObjects are matched by NGO scene management (nothing to register) |
| Camera / map bounds | `ICameraController` / `IMapBoundary` |
| Sound | `IAudioService` (plays), `AudioManager` (decides what to play), clips in `SoundLibrary` |
| UI | view interfaces in `UI/Views/`; always-on screens wired in `UIManager`, phase screens opened by their state |

- Missing a feature? Don't build a look-alike. **Tell the user first: "existing code needs this feature added".**
- Keep the two-level DI: things that survive scene changes go in `RootLifetimeScope` (prefab `Prefabs/Core/RootLifetimeScope`, registered in `Settings/VContainerSettings`); scene-only things go in the scene's LifetimeScope (`GameLifetimeScope`; `CoopLifetimeScope` for `CoopScene`).
- Keep `VContainerSettings.DisableScriptModifier = true`. Otherwise VContainer overwrites new `*LifetimeScope.cs` files with an empty template. It can still happen to files created outside the editor: check a new scope file after Unity imports it and rewrite it if emptied.
- Scenes (`Assets/_Project/Scenes/`): `TitleScene` (main screen, first in Build Settings, built by menu `REROOT/Build Title Scene`; `Play Together` → connect window (host / join code) → `CoopScene`, `Settings`, `Quit`; code in `Scripts/Title/`), `GameScene`, `EndingScene` and `CoopScene` (entered only while connected; leaving or a disconnect returns to `TitleScene`). `CoopScene` is the first-person 1-4 player co-op mode (the game's next direction, code in `Scripts/Coop/`, `CoopLifetimeScope`, Netcode for GameObjects, host-authoritative; design in `Docs/specs/2026-12-03-coop-first-person-redesign-design.md`); the quarter-view `GameScene` stays (`SceneId`: Title / Game / Ending / Coop).
- Game flow: `ForestState` → `ResultState` → `UpgradeState` (skill tree) → `ForestState`; REROOT in the upgrade screen → `PrestigeState` (seed skill window) → `UpgradeState`; buying the catalog's `EndingUpgrade` loads `EndingScene` (the catalog has no `EndingUpgrade` for now; it comes back as the world tree stage unlock).

## Code convention ([Docs/CODE_CONVENTION.md](Docs/CODE_CONVENTION.md))

| Target | Rule | Example |
|---|---|---|
| Fields, locals, parameters | `_camelCase` | `_moveSpeed`, `_damageAmount` |
| Classes, methods, properties | `PascalCase` (interfaces `I` prefix) | `TreeSpawner`, `TakeDamage()` |
| Constants | `UPPER_SNAKE_CASE` | `CURRENT_VERSION` |
| Async methods | `Async` suffix | `FallAsync()` |

- **No `Update` / `FixedUpdate` / `LateUpdate` (VContainer `ITickable` too).** Input: Input System `performed` events. Value changes: R3 subscriptions. Waiting: UniTask. Smooth changes: DOTween. Truly per-frame work (physics movement): R3 `Observable.EveryUpdate()` / `EveryUpdate(UnityFrameProvider.FixedUpdate)` with `.AddTo`. One exception, co-op server work (grinding): Netcode `NetworkManager.NetworkTickSystem.Tick` event, subscribed on spawn and removed on despawn.
- SOLID, no god objects, no singletons, no `FindObjectOfType`. Take other scripts as interfaces through VContainer constructor injection (or `[Inject]`).
- R3: expose read-only. UniTask: pass a `CancellationToken` (no coroutines, no `async void`).
- `///` summary on public methods when useful. TODO format: `// TODO: 내용 (작성자)`.
- Balance numbers live in ScriptableObjects (`Data/`), never hard-coded; don't change SO values at runtime.
- On-screen text is English in code/prefabs with a Korean entry in `LocalizationTable_01_Default`: fixed texts get `LocalizedText`, code-written texts go through `ILocalizationService.Text`/`Format`. When an upgrade or stage name/description changes, update its table key too.
- New upgrade = new `UpgradeData` asset (with prerequisites) added to `UpgradeCatalog_01_Default` + an `UpgradeNode` placed in the `Prefabs/UI/UpgradeTreePanel` prefab, then run `REROOT/Validate Upgrade Tree`. No code change. Co-op upgrade = `UpgradeData` in `Data/Upgrades/Coop/` added to `UpgradeCatalog_02_Coop` (the next tier of the same upgrade takes the previous tier as prerequisite), then `REROOT/Coop/Build Upgrade Panel` (rebuilds `CoopUpgradePanel`, each branch going up one cell at a time) and `REROOT/Validate Upgrade Tree`. New stat = new `StatType` + `Evaluate` at the use site.
- Logic gets EditMode tests in `Scripts/Editor/Tests/` (write the failing test first). Co-op network behaviour can't be EditMode-tested: pull the calculation into a pure class (`Backpack`, `HitRateLimiter`, ...) and test that.
- Frequently created/destroyed objects: object pool, not `Instantiate/Destroy`.
- File name = type name, one top-level type per file. Asset names: `Type_00_Name` (e.g. `Tree_01_WeepingWillow`).
- Performance target: 120+ fps.
- Check Unity has no errors before committing.

## Assets

- VARCO-generated or external assets go only in `Assets/_Project/Art/Varco/` (gitignored). Blender sources and raw downloads go in `ArtSource/` at the repo root (gitignored).
- Optimize high-poly models in Blender before importing.
- VARCO 3D: always work in a new flow (the user's "REROOT" flow); never modify the user's other flows.
- Move files inside Unity, or move the `.meta` file together with the asset.

### Map and nature art (VARCO generation, Blender optimization)

Before generating or optimizing trees, rocks, terrain, foliage or their textures, read [Docs/자연물 설계의 기본 원리.md](<Docs/자연물 설계의 기본 원리.md>) (shapes, placement) and [Docs/텍스쳐관련 기본 가이드라인.md](<Docs/텍스쳐관련 기본 가이드라인.md>) (PBR values, weathering). Apply them at each step:

| Step | Check |
|---|---|
| VARCO prompt | Name the silhouette: conifer = straight trunk + cone + drooping branches; broadleaf = Y-split trunk + round irregular canopy; wind-bent = all branches one way. Trunk flares at the base (root buttress); branches get thinner as they split. Rocks: rock type decides the shape (sedimentary = horizontal layers, igneous = sharp vertical faces, metamorphic = bent bands); ~70% flat faces, ~20% sharp edges, ~10% cracks. Never potato-round rocks. |
| Blender optimization | Keep the silhouette while reducing polys. Sculpt every side of a rock differently so one asset reads as several when rotated/flipped. Foliage cards: transfer normals from a sphere around the canopy. Paint vertex color trunk (0) → branch tips (1) for wind. |
| Textures | Metallic is 0 or 1 only (painted or rusted metal = 0). Albedo stays in sRGB 30–240 (no pure black/white). Vary roughness across the surface; that matters more than albedo detail. Don't bake strong AO into albedo. Keep texel density consistent with object size. Weathering order: base → paint → edge wear/polish → rust → dirt/streaks/ground dust. |
| Placement in Unity | Cluster instead of a uniform grid; layer big tree → bush → fern → grass/moss → leaves. Put grass and small props at rock bases, tree roots and path edges. Vary scale (±20%), rotation, tilt and tint per instance. Ground objects with contact props (pebbles, leaves) and darker/wetter bases; cliffs need a top slope → steep rock → talus pile, never a 90° wall on flat ground. Terrain material by slope: >45° exposed rock, gentle = dirt/grass, hollows = gravel/leaves. |

- REROOT constraints still win: front-facing quarter-view camera (silhouettes must read from 45° above, facing +Z), 120+ fps with about 1,000 trees on screen (prefer opaque low-poly over many alpha cards, keep GPU instancing working), and the Rule #1 systems (`TreeSpawner` / `ForestLayout` place trees; extend them rather than adding a new spawner).

## Docs (`Docs/`)

- Write docs in Korean: short sentences, tables for lists of classes and rules. Use real names only and check they still exist.
- Keep docs in sync with code in the same PR as the code change, in a separate `doc:` commit. Structure changes (manager, service, state, saveable, view, scene, registration) → `ARCHITECTURE.md`; folder or code rule changes → `CODE_CONVENTION.md`; git/PR flow → `GIT_CONVENTION.md`.
- When a rule in `Docs/` changes, update the matching line in this file too (and the reverse).
- The repo is public: no other projects' documents, team members' names, or private info.

## Git convention ([Docs/GIT_CONVENTION.md](Docs/GIT_CONVENTION.md))

- Branches: `main` (stable), `dev` (integration). Always branch from `dev`, one branch per task: `feat/name`, `fix/name`, `doc/name` (lowercase, hyphens, e.g. `feat/upgrade-ui`).
- Commits: `feat: 한글 내용`, `fix: 한글 내용`, `doc: 한글 내용` (space after colon, Korean, one task per commit). Asset and balance changes are `feat`.
- **Merge through a PR:** push the branch, open a PR into `dev` (Korean title and description), merge on GitHub, then delete the branch (local and remote). `main` merges only from `dev` by PR.
- **Commit, push and open PRs only when the user asks.** Once a requested PR is open, merge it right away if it has no conflicts and no failing checks (don't wait for a separate "merge"), then delete the branch. If there is a conflict or a failing check, don't merge; tell the user.
- Never commit: `ProjectSettings` changes (if one is truly needed for the game to run, tell the user and commit it separately only with their OK), `Art/Varco/`, `Assets/Resources`, `ArtSource/` (assets are shared separately), DOTween / NuGet plugin folders (`Assets/Packages/`, restored from `packages.config`).
- Don't edit the same scene on two branches at once; experiment in a test scene.
- Tell the user before entering play mode for a test.
