# Jump High

A 3D mobile action game made in Unity 6 (6000.6.0f1, URP) for Android, landscape.
An escaped prisoner fights through abandoned places full of zombies: kill every monster in the stage
to open the exit door, jump over pits and moving obstacles, and finally defeat the demon boss.

Course project: Game Development Fundamentals, Narxoz University (weeks 8–13).
Author: Akzhol Nurtai.

## Screens
- **Main Menu**: title, Play, Settings, How to play, Quit
- **Level Select**: locked / unlocked stages, best score, Reset progress (with a confirm window)
- **Settings**: player name, colour, Music and SFX sliders, fullscreen
- **HUD**: hearts, skull + monsters left, timer, pause button, joystick, JUMP and FIRE, FPS counter
- **Pause**: Resume, Restart, Menu, Effects ON / OFF (time stops, music gets quiet and muffled)
- **Win**: Victory, Menu

## Mobile UI
- Canvas Scaler: Scale With Screen Size, 1920 × 1080, Match = 1 (landscape)
- Every element anchored to its corner / edge / centre; full-screen panels stretched
- Buttons and text inside a SafeArea panel (`Assets/Script/SafeArea.cs`)
- Big touch targets (buttons 120 px high or more)

## How to run
1. Open the folder in Unity Hub (Unity 6000.6.0f1).
2. Open `Assets/Scenes/MainMenu.unity` and press Play.
3. Android build: **Build → Android APK** → `D:/unity/Builds/JumpHigh.apk`.

## Controls
| Control | Action |
|---|---|
| Joystick (bottom-left) / WASD, arrows | Move |
| Swipe on the screen / mouse | Turn the camera |
| FIRE / right mouse button | Shoot (where the camera looks) |
| JUMP / Space | Jump |
| II (top-right) / Esc | Pause |
| Pause → Effects / J | Effects ON / OFF |

## Stages
| # | Stage | Scene | Monsters | Obstacles | Time |
|---|---|---|---|---|---|
| 1 | Dead Street | Stage1 | 3 Ghouls | barriers, crates, sliding block, spinning pipe, chemical spill | 150 s |
| 2 | Rust Factory | Stage2 | 4 Ghouls, 2 Spitters | chemical spills, 2 spinning pipes, sliding block, raised floor, falling debris | 200 s |
| 3 | Metro Tunnel | Stage3 | 3 Ghouls, 2 Spitters, 1 Brute | pits (fall = death), plank bridge, sliding block, spinning pipe, darkness | 220 s |
| 4 | Ghost Hospital | Stage4 | 5 Ghouls, 3 Spitters, 2 Brutes | rooms with one door, glass spikes, chemical spills, 2 sliding blocks | 260 s |
| 5 | Monster Lair | Stage5 | demon boss + 2 Ghouls | fireball fans, falling rocks | 300 s |

Coins give extra score, hearts fall from the ceiling and heal you.

## Monsters (week 10)
| Monster | Looks like | Behaviour | Attack | Warning |
|---|---|---|---|---|
| Ghoul | Walker zombie | Patroller: patrol → chase → attack | hits up close | stops, turns red, wind-up sound |
| Spitter | Bloater zombie | Shooter: keep distance → aim → cooldown | spits toxic goo | red aim line + wind-up sound |
| Brute | Tank zombie | Charger: wind-up → dash → stunned | charges in a straight line | red lane on the floor + wind-up sound |
| Demon boss | | Boss | fireball fans, rocks from the sky | growl 0.6 s before, red mark under the rock |

Monsters see with distance → angle → raycast, walk on a NavMesh and never use the "Enemy" tag.

## Data and saves (week 11)
- Balance numbers live in `Assets/Data` (PlayerStats, ItemValues, BossStats, `Monsters/*`), not in scripts
- Stages: `Assets/Data/Stages/Stage_01..05` (LevelData), all linked from `Assets/Resources/GameConfig`; one LevelRunner builds any stage from its asset
- Progress + settings: `save.json` in `Application.persistentDataPath` (JsonUtility, written to `save.tmp` first, broken file → `save.broken.json` + defaults)
- Saved when a stage is cleared, when settings change, on pause / quit and when the app goes to background

## Sound (week 12)
- AudioMixer `Assets/Audio/MainMixer`: Master → Music → Soundtrack, Master → SFX; snapshots **Normal** and **Paused** (Soundtrack −14 dB + lowpass 700 Hz)
- Every AudioSource goes to a mixer group; music is played only by AudioManager (1 s crossfade, no restart between stages)
- 12 sound events, random pitch 0.92–1.08 and 2 clips for the common ones
- Monster attacks are heard before they land: wind-up sound at the start of the wind-up
- Settings: Music and SFX sliders in dB (Log10 × 20), saved in `save.json`
- All clips and volumes in `Assets/Resources/SoundLibrary.asset`

### Sound sources and licenses

**Made by me (CC0)** from simple waves and noise:

| File | Used for |
|---|---|
| `Assets/Audio/Music/menu_theme.wav` | menu + win music |
| `Assets/Audio/SFX/jump.wav`, `jump_2.wav` | jump |
| `Assets/Audio/SFX/coin_2.wav`, `hurt_2.wav` | second coin / hurt clip (variation) |
| `Assets/Audio/SFX/enemy_windup_1.wav`, `enemy_windup_2.wav` | monster wind-up |
| `Assets/Audio/SFX/boss_windup.wav` | boss wind-up |
| `Assets/Audio/SFX/enemy_hit_1.wav`, `enemy_hit_2.wav` | monster / boss hit |
| `Assets/Audio/SFX/enemy_death.wav` | monster / boss death |
| `Assets/Audio/SFX/ui_click.wav` | every button |
| `Assets/Audio/SFX/win.wav`, `lose.wav` | win, death / time up |

