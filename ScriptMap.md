# Script Map — Jump High

```
GameConfig (Resources) ──┬── PlayerStats ──► Movement, Health, Shooter, Bullet
                         ├── ItemValues  ──► Hazard / Rock / Heart / Bomb / Fireball, Spinner, ToxicZone, coin score
                         ├── BossStats   ──► Boss
                         └── levels[] ──► LevelData (Stage_01..05) ──► LevelRunner (one per stage scene)
                                              │            ├─ spawns monsters: EnemyStats.prefab → EnemyBase.Init(stats, route)
                                              │            ├─ MonstersLeft ── event MonstersChanged ──► HUD skull, ExitGate (opens at 0)
                                              │            ├─ Movement reads timeLimit, Health reads killHeight
                                              │            └─ Complete(): score → SaveSystem.CompleteLevel → next LevelData
EnemyStats (Patroller / Shooter / Charger) ──► PatrollerAI (Ghoul) / ShooterAI (Spitter) / ChargerAI (Brute), EnemyHealth
EnemyBase, Boss, Hazard, ToxicZone ──► Health.TakeDamage()          (all damage goes through one place)

SaveSystem (static) ── save.json (JsonUtility) ◄── SaveHooks (OnApplicationPause / Quit)
      ▲        ▲
LevelSelect   MenuButtons / ProfileSettings / VolumeSlider (settings, Reset + confirm)

SoundLibrary (Resources) ──► AudioManager (DontDestroyOnLoad) ──► AudioMixer: Music ▸ Soundtrack, SFX
      ▲  AudioManager.Play(Sfx.X)                    ▲  SetPaused ──► Paused snapshot (−14 dB + lowpass)
Movement, Health, Shooter, EnemyBase,              PauseMenu
EnemyHealth, Boss, LevelRunner, ClickSound         VolumeSlider ──► MusicVol / SFXVol in dB

JuiceConfig (Resources) ──► Juice (DontDestroyOnLoad) ──┬─ particle pool (Prefabs/FX, no Instantiate in play)
      ▲  Juice.Play(FxEvent.X, pos)                    ├─ shake (trauma²) ──► CameraFollow
EnemyHealth, Health, Movement, Heart,                  ├─ hit stop ──► Time.timeScale 0.02 → always back to 1
Shooter, LevelRunner                                   ├─ JuiceProfile Volume: Bloom, Color, Vignette, Tonemapping
                                                       └─ FPS counter ◄── JuiceToggle (J / Pause → Effects)
EnemyHealth ──► HitFlash ── MaterialPropertyBlock _FlashAmount ──► HitFlashLit Shader Graph
```

**Why this way:** all numbers are in one place (I change them in the Inspector, not in code), one `LevelRunner` loads any
`LevelData`, and saving is one static class that any script can call, while `SaveHooks` writes when the app goes to background.
Gameplay scripts only say **what happened**: `AudioManager.Play(Sfx.Jump)`, `Juice.Play(FxEvent.EnemyHit, pos)`.
`SoundLibrary` says how it sounds and `JuiceConfig` says how it looks, so a sound or an effect changes without touching the code.
`AudioManager` and `Juice` live between scenes, so the music does not restart and an effect is not cut by a scene reload.
