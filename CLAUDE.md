# REROOT — Claude guide

First-person 1-4 player co-op tree chopping game (Unity, Netcode for GameObjects, host-authoritative). Playing alone is the same `CoopScene` with the host alone. Chop trees, carry wood in a backpack to the grinder, earn team money, buy team upgrades. Portfolio piece, aiming for a Steam release (overseas too).
Unity 6000.3, URP 3D (Universal Renderer, Forward+), New Input System, VContainer, UniTask, R3, Netcode for GameObjects + Unity Relay, Newtonsoft JSON.
- Our assets: `Assets/_Project/`, scripts: `Assets/_Project/Scripts/`
- Docs: `Docs/` — game design [Docs/GAME_DESIGN.md](Docs/GAME_DESIGN.md), structure [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md), code [Docs/CODE_CONVENTION.md](Docs/CODE_CONVENTION.md), git [Docs/GIT_CONVENTION.md](Docs/GIT_CONVENTION.md), co-op design `Docs/specs/2026-12-03-coop-first-person-redesign-design.md`, nature/map art [Docs/자연물 설계의 기본 원리.md](<Docs/자연물 설계의 기본 원리.md>), textures [Docs/텍스쳐관련 기본 가이드라인.md](<Docs/텍스쳐관련 기본 가이드라인.md>)
- **Write replies, code comments and commit messages in Korean.** In-game UI text is written in English and translated through `LocalizationTable` (English / Korean, picked in the main screen's Settings).
- Do the Unity editor work yourself (edit scene/prefab YAML, or run editor code in batch mode with Unity closed); don't hand the user a menu to run. Ask the user only for things that need them (Unity Cloud link, sign-in, play-testing).

## Rule #1: never rebuild existing systems

Do NOT create new save, upgrade, stat, scene loading, object pool, sound, localization, settings or network connection systems.
They exist in `Scripts/Core`, `Scripts/Upgrade`, `Scripts/Audio`, `Scripts/Tree`, `Scripts/Coop`. Read [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md) before coding and build on it.

| Need | Use |
|---|---|
| Save now / reset save | `ISaveService` (`SaveService`, Root); saves language, volume and the co-op host save (`ICoopWorldStore` / `CoopWorldStore`, Root, `SaveData.CoopWorld`: team money, seeds, upgrade levels, prestige count, trees felled). `CoopWorldSaver` in `CoopScene` auto-saves it every `CoopSettings.AutoSaveSeconds` and after purchases / REROOT; `LeavePresenter` saves before leaving. No slots; the connect window shows Continue (host with the save) and New Game when the save has progress (`ICoopWorldStore.HasProgress`), else just Host. New Game asks first, then `ICoopWorldStore.ResetWorld()` empties only the game part of the save (language and volume stay) and hosts. The forest is saved too (`ForestSaveData` in `CoopWorldData.Forest`: seed, layout version, compressed felled bits, damaged HP; a different `CoopSettings.ForestLayoutVersion` starts a fresh forest and keeps money/upgrades); floor wood, backpacks and grinder are not saved |
| Make something saveable | implement `ISaveable`, add a property to `SaveData`, register in `RootLifetimeScope` |
| Scene change | `ISceneLoader.LoadAsync(SceneId)` (saves first; `SceneId`: Title / Coop) |
| Language (English / Korean) | `ILocalizationService` (`LocalizationService`, Root, saved): pass the English text, get the current language (`Text`, `Format`); entries in `Data/Localization/LocalizationTable_01_Default`; fixed texts get a `LocalizedText` component bound by their view (`LocalizedText.BindAll`) |
| Settings (volume) | `ISettingsService` (`SettingsService`, Root, saved), changed in the shared `SettingsPanel` (prefab `Prefabs/UI/SettingsPanel`, `SettingsPresenter`) from the main screen and the co-op ESC menu |
| Co-op connect / leave | `IConnectionService` (`RelayConnectionService`, Root, with the Root `NetworkManager` prefab `Prefabs/Core/NetworkManager`, scene management on; Unity Relay join codes, needs the project linked to Unity Cloud): `StartHost`, `StartClient(code)`, `Shutdown`, `OnConnected`, `OnDisconnected(reason)`, `JoinCode`, `IsHost`; the connect window is on the main screen (`ConnectPresenter` in `TitleLifetimeScope`); `CoopSessionFlow` (Root, `ICoopSession`) opens `CoopScene` through NGO when the host connects (clients follow) and returns to the title with the reason on disconnect; players are spawned by `CoopPlayerSpawner` after the scene loads; the ESC menu (centered: Continue, Settings, Leave, masked join code with Show / Copy, never on the HUD) is `LeavePresenter`; the cursor and menu state is `ICoopCursor` (`CoopCursorLock`, windows like the Tab panel use `OpenWindow` / `CloseWindow`; the REROOT screen uses `OpenFixedWindow` so ESC still opens the menu over it) |
| Loading screen (while joining) | `ILoadingGate` / `ILoadingReporter` (`LoadingGate`, Root, pure): `LoadingScreenPresenter` (Root) opens the `LoadingScreen` prefab (`REROOT/Build Loading Screen`, "Loading..." only) on `OnConnected` and closes it on disconnect; in `CoopScene` `CoopLoadingReporter` closes it once the local player exists and the forest is synced (`IForestSync`, `NetworkForest.IsSynced`); then `ControlsHintPresenter` shows the controls line at the HUD bottom for ~10 s (`ControlsHintView`, `REROOT/Coop/Build Controls Hint`) |
| Local player | `ILocalPlayer` (`LocalPlayerRegistry`, scene): `Player` is null with no session; HUD, lobby camera and cursor follow it |
| Team money | `ITeamMoney` (`TeamMoneySync`, scene NetworkObject): same value on every computer; the host writes it from `IWallet.Wood` (the team wallet) |
| Team upgrades, stats | `CoopLifetimeScope` registers `Wallet` (`IWallet`), `UpgradeService` (`IUpgradeService`) and `StatService` (`IStatService.Evaluate(StatType, baseValue)`) with `UpgradeCatalog_02_Coop` (loaded from the host save when hosting); `ITeamUpgrades` (`TeamUpgradeSync`, scene NetworkObject): clients request purchases, the host buys and shares levels; Tab opens `CoopUpgradePanel` anywhere (`CoopUpgradePresenter`; its last Seeds tab buys seed upgrades any time too); `UpgradeData.Currency` Wood = team money (Tab panel, reset by REROOT), Seed = seeds (`RerootPanel`, kept) |
| REROOT (team prestige), seed window | `ICoopRun` (`CoopRunSync`, scene NetworkObject, rules in `CoopRunLedger`, numbers in `RerootSettings`): host-only REROOT resets money, Wood upgrades, floor wood, backpacks, grinder and forest, keeps seeds; `RerootPresenter` opens `RerootPanel` for everyone, Start is host-only; owning every seed upgrade locks REROOT (final forest) and felling every forest tree (`CoopSettings.ForestTreeCount` = `TreeGoal` − 1) clears the forest (`CoopRunState.Cleared`: mist and its invisible wall open), then hitting the world tree (the 1,000,000th tree, `WorldTreeSync`, players × 10 hits with base stats and no skills inside its zone) starts the seed-planting cinematic (`CoopRunState.Planting`, `EndingCinematicPresenter` on every computer from server time: fade, the last hitter plants a seed, sprout, green ring, then credits (`CreditsPresenter`, ~40 s; ESC during credits is a skip vote, `CreditsSkipSync`, all connected players skip it; the save counts the ending as seen once credits start); numbers in `EndingSettings`), then the host ends the run (`CoopRunState.Ended`, `EndingPresenter` opens `EndingPanel` with play time and REROOT count) |
| Swing skills | `ISwingSkill` (`SplinterSkill`, `LightningSkill`, `AxeThrowSkill`, server only) get a `SwingContext` from `FirstPersonAttack`; every hit goes through `ServerHitDealer`; effects on all screens through `SkillEffects` (scene NetworkObject, RPC) |
| Axe in hand (tiers) | `IAxeTier` (`AxeTierSource`, `CoopLifetimeScope`, reads `StatType.AxeTier` from the axe buy cards) + `AxeSkinView` on every axe socket (FP arms, body, crew, `ThrownAxeView`); models and offsets (relative to the rustic axe) in `AxeSkinSettings` |
| Tutorial quest | `ITutorial` (`TutorialSync`, scene NetworkObject; rules in `TutorialLedger`, steps in `TutorialSettings_01_Default`): one team tutorial (fell trees → feed the grinder → buy an upgrade), the host counts and pays team money per step, progress saved in `CoopWorldData.TutorialStep`/`TutorialProgress` (late joiners see the current step); shown top right by `TutorialPresenter` on `CoopHud` |
| Crew (hired AI lumberjacks) | `CrewDirector` (server entry point: spawns `Prefabs/Coop/CrewWorker` to match the `CrewCount` stat, max `CrewSettings.MaxCrew`, only while `Playing`/`Cleared`; dev menu `REROOT/Dev/Crew +1`/`-1`), `CrewWorker` (server-moved NetworkObject; decisions in pure `CrewBrain`, tree choice in `CrewTreeFinder`/`CrewTargetPicker`: the free tree nearest the worker; swings at attack speed × `CrewSettings.SwingSpeedRatio` × (`CrewEfficiency` / base efficiency) (`CrewMath.SwingRatio`; work-speed upgrades only speed up swings), each swing deals damage × base efficiency / ratio (half a player hit) with the fraction carried (`CrewMath.TakeDamage`); shares damage, attack speed, attack range, move speed and backpack, no skills), `ICrewRoster` (`CrewRoster`: members and tree reservations, attacker ids from `CrewIds`); crew-felled wood goes to the crew backpack (`FellerRoute`), root recall and REROOT include the crew; upgrades in the Crew tab (`UpgradeCategory.Crew`) |
| Trees and forest sync | `IForest` (`Forest`, plain class in `CoopLifetimeScope`): exactly `CoopSettings.ForestTreeCount` (999,999; the world tree is the 1M-th) trees as data, by index (`ForestGrid` slots, `ForestPlacement` from seed, `ForestState` felled bits + damaged HP); laid out from `StageData` (`CoopSettings.TreeLayoutStage`); `TreeSpawner` only takes the trees near the viewer out of `TreePool` as objects (`Trees` is view-only), `ForestInstanceRenderer` draws the rest up to `ForestRenderSettings.ViewDistance` with GPU instancing, fog hides beyond; `NetworkForest` (scene NetworkObject): host seed, index hits, restore from the host save, chunked join snapshot (`ForestSnapshotAssembler`); trees are hit through `ServerHitDealer.DealTree`; do not add another tree spawner |
| Wood on the floor, backpack, grinder | `IWoodChunkSpawner` (`WoodChunkSpawner`, server only: a felled tree's wood goes straight into the backpack of whoever hit it last (`TreeFellerLedger`, written by `ServerHitDealer`), even past its capacity; floor chunks only when that player left; a full backpack's swings deal no damage and show a HUD notice), `PlayerBackpack`, `GrinderMachine` (`IGrindZone`, feed into `GrinderHopper` (no limit, count shown on the front by `GrinderCountView`) then grind; recall and warp use `ServerAdd`); wood recall `WoodRecaller` (server entry point: every `RecallInterval` seconds moves `RecallRatio` of every backpack into the grinder; math in `WoodRecall`); wood warp (Q) `PlayerWarp` on the player prefab, shown as the HUD slot `WarpSlotView` (`WarpSlotPresenter`, cooldown shade from `WarpSlotMath`, `REROOT/Coop/Build Warp Slot`); networked prefabs get `InjectingPrefabHandler` pools from `CoopNetworkBootstrap`; scene NetworkObjects are matched by NGO scene management (nothing to register) |
| Something the axe can hit | implement `IDamageable` (`ServerHitDealer.Deal`; hits go through the server like `NetworkForest`); trees are not `IDamageable`, they are hit by forest index |
| Sound | `IAudioService` (`AudioPlayer`, Root; volume from settings via `AudioSettingsBinder`), clips and 3D distances in `SoundLibrary`; `PlaySfx` (2D) / `PlaySfxAt` (3D at a position); co-op sounds are chosen in `CoopSoundPresenter` (`CoopLifetimeScope`), title music in `TitleSoundPresenter` |
| UI | view interfaces in `UI/Views/`, a presenter per screen registered as an entry point in the scene's LifetimeScope |

- Missing a feature? Don't build a look-alike. **Tell the user first: "existing code needs this feature added".**
- Keep the two-level DI: things that survive scene changes go in `RootLifetimeScope` (prefab `Prefabs/Core/RootLifetimeScope`, registered in `Settings/VContainerSettings`); scene-only things go in the scene's LifetimeScope (`TitleLifetimeScope`, `CoopLifetimeScope`).
- Keep `VContainerSettings.DisableScriptModifier = true`. Otherwise VContainer overwrites new `*LifetimeScope.cs` files with an empty template. It can still happen to files created outside the editor: check a new scope file after Unity imports it and rewrite it if emptied.
- Scenes (`Assets/_Project/Scenes/`): `TitleScene` (main screen, first in Build Settings, built by `REROOT/Build Title Scene`; `Play` → connect window (host / join code) → `CoopScene`, `Settings`, `Quit`; code in `Scripts/Title/`) and `CoopScene` (the game; entered only while connected; leaving or a disconnect returns to `TitleScene`; code in `Scripts/Coop/`).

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
- Upgrade descriptions show values as %: a Flat upgrade is written as % of the stat's base value (base damage 1, +1 → "+100% damage"; backpack 200, +50 → "Backpack +25%"). If a base value changes, recompute the %.
- New upgrade = `UpgradeData` in `Data/Upgrades/Coop/` (seed upgrades in `Seed/`) added to `UpgradeCatalog_02_Coop` (the next tier of the same upgrade takes the previous tier as prerequisite), and given a `Category` (its tab; wood upgrades only), then `REROOT/Coop/Build Upgrade Panel` (rebuilds `CoopUpgradePanel` as tabs of cards; seed upgrades: `Build Reroot Panel` rebuilds `RerootPanel`; each branch going up one cell at a time, the seed tree scrolls sideways) and `REROOT/Validate Upgrade Tree`. No code change. New stat = new `StatType` added at the end (values are stored by number in assets) + `Evaluate` at the use site.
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

- REROOT constraints still win: first-person camera at eye height (silhouettes and trunks must read up close and from across the clearing), 120+ fps with the whole forest on screen (prefer opaque low-poly over many alpha cards, keep GPU instancing working), and the Rule #1 systems (`Forest` / `ForestPlacement` place trees, `TreeSpawner` + `ForestInstanceRenderer` show them; extend them rather than adding a new spawner).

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
