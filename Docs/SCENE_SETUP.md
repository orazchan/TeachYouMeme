# Main scene setup — step by step

This builds the full game scene (`Main.unity`) with **placeholders**: a box robot, a greybox room and a simple chat UI.
Everything works end to end. Later, the art from the visual team replaces the placeholders (section 5).

**Who:** Programmer B builds the scene (one scene = one owner). Programmer A checks the UI part.
**Before you start:** finish CLAUDE.md Steps 1–4 and Step 6 (Chinese font).
**Time:** about 15 minutes.

---

## 1. Create the scene

1. **File → New Scene → Basic (URP)** (or "Standard"). Save it as `Assets/Scenes/Main.unity`.
2. The scene already has a **Main Camera** and a **Directional Light**. Keep both.
   (You don't need to move the camera: `RoomSpots` places it for you.)
3. **GameObject → UI → Event System.** Without it, no button can be clicked.
4. The first time a TextMeshPro text is created, Unity asks to **Import TMP Essentials** → click **Import**.

## 2. Create 4 empty GameObjects

**GameObject → Create Empty**, four times. Rename them and set their positions:

| Name | Position (x, y, z) |
|---|---|
| `Systems` | 0, 0, 0 |
| `UI` | 0, 0, 0 |
| `Room` | 0, 0, 0 |
| `Robot` | **-0.6, 0, 1.4** |

The hierarchy should look like this:
```
Main
├─ Main Camera
├─ Directional Light
├─ EventSystem
├─ Systems
├─ UI
├─ Room
└─ Robot
```

## 3. Add the components

Select each GameObject → **Add Component** → type the name.

| GameObject | Components (in this order) |
|---|---|
| `Systems` | `ContentLoader`, `ClaudeClient`, `ActionDispatcher`, `GameState`, `TranscriptLogger`, `GameFlow` |
| `UI` | `ChatUI`, `MemeLabUI`, `DebugPanel` |
| `Room` | `RoomSpots`, `MoodController`, `RoomStyleController` |
| `Robot` | `RobotController`, `MemeSceneSpawner` |

## 4. Inspector settings

| Component | Field | Set to |
|---|---|---|
| `ClaudeClient` | **Use Sample Replies** | ✅ ON (no Claude needed). The leader turns it OFF to test the real AI. |
| `ClaudeClient` | Model | `haiku` |
| `ChatUI` | **Chinese Font** | your **Noto Sans TC** TMP font asset (Step 6). Without it Chinese shows as □□□. |
| `GameState` | Tip Language | `English` (or `Tiếng Việt`, `繁體中文`) |
| `GameFlow` | Start Meme Id | `m03` |
| `RoomSpots` | Build Greybox Room / Place Camera | ✅ ON / ✅ ON |
| `MoodController` | Presets | leave empty: the 5 moods are filled in automatically |
| `RoomStyleController` | Styles / Decor Prefabs | leave as they are: the 4 styles fill in automatically, items are placeholders |
| `MemeSceneSpawner` | Prop Anchor | drag the `Robot` GameObject here |
| `DebugPanel` | Start Open | OFF (click "AI debug" in Play mode) |

> ⚠️ **Do NOT connect the ActionDispatcher events in the Inspector.** The scripts subscribe themselves in code.
> If you also wire them in the Inspector, every action runs twice.

**Save the scene.**

## 5. Press Play — what you should see

1. A dark room on the left (floor, walls, a window, a green shelf) and a **green box robot** with pink eyes.
2. A **chat panel** on the right: header "迷友 Mí Yǒu", friendship bar, Pinyin/English buttons.
3. 迷友 says `你今天晚上要做什麼？` with pinyin + English, and 2 reply buttons.
4. Tap a reply → "typing…" → 迷友 answers → a **真的假的啊！！ meme card** (with the cat image) appears, and a placeholder prop pops up next to the robot.
5. Tap **拆解 · Break it down** → the **Meme Lab** opens top-left. Tap both tiles → Next → origin lines → usage → **Your turn**.
6. 迷友 asks the practice question. Pick an answer (or tap **Memes** to send a sticker, or type).
7. A **vibe check** box appears, the robot reacts, the lights change, and (if natural) a **真的假的啊！！ poster appears on the wall**.
8. **Next meme →** starts the next one.
9. Click **AI debug** (top-left): you see every action and the last AI answer (JSON).
10. A transcript file appears in `Logs-Transcripts/` (project folder).
11. Bottom-left: **room style buttons**. Click **disco_club** → the lights dim, a turning disco ball, a DJ booth and a boombox pop in, the lights turn purple and 迷友 spins. **meme_lab** brings the lab back. (Guide: [ROOM_STYLES.md](ROOM_STYLES.md))

With sample replies, 迷友's answers are always the same. That's expected.

## 6. Replace placeholders with real art (when the visual team delivers)

| Placeholder | Real art | Where |
|---|---|---|
| Box robot | Visual A's robot model | `RobotController` → drag the model into **Model**, its visor mesh into **Visor Renderer** |
| Pink-dot eyes | `Face_<emotion>` textures (10) | `RobotController` → **Face Textures** list |
| Code tweens | Animator with triggers named `bounce, jump, laugh, shake, droop, spin, lie_flat, hide` and `Anim_Robot_*` | `RobotController` → tick **Use Animator**, drag the **Animator** |
| Coloured prop boxes | Prefabs named exactly like `scene_3d.props` (e.g. `Prop_m03_QuestionMarks`) | `MemeSceneSpawner` → **Prop Prefabs** list (or put them in `Assets/Resources/MemeProps/`) |
| Greybox room | Visual B's room | Put the room in the scene, turn **Build Greybox Room** OFF, create 8 empty GameObjects named `wall_left, wall_center, shelf_1, shelf_2, shelf_3, sill, floor_left, floor_right` at the right places and drag them into **Spots** |
| Window colour | Real window | The window object must be named `Window` (or keep the greybox one) |
| Quad posters | Poster / figure prefabs | `RoomSpots` → **Poster Prefab**, **Figure Prefab** |
| Mood colours | Better lighting | `MoodController` → edit the 5 presets (light colour, intensity, ambient, background) |

Rename files from the visual team to these exact names when you import them.

## 7. If something is wrong

| Problem | Fix |
|---|---|
| Buttons don't react | Add **GameObject → UI → Event System**. |
| Chinese shows □□□ | Set **Chinese Font** on `ChatUI` (Step 6). |
| Console: `Missing components in the scene: …` | Add the listed components (section 3). |
| Nothing in the chat | Console: content not loaded? Check `ContentLoader` is on `Systems` and `Assets/StreamingAssets/Content/` exists. |
| Every action happens twice | You wired ActionDispatcher events in the Inspector. Remove them. |
| Robot hidden behind the chat panel | Move `Robot` more to the left (x = -1), or make **Panel Width** on `ChatUI` smaller. |
| `(迷友 couldn't reach Claude…)` in the chat | Claude Code not installed / signed in, or limit reached. The game keeps going with simple replies. Tick **Use Sample Replies** to hide it. |
| Pink / missing materials | The project is not URP, or a shader is missing. Use a URP project (CLAUDE.md Step 3). |