**Downloaded from [Pixabay](https://pixabay.com/sound-effects/)** under the [Pixabay Content License](https://pixabay.com/service/license-summary/) (free to use in games, no attribution required):

| File | Author on Pixabay | Used for |
|---|---|---|
| `Assets/Audio/Music/tatamusic-game-game-music-599001.mp3` | tatamusic | level music |
| `Assets/Audio/SFX/freesound_community-072782_bullet-39717.mp3` | freesound_community | player shot |
| `Assets/Audio/SFX/freesound_community-084373_heal-36672.mp3` | freesound_community | heal |
| `Assets/Audio/SFX/freesound_community-breaking-small-bone-finger-88085.mp3` | freesound_community | player hurt |
| `Assets/Audio/SFX/lost-money-on-the-game-account.mp3` | freesound_community | coin pickup |

## Juice (week 13)
- Particles on 9 events: monster hit (sparks), monster death (goo + flash), player hurt, coin, heart heal, jump and landing dust, win (confetti), muzzle flash — prefabs in `Assets/Prefabs/FX`, pooled by `Assets/Script/Juice/Juice.cs`
- Shader Graph `Assets/Shaders/HitFlashLit.shadergraph` (URP Lit): white hit flash on every monster and the boss (MaterialPropertyBlock, no new material per hit)
- Post-processing: Global Volume in every stage → `Assets/Settings/JuiceProfile` (Bloom, Color Adjustments, Vignette, Tonemapping Neutral)
- Screen shake (trauma²) on hits, deaths and player hurt; hit stop 0.045–0.12 s that always returns `Time.timeScale` to 1
- All numbers in `Assets/Resources/JuiceConfig.asset`
- On-screen FPS counter (bottom centre); **J** or Pause → **Effects ON / OFF** for the before/after video

## Release sprint (weeks 14–15)
**A · Ads + privacy** (`Assets/Script/Ads`)
- Google Mobile Ads 11.7.0 (OpenUPM) with **Google's test IDs only** (`AdsManager.cs`, test App ID in `Assets/GoogleMobileAds/Resources`)
- Banner: only in MainMenu and Win. Interstitial: only between stages, at least 180 s apart. Rewarded: on the death panel, "Watch ad: revive" — full hearts, once per stage, given only after the user-earned-reward callback
- Privacy policy (kk/ru/en): [Docs/privacy-policy.html](Docs/privacy-policy.html) → https://akzholnurtai-hub.github.io/Jump-High/privacy-policy.html, also opened from Settings → Privacy policy

**B · Signed build + performance**
- `Build → Android AAB (store)` / `Build → Android APK (test)` in `Assets/Editor/ReleaseBuilder.cs`: IL2CPP, ARM64, version name + version code, signed
- Keystore and passwords live in `D:/unity/keys/` — outside the repository; `*.keystore`, `*.jks`, `keystore*.properties`, `*.aab`, `*.apk` are in `.gitignore`
- Player bullets come from a `UnityEngine.Pool.ObjectPool` (`Shooter.cs`, `Bullet.cs`), 20 made at stage start. `PlayerStats → Use Bullet Pool` OFF = old Instantiate/Destroy, for the Profiler GC Alloc before/after

**C · Store page + kz/ru/en**
- All UI text in `Assets/Resources/Localization/strings.txt` (key, kk, ru, en). `Loc.T(key)` in code, `LocalizedText` on UI objects, language buttons in Settings, saved in save.json
- Font: Noto Sans (`Assets/Fonts`, SIL OFL) — has ә ғ қ ң ө ұ ү һ і
- Store draft: [Docs/Store](Docs/Store) — texts (`listing.md`), icon 512, feature graphic 1024×500, screenshots, `store-listing.pdf`
- `Release → Setup scenes` wires fonts, translations, language buttons and the death panel; `Release → Store screenshots` renders the shots

## Project structure
| Folder | What is inside |
|---|---|
| `Assets/Scenes` | MainMenu, Win, `Stages/Stage1..5` |
| `Assets/Script` | all game scripts (player, enemies, level, save, audio, juice, ads, localization) |
| `Assets/Data` | ScriptableObject assets with every balance number |
| `Assets/Resources` | GameConfig, SoundLibrary, JuiceConfig, Localization/strings.txt |
| `Assets/Prefabs` | bullets, hazards, monsters, FX |
| `Assets/Editor` | `ReleaseBuilder.cs` (signed AAB / APK), `ReleaseSetup.cs`, `StoreShots.cs` |
| `Assets/Fonts` | Noto Sans (Kazakh letters) + OFL license |
| `Docs` | GDD, stage screenshots, privacy policy, store page draft |

## Other assets
| Asset | Source | License |
|---|---|---|
| Hero model, Idle / Run / Jump animations | Mixamo (Adobe) | free to use in games |
| Monsters and stages | built from Unity primitives | own work |
| Particle textures, skull HUD icon | own | own work, CC0 |
| Font Noto Sans | Google Noto fonts | SIL Open Font License 1.1 |
| Google Mobile Ads Unity plugin | Google (OpenUPM) | Apache 2.0 |

## Docs
- Game Design Document: [Docs/Jump High - GDD.pdf](Docs/Jump%20High%20-%20GDD.pdf)
- Stage screenshots: [Docs/Stages](Docs/Stages)
- Script map: [ScriptMap.png](ScriptMap.png)
- Dev log: [DECISIONS.md](DECISIONS.md)
- Privacy policy: [Docs/privacy-policy.html](Docs/privacy-policy.html)
- Store page draft: [Docs/Store](Docs/Store)
