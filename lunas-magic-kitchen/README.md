<h1 align="center">🍳 Luna's Magic Kitchen</h1>

<p align="center"><b>The Unity version of <a href="../lunas-magic-lab/">🌙 Luna's Magic Lab</a>. A Google Cardboard VR kitchen where kids pick things up, mix them, and watch impossible things appear: egg + lamp = chick, banana + water = boat.</b><br>
Every object says its name out loud in English, Korean and Finnish, and Luna the moon cheers from the window.</p>

<p align="center"><b>English · 한국어 · Suomi</b></p>

<p align="center">
  <a href="https://github.com/jinyoung1900/Claude-Anthology-Lab/releases/tag/lunas-magic-kitchen-v1.0"><b>📱 Download the Android APK</b></a> ·
  <a href="../lunas-magic-lab/"><b>🌙 See the web prototype it grew from</b></a>
</p>

<p align="center">
  <img src="media/kitchen.jpg" alt="The whole kitchen: stove with a fire, sink, counters, a recipe board on the back wall, Luna the moon smiling in the window, a dining table, and a pantry table full of ingredients next to a second recipe board" width="400">
  &nbsp;
  <img src="media/mix.jpg" alt="Water dropped on the fire has turned into a cloud above the stove. The label reads fire, tuli, 불, and Luna's speech bubble says: Magic mix! Cloud! Can you say cloud?" width="400">
</p>

---

## 🎮 How to play

Put the phone in a Google Cardboard viewer. The **button** is the viewer's button (or a tap on the screen).

1. **Calibrate once.** The app opens on two ruler screens. Use **+ / −** until the ruler on the screen matches a real ruler, then press **Done**. Do this for both screens, so the 3D picture fits your phone. The phone remembers the result.
2. **Look** at anything: its name appears above it, big in your language and small in the other two.
3. **Press** to pick it up and hear its name. It floats close to you while you carry it.
4. **Mix**: while carrying something, look at another object and press. Yours snaps on top of it, there's a sparkle, and something new appears. You don't have to walk over first.
5. **Move**: look at the floor until a ring appears, then press to teleport there.
6. **Luna** lives in the window. Press on her for a hint. She reacts to every new mix and asks you to say the new word.
7. **Tilt your head** while looking at the sink tap to turn the water on or off.
8. **Change language** on the panel on the left wall: English · Suomi · 한국어.

Two **recipe boards** on the walls list every mix with question marks, and each line lights up when you discover it. Used ingredients come back by themselves, so you can keep experimenting.

### 🧪 The 16 recipes

| Mix | | Get |
|---|---|---|
| 💧 Water + 🔥 Fire | → | ☁️ Cloud |
| 🍎 Apple + 🔥 Fire | → | 🥧 Pie |
| 🥚 Egg + 🔥 Fire | → | 🍳 Fried egg |
| 🍎 Apple + 💧 Water | → | 🪴 Little tree |
| 🥚 Egg + 💡 Lamp | → | 🐤 Chick |
| ☁️ Cloud + 💡 Lamp | → | 🌈 Rainbow (outside the window) |
| 🥕 Carrot + 💡 Lamp | → | 🐰 Bunny |
| ☁️ Cloud + 🥕 Carrot | → | ⛄ Snowman |
| 🥚 Egg + 💧 Water | → | 🐟 Fish |
| 🍌 Banana + 💧 Water | → | 🛶 Boat |
| 🍌 Banana + 🪴 Tree | → | 🐒 Monkey |
| 🍯 Honey + 🌼 Flower | → | 🐝 Bee |
| 🥛 Milk + ☁️ Cloud | → | 🍦 Ice cream |
| 🥛 Milk + 🍓 Strawberry | → | 🎂 Birthday cake |
| 🧀 Cheese + 💡 Lamp | → | 🌙 Little moon |
| 🥛 Milk + 🌼 Flower | → | 🐄 Cow |

<p align="center">
  <img src="media/rainbow.jpg" alt="Cloud + lamp makes a big rainbow outside the window, behind Luna" width="400">
</p>

## ✨ Why it's built this way

**Why VR? (RIDE)**
- ✨ **Impossible.** In real life you can't mix two things and have something new appear instantly. Here water + fire turns into a cloud in a second, and a lamp hatches a chick.
- 🔥 **Dangerous.** A stove with an open fire that a 7-year-old can use up close, safely.
- 🔍 **Rare** and 💶 **Expensive.** Every child gets their own immersive kitchen with just a phone and a cheap Cardboard viewer, instead of taking turns on one headset.

**Comfortable and child-friendly**
- **One button, no controllers.** Look to aim, press to act. Mixing snaps from a distance, so kids don't have to walk up to the stove.
- **Teleport, not walking.** A short blink fade instead of smooth movement, to avoid motion sickness. The playable area is kept small so everything stays in reach.
- **Quiet until you ask.** Words are spoken when you press, not when you merely look, so the room doesn't chatter.
- **Calibrated for each phone.** The ruler screens use the course's automatic calibration plugin (Emilia's DPI calibration), so the stereo image fits every phone's screen.
- **Three languages side by side.** Every label shows English, 한국어 and Suomi together, so kids compare Latin letters and Hangul as they play.

## 🛠️ Tech

| Part | How |
|---|---|
| Engine | Unity 6 (6000.0.85f1), built-in render pipeline, Input System |
| VR | Google Cardboard XR Plugin, [DPI calibration fork](https://github.com/epyyny/Cardboard-Calibration-Tool) (ruler scenes 0 and 1, then the kitchen). Gaze and button handling from the course's `CardboardInteract` scripts |
| Scene | Built by an editor script, `Assets/LunaKitchen/Editor/LunaKitchenBuilder.cs` (menu **Luna › Build Kitchen Scene**): room, furniture, items, recipes, boards, Luna and all voice links |
| Testing | **Luna › Debug › Run Self-Test** plays the game in the editor (look, carry, teleport, all 16 recipes, languages, tap) and saves screenshots and a results file |
| 3D models | [Kenney](https://kenney.nl) Food Kit, Furniture Kit, Cube Pets, Holiday Kit and Nature Kit (CC0) |
| Voices | Recorded in advance, no internet needed: English and Finnish with [Piper](https://github.com/rhasspy/piper) voices, Korean with Meta's MMS-TTS model |
| Font | Noto Sans KR (SIL Open Font License) for Hangul |
| Built with | Claude, which drove Unity on my PC: building the scene, generating the voices, testing and packaging |

## 🧑‍💻 Run it yourself

1. Open this folder in **Unity 6000.0.85f1** with **Android Build Support**. Packages restore by themselves. The Cardboard plugin comes from GitHub, so Git must be installed.
2. Run **Luna › Build Kitchen Scene**, then press **Play**. In the editor: hold the **right mouse button** to look around, **Q / E** to tilt your head, and **left click** or **Space** for the Cardboard button.
3. Run **Luna › Build Android APK (Kitchen)** to get `LunaKitchen.apk` in the project folder.

## 🗺️ Status

v1.0, the course build for *VR Systems and Humans* at the University of Oulu (December 2026). A debug APK, not on the Play Store.

---

<p align="center">Part of the <a href="../">✒️ Claude Anthology Lab</a> · Grew out of <a href="../lunas-magic-lab/">🌙 Luna's Magic Lab</a> · Made with Claude by <a href="https://github.com/jinyoung1900">Jin Young (Jack) Jeon</a></p>
