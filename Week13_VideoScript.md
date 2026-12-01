# Video script: Assignment 13 · Juice Pass (≈ 2.5 min)

Your voice, English, MP4 file. Record the same moment twice: effects OFF, then ON (J key, or Pause → Effects).
Өз дауысыңыз, ағылшынша, MP4 файл. Бір сәтті екі рет жазыңыз: эффектілер OFF, сосын ON (J пернесі немесе Пауза → Effects).

---

**1. Intro** ▶ Stage 1, ойын басталды
**EN:** Hi, this is my game Jump High. This week I did a juice pass: particles, a hit flash shader, screen shake, hit stop and post-processing.
**KZ:** Сәлем, бұл менің Jump High ойыным. Осы аптада juice pass жасадым: бөлшектер, hit flash шейдері, экран дірілі, hit stop және post-processing.

**2. Before / after** ▶ J басу (FX OFF) → Ghoul-ды ату → J басу (ON) → сол Ghoul-ды тағы ату
**EN:** First with effects off: the hit feels flat. Now the same hit with effects on: the monster flashes white, sparks fly back, the game stops for a moment and the camera shakes.
**KZ:** Алдымен эффектісіз: соққы сезілмейді. Енді сол соққы эффектімен: монстр ағарып жарқылдайды, ұшқын ұшады, ойын бір сәтке тоқтайды, камера дірілдейді.

**3. The events** ▶ монстрды өлтіру, монета алу, секіру + қону, монстр тиеді, ату, деңгей бітті (конфетти)
**EN:** Monster dies: a big burst and a stronger shake. Coin: a gold sparkle. Jump and landing: dust. When I get hit: red sparks. When I shoot: a small muzzle flash. And when I clear the stage: confetti.
**KZ:** Монстр өлді: үлкен жарылыс, күштірек діріл. Монета: алтын жарқыл. Секіру мен қону: шаң. Маған тигенде: қызыл ұшқын. Атқанда: кішкене жарқыл. Деңгей біткенде: конфетти.

**4. Shader Graph** ▶ Week13 → Open Hit Flash Shader Graph
**EN:** This is my Shader Graph. Lerp mixes the base color with the flash color by Flash Amount. The same flash color goes into emission, so Bloom makes the hit glow. My HitFlash script sets Flash Amount from 1 to 0 with a MaterialPropertyBlock, so no new material is made on each hit.
**KZ:** Бұл менің Shader Graph-ым. Lerp негізгі түсті Flash Amount бойынша жарқыл түсімен араластырады. Сол түс emission-ға да кіреді, сондықтан Bloom соққыны жарқыратады. HitFlash скрипті Flash Amount-ты 1-ден 0-ге MaterialPropertyBlock арқылы өзгертеді, әр соққыда жаңа материал жасалмайды.

**5. Post-processing** ▶ Global Volume → JuiceProfile инспекторы
**EN:** My Volume has Bloom only above 1, so only eyes, lamps and hits glow. Color Adjustments make the abandoned places a bit colder and more contrasted. The vignette is light, it never covers the monsters or the buttons.
**KZ:** Volume-да Bloom тек 1-ден жоғарыда, сондықтан тек көздер, шамдар және соққылар жарқырайды. Color Adjustments тастанды жерлерді сәл суық әрі контрастты қылады. Vignette жеңіл, монстрларды да, батырмаларды да жаппайды.

**6. Performance** ▶ телефондағы FPS скриншоты, Profiler скриншоты
**EN:** On my phone with all effects on I have __ FPS. Particles are pooled: they are made once and reused. Here is the Profiler connected to my phone during a fight.
**KZ:** Телефонымда барлық эффект қосулы кезде __ FPS. Бөлшектер бір рет жасалып, қайта қолданылады. Мұнда шайқас кезінде телефонға қосылған Profiler.

**7. Script map** ▶ `ScriptMap.md` → "5. Juice" бөлімі
**EN:** My gameplay scripts only say what happened, for example Juice Play Enemy Hit. Juice reads JuiceConfig: which particles, how much shake and how long the hit stop. The camera adds the shake in LateUpdate. Hit stop uses real time and always sets the time scale back to 1, even if I pause.
**KZ:** Ойын скрипттері тек не болғанын айтады, мысалы Juice Play Enemy Hit. Juice JuiceConfig-тен оқиды: қай бөлшек, қанша діріл, hit stop қанша уақыт. Камера дірілді LateUpdate-те қосады. Hit stop нақты уақытпен жұмыс істейді және уақытты әрқашан 1-ге қайтарады, пауза басылса да.
