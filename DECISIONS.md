# Dev log — Jump High

## Week 10 · Three Enemy Types

2026-11-05 **Enemy damage and the "Enemy" tag.** I made three enemy state machines (Patroller, Shooter, Charger). My `Movement.cs` restarts the level when the player touches anything tagged `Enemy`, so the new enemies are **not** tagged `Enemy`. They deal damage through `Health.TakeDamage(1)` instead, so the hit uses my heart system and the invincibility frames.
2026-11-06 **Shots flew through walls.** The Shooter re-uses my `Fireball` prefab. Its collider is a trigger, so the shot passed through cover and the player could not hide. I added `ShotStopper.cs`, which destroys the shot when it touches the `Walls` layer. Sight raycasts also use an `obstacleMask` with only `Walls` ticked, so a ray never hits the enemy's own collider.
2026-11-07 **Numbers for my player speed.** The lecture numbers assume a player at 4 m/s, but my player runs at 6 m/s. With chase speed 3 m/s the Patroller was never a threat, so I set it to **4 m/s** and the Shooter's shot speed to **7 m/s**. To keep the attacks fair, the Shooter's aim and the Charger's wind-up stop turning **0.15–0.2 s before the attack**, so stepping aside at the last moment works.
2026-11-09 **Camera and aiming.** My first camera swung behind the player. On the phone the player spun in circles, so I replaced it with a camera you turn yourself: **mouse on PC, swipe on the phone**. Touches on the joystick and buttons are ignored. The player now **shoots where the camera looks**, not where the character faces.
2026-11-11 **APK build failed.** The first Android build hung on the JDK/SDK check and then failed because Gradle could not download its plugins (`Read timed out`). The project and the code were fine. I closed the stuck `java.exe` process and rebuilt the APK once the network was back.

### Tuning log (after a playtest with a new player)

| Change (old → new) | Why |
|---|---|
| Patroller chase speed 3 → 4 m/s | Player runs 6 m/s; Patroller never caught anyone |
| Shooter shot speed → 7 m/s | Lecture value was tuned for a 4 m/s player; at 6 m/s the shot was too easy to outrun |
| Shooter aim lock 0 → 0.2 s | The shot always followed the player, dodging at the last moment was impossible |
| Charger wind-up aim lock 0 → 0.15 s | Same as the Shooter: the dash turned with the player until the last frame |
| Boss level timer 999 → 300 s | With the time bonus a 999 s timer gave a huge score |

## Week 11 · Data and Saves

2026-11-11 Moved every balance number into ScriptableObjects. I copied the numbers from my scenes (player 6 m/s, jump 7, enemy stats), so the game plays the same as before. Assets: `Assets/Data` + `Assets/Resources/GameConfig.asset`.
2026-11-12 Save: JsonUtility + try/catch + defaults, never BinaryFormatter. JsonUtility cannot write a Dictionary, so unlocked levels are a `List<int>` and best scores a `List<LevelRecord>`.
2026-11-14 Broken save.json: a copy is kept as `save.broken.json`, the game starts with defaults and writes a clean file. The file is written to `save.tmp` first and then moved, so closing the app in the middle of a write does not leave half a file.
2026-11-14 The volume slider would have written the file on every frame of a drag. Changed to `RequestSave()`: `SaveHooks` writes it 0.5 s after the last change. Level end and Reset still save at once.
2026-11-15 Enemies became prefabs plus spawn points in the LevelData asset, and `LevelRunner` spawns them. Patrol waypoints are kept as positions because a prefab cannot point at scene objects.
2026-11-17 Name, music and fullscreen moved from PlayerPrefs to save.json. A name saved in an older build is lost once.
2026-11-17 Boss fireballs flew through the pillars. `ShotStopper` was only added to the Shooter's shots, not the Boss's. I moved the wall check into `Fireball.cs` itself: it is destroyed on any solid object (not the player, the shooter, hazards or the floor below it), and it looks ahead every physics step so a fast ball cannot skip a thin wall.

## Week 12 · Sound Pass

2026-11-20 I added an AudioManager so the music would not restart when changing levels. The music now smoothly changes between the menu and the game.
2026-11-20 The music also stopped when I paused the game. I fixed it so the music becomes quieter and muffled during pause. I also added separate volume controls for Music and SFX.
2026-11-23 Shooting, hit and explosion sounds were not controlled by the SFX slider. I connected all sounds to one system and fixed the volume control. I also added sound variations so repeated sounds do not sound exactly the same.
2026-11-23 The music did not play when starting the game in the Unity Editor. I fixed it. I also fixed old save files where all sounds became muted.
2026-11-24 The boss attack had no warning sound. I added a growl before the attack. Now the boss makes a sound first, and then the fireballs appear.

## Week 13 · Juice Pass

2026-11-26 Juice system: code only says WHICH moment happened (`Juice.Play(FxEvent.EnemyHit, pos)`); particles, shake and hit stop for each moment are numbers in `Resources/JuiceConfig.asset`. 9 events: enemy hit, enemy death, player hurt, coin, heart, jump, landing, win, muzzle.
2026-11-27 My first hit stop idea was `Time.timeScale = 0`. But 0 means "paused" in my game: CameraFollow frees the cursor and Movement ignores input. Changed to 0.02, and time goes back to 1 only if it is still 0.02, so pausing during a hit stop does not unpause the game.
2026-11-27 Hit flash: a Shader Graph (`Shaders/HitFlashLit`) with `_FlashAmount`, set with a MaterialPropertyBlock, not a new material per hit. Checked it next to URP Lit: the monsters look the same when not hit.
2026-11-28 First screenshots: the gold coin sparkle looked green and the death goo was dark green on a dark floor. Gold intensity 2.2 → 1.15, goo colours made lighter, all bursts a bit bigger.
2026-11-28 Effects ON/OFF is not saved on purpose, so the game always starts with effects on.
2026-11-28 Stage 2: one Ghoul was stuck inside the Raised Floor block. Its spawn and patrol points were at y 0, but the block is 2.4 m high. Moved them to y 2.4 in `Stage_02.asset`.
2026-11-28 The flat green toxic pools became chemical spills (leaking barrels, glossy puddle, stain, fumes) in the same place with the same damage. The stain was too glossy: smoothness 0.55 → 0.1.
2026-11-29 Player got a prison outfit (orange jumpsuit, dark shoes). The boss uses the same Hero model, so I made sure only the player is dressed and the boss keeps Boss_Mat.
2026-11-29 Zombies redesigned from primitives: Walker (Ghoul), Bloater (Spitter), Tank (Brute). All their materials use HitFlashLit, so the hit flash still works.

## Clean-up

2026-12-06 Removed old scenes (Level1–3, Level_Enemies), unused materials and animations, and the one-time setup tools. Only the APK build tool is left in `Assets/Editor`. Simplified the scripts and wrote short comments in Kazakh.
