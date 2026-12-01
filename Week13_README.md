# Assignment 13 · Juice Pass (Jump High)

## Не жасалды

| Талап | Қалай / қайда |
|---|---|
| **5+ оқиғада бөлшектер** (9) | монстрға оқ тиді (ұшқын), монстр өлді (сілекей + жарқыл), маған тиді (қызыл ұшқын), монета (алтын), жүрек (жасыл), секіру (шаң), қону (шаң), жеңіс (конфетти), ату (ауыз жарқылы). Барлығы `Assets/Prefabs/FX`, қысқа, соңында өшеді |
| **Shader Graph** ойында қолданылады | `Assets/Shaders/HitFlashLit.shadergraph`: Base Color → Flash Color (`Lerp`, `_FlashAmount`), Emission-ға да қосылады (Bloom жарқыратады). Барлық монстр материалдары осы шейдерде. `HitFlash.cs` оны MaterialPropertyBlock арқылы 1 → 0 етеді |
| **URP Volume** | `Assets/Settings/JuiceProfile.asset`: Bloom (threshold 1.05), Color Adjustments (contrast +14, saturation −10, сәл суық), Vignette 0.28, Tonemapping Neutral. 5 сахнаның Global Volume-ында |
| **Screen shake** | trauma жүйесі: соққы trauma қосады, shake = trauma². `CameraFollow` соңында қосады |
| **Hit stop** ≈ 0.05 с | оқ тиді 0.045 с, монстр өлді 0.09 с, маған тиді 0.06 с (ең көбі 0.12 с). Уақыт **әрқашан** 1-ге қайтады, пауза кезінде де бұзылмайды |
| Оқылуы | бөлшектер кішкентай әрі қысқа, HUD/батырмалар post-processing астында емес, vignette тек бұрыштарда |
| **30+ FPS** дәлелі | экранның төменгі ортасында FPS санағыш (Android-та 60 FPS-ке қойылды) |
| Before / after | **J** пернесі немесе **Пауза → Effects: ON/OFF**. OFF = бөлшек, жарқыл, shake, hit stop, post-processing жоқ. FPS жанында "FX OFF" жазуы шығады |
| Барлық сандар | `Assets/Resources/JuiceConfig.asset` (кодта сан жоқ) |
| DECISIONS.md | "Week 13 · Juice Pass" бөлімі |

Жаңа скрипттер: `Assets/Script/Juice/` → `Juice` (+`JuiceRunner`), `JuiceConfig`, `HitFlash`, `JuiceToggle`.
Өзгерген скрипттер (1–3 жол): `EnemyHealth`, `Health`, `Movement`, `Heart`, `Shooter`, `LevelRunner`, `CameraFollow`.
Shader Graph-ты жасаған скрипт: `Tools/make_hitflash_graph.py`.

## Іске қосу

`Week13 → 1. Setup Juice Pass` **бір рет іске қосылып қойған** (сахналар сақталған). Қайта іске қоссаңыз да зиян жоқ.
Тексеру: **Week13 → 2. Check** — бәрі `OK` болуы керек.
Shader Graph-ты ашу: **Week13 → Open Hit Flash Shader Graph** (видеоға керек).

1. Unity-де жобаны ашыңыз, Console-да қызыл қате болмауы керек.
2. `MainMenu` → Play. Монстрды атыңыз: ақ жарқыл + ұшқын + сәл тоқтау + экран дірілі.
3. **J** басыңыз — эффектілер өшеді (FPS жанында "FX OFF"), тағы басыңыз — қосылады.

## Телефон дәлелдері

1. **APK**: бұрынғыдай **Week10 → Build Android APK**.
2. **FPS скриншоты**: телефонда ойнап, көп монстр бар жерде экранды скриншот жасаңыз (FPS төменгі ортада көрінеді, 30-дан жоғары болуы керек).
3. **Profiler скриншоты**:
   - **Week13 → Build Development APK (Profiler)** → `D:/unity/Builds/JumpHigh_dev.apk` орнатыңыз.
   - Телефон мен компьютер бір Wi-Fi-да (немесе USB debugging қосулы, кабельмен).
   - Unity: **Window → Analysis → Profiler**, жоғарыдағы "Play Mode" тізімінен телефонды таңдаңыз.
   - Ойнап, көп эффект болған сәтте Profiler-ді скриншот жасаңыз.

## Видео (2–3 мин, ағылшынша) — `Week13_VideoScript.md`

## Тапсырмас бұрын

- [ ] Өзгерістерді **commit** жасаңыз (осы аптаның коммиттері керек) және push.
- [ ] DECISIONS.md-ге өзіңіз байқағанды қосыңыз (телефонда FPS қанша болды, не өзгерттіңіз).
- [ ] APK, FPS скриншоты, Profiler скриншоты, видео (MP4 файл).

## Қосымша: стиль (Week13 → 3. Restyle)

- **Улы шалшық**: жалпақ жасыл тақтаның орнына химиялық төгінді. Төңкерілген, ағып жатқан бочка, жылтыр шалшық, айналасында қара дақ, жоғары көтерілген бу және көпіршіктер. Орны, өлшемі мен зияны бұрынғыдай.
- **Кейіпкер**: түрменің қызғылт сары комбинезоны, қара аяқ киім, қалпақсыз.
- **Зомбилер**: Walker (Ghoul), қолын алға созып жүреді. Bloater (Spitter), іші ісінген, улы бөртпелері бар, енді жаяу жүреді. Tank (Brute), гориллаша жұдырығымен жүреді.
- Құрал бір рет іске қосылып қойған. Қайта іске қоссаңыз да зиян жоқ.
