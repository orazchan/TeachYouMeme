# Teach You Meme · 教你meme — Guide for Programmers (and for Claude)

This file explains the project and gives step-by-step instructions.
People can read it. Claude (Claude Code, or Claude in chat) also reads it, so it knows our rules.

---

## 1. The project in 30 seconds

- A **3D Unity game**. The player is an **alien exchange student in Taipei**.
- The player chats with a robot friend called **迷友 (Mí Yǒu)**. 迷友 is powered by **Claude** (the AI).
- 迷友 talks about daily life, sends **Taiwanese memes**, explains them, and checks if the player uses them well.
- **The AI also changes the 3D room**: lights, the robot's face and moves, meme scenes, posters on the wall.
- This is our final project. The teacher's rule: *the AI must do more than chat. Its decisions must change the Unity app.*

---

## 2. Who does what

| Person | Owns | Does NOT touch |
|---|---|---|
| **Leader** (orazchan) | Everything in `Assets/StreamingAssets/Content/` (memes, AI personality, action list) and `Docs/` | Code, scenes |
| **Programmer A** — AI, game flow & UI | `Assets/Scripts/AI/`, `Content/`, `Game/`, `UI/`, `Debug/` | 3D room, art |
| **Programmer B** — 3D world | `Assets/Scripts/World/`, the main scene `Main.unity`, importing art | Meme content |
| **Visual A** — robot | Robot model, faces, animations | — |
| **Visual B** — room | Room, meme props, light looks | — |

The visual team sends files in Google Drive `/Handoff/`. **Programmer B** puts them into Unity.

---

## 3. Golden rules (for people AND for Claude)

1. **Do not edit `Assets/StreamingAssets/Content/`.** It belongs to the leader. If you need a change, ask the leader.
2. **Each person uses their own Claude account.** The game talks to Claude through **Claude Code** on your computer, signed in with your account. Never share your login. We do not use API keys.
3. **Use the exact names** from `Content/actions_contract.json` and `Docs/ASSET_CONTRACT.md` (emotions, moods, room spots, prop names).
4. **Never crash on bad AI data.** If the AI sends an unknown action or value, skip it and write a log line. (`ActionDispatcher` already does this.)
5. **Meme facts come from `memes.json`, not from the AI.** The Meme Lab (characters, origin, usage) reads `memes.json` directly.
6. **One scene, one owner.** Programmer B owns `Main.unity`. Programmer A builds UI as prefabs. This avoids merge conflicts.
7. **Small commits, clear messages, in English.**

---

## 4. Setup — step by step (do this once)

### Step 1 · Install tools
- **Unity Hub** + the Unity version the team agreed on (everyone must use the **same** version).
- **Git** and **Git LFS**. After installing, run once:
  ```
  git lfs install
  ```
- Optional: **GitHub Desktop** if you prefer buttons over the command line.

### Step 2 · Get the repo
```
git clone https://github.com/orazchan/TeachYouMeme.git
```
(You need to be a collaborator. Ask the leader for an invite.)

### Step 3 · Make it a Unity project (only Programmer B, only once)
The repo already has an `Assets/` folder, but no Unity project files yet.
1. In Unity Hub, create a **new 3D (URP) project** in a **temporary folder** (for example `Desktop/temp`).
2. Close Unity.
3. Copy **only** these two folders from the temp project into the repo folder: `Packages/` and `ProjectSettings/`.
4. In Unity Hub: **Add → Add project from disk** → choose the repo folder.
5. Open it. Unity creates `Library/` (ignored by git, that's fine).
6. Commit and push `Packages/`, `ProjectSettings/` and the new `.meta` files.
7. Tell Programmer A to `git pull` and open the same folder.

### Step 4 · Add the JSON package
In Unity: **Window → Package Manager → + → Add package by name** →
```
com.unity.nuget.newtonsoft-json
```
(All our scripts use Newtonsoft JSON. Unity's own JsonUtility cannot read Claude's answer.)

### Step 5 · Install Claude Code and sign in (only on computers that test the real AI)
The game does not use an API key. It runs **Claude Code** on your computer (`claude -p`), with **your own Claude account**.

> **No Claude Pro account? Skip this step.** Turn on **Use Sample Replies** on the `ClaudeClient` component.
> The game then answers with ready-made replies from `Content/sample_replies.json`, so you can build
> the chat UI, Meme Lab and the 3D room without Claude. The leader tests the real AI with their own account.

1. Install Claude Code with the **native installer** (official guide: https://code.claude.com/docs/en/setup):
   - **Windows** (PowerShell):
     ```
     irm https://claude.ai/install.ps1 | iex
     ```
   - **Mac** (Terminal):
     ```
     curl -fsSL https://claude.ai/install.sh | bash
     ```
2. Open a **new** terminal and run:
   ```
   claude
   ```
   Log in with your Claude account. You need **Pro or higher**: the free Claude plan does not include Claude Code. Then type `/exit`.
3. Test it (should print a short answer):
   ```
   claude -p "say hi"
   ```
4. Find where it is installed (you may need this path in Unity):
   - Windows: `where claude`
   - Mac: `which claude`

Good to know:
- Every reply from 迷友 counts toward **your** Claude usage limits.
- One reply takes a few seconds (Claude Code starts each time). Show a "迷友 is typing…" animation.
- Works in the Unity Editor and desktop builds (Windows/Mac/Linux), not on phones or WebGL.
- This is for our own development and class demo, on our own computers. Don't ship the game to other people this way.

### Step 6 · Chinese font
TextMeshPro's default font has no Chinese characters (you will see boxes □□□).
1. Download **Noto Sans TC** from Google Fonts.
2. **Window → TextMeshPro → Font Asset Creator** → make a font asset, set **Atlas Population Mode = Dynamic**.
3. Use this font for all chat text.

---

## 5. First test (tonight's goal)

Goal: **talk to 迷友 from inside Unity and see the actions.** No real UI or art yet.
Do it first with **Use Sample Replies = ON** (works for everyone). Then, on a computer with Claude Code signed in, turn it **OFF** to test the real AI.

1. Create a new scene called `AITest`.
2. Create an empty GameObject called `AI`.
3. Add these 4 components to it: `ContentLoader`, `ClaudeClient`, `ActionDispatcher`, `AITestHarness`.
4. On `ClaudeClient`, tick **Use Sample Replies** (no Claude needed).
   Press **Play**. The panel should say **"Content: 21 memes"**, and the Console shows `[Claude] Using SAMPLE replies`.
   Later, untick it to use real Claude: the Console then shows `[Claude] Using Claude Code at: …`.
   If the path is wrong, paste the path from Step 5.4 into **Claude Path** on the `ClaudeClient` component.
5. Try the 3 modes:

| Mode | Meme id | Type this | You should see |
|---|---|---|---|
| `chat` | (any) | `還沒，報告還沒寫完…` | 迷友 answers with Chinese + pinyin + English, plus some actions |
| `drop_meme` | `m03` | `(drop the current meme naturally)` | `drop_meme_id: m03` and a `play_meme_scene` action |
| `vibe_check` | `m03` | `真的假的啊！！好好喔！` | `vibe: natural`, a tip, and `place_in_room` |

(With sample replies, `drop_meme` and `vibe_check` are built from `memes.json` for the current meme, so **all 21 memes** can be played without Claude: tapping a practice option gives that option's vibe, typing the meme gives `natural`, anything else gives `no_meme`. `chat` always gives the same answer. With real Claude, answers change.)

6. Read the `▶` lines in the panel. Those are the actions that will move the 3D room later.

If it works: commit your test scene and tell the team in LINE. 🎉

**Next: build the real game scene → [Docs/SCENE_SETUP.md](Docs/SCENE_SETUP.md)** (4 GameObjects, 14 components, ~15 minutes).
After that the whole game runs with placeholders: chat → meme → Meme Lab → practice → vibe check → the room reacts.

---

## 6. How the code works

```
Player says something
   ↓
ClaudeClient  → runs Claude Code on your computer (claude -p) and sends:
                 • system prompt = Content/persona.md + the meme list
                 • MODE (chat / drop_meme / vibe_check)
                 • GAME STATE (current meme, friendship, free spots…)
                 • what the player said
   ↓
Claude must answer in the "buddy_turn" JSON format (schema: Content/buddy_tool.json)
   ↓
BuddyTurn object: lines (zh, py, en, note), drop_meme_id, vibe, tip, better, reply_options, actions, next_meme_id
   ↓
Chat UI shows the lines          ActionDispatcher runs the actions one by one
                                  → events for the 3D room
```

### The files

| File | What it is | Owner |
|---|---|---|
| `Content/memes.json` | All memes: Chinese, pinyin, meaning, origin, examples, practice, 3D needs | Leader |
| `Content/persona.md` | 迷友's personality = the system prompt | Leader |
| `Content/buddy_tool.json` | The exact shape of Claude's answer | Leader (with programmers) |
| `Content/actions_contract.json` | Allowed emotions, actions, moods, room spots, modes | Everyone agrees |
| `Content/room_catalog.json` | Room styles and decor items 迷友 may choose (draft, see Docs/ROOM_STYLES.md) | Leader |
| `Content/sample_replies.json` | Fake 迷友 answers (one per mode) for building without Claude | Leader |
| `Scripts/Content/ContentLoader.cs` | Loads the 4 files above. Has **Reload content** | Programmer A |
| `Scripts/Content/MemeData.cs` | C# classes for memes.json | Programmer A |
| `Scripts/AI/ClaudeClient.cs` | Runs Claude Code (`claude -p`) with your account, keeps short memory. **Keep Claude Running** (ON by default) keeps one Claude Code process open for faster replies | Programmer A |
| `Scripts/AI/BuddyTurn.cs` | C# classes for Claude's answer | Programmer A |
| `Scripts/AI/SampleReplyBuilder.cs` | Sample mode (no Claude): builds 迷友's drop and vibe-check replies from `memes.json` for any meme | Programmer A |
| `Scripts/Game/GameFlow.cs` | The game loop: chat → drop meme → Meme Lab → practice → vibe check → next meme | Programmer A |
| `Scripts/Game/GameState.cs` | Friendship, learned memes, stats; builds the GAME STATE sent to Claude | Programmer A |
| `Scripts/Game/TranscriptLogger.cs` | Saves each conversation to `Logs-Transcripts/` | Programmer A |
| `Scripts/UI/UIStyle.cs` | Palette + helpers to build UI from code | Programmer A |
| `Scripts/UI/ChatUI.cs` | Chat panel: bubbles (zh/py/en/joke note), meme cards, vibe box, choices, input, sticker panel | Programmer A |
| `Scripts/UI/MemeLabUI.cs` | Meme Lab: characters → origin → usage | Programmer A |
| `Scripts/Debug/DebugPanel.cs` | "AI debug" button in the game: actions + last AI JSON | Programmer A |
| `Scripts/Debug/AITestHarness.cs` | Simple test panel for the `AITest` scene | Both |
| `Scripts/World/ActionDispatcher.cs` | Checks each action, then fires a UnityEvent | Programmer B |
| `Scripts/World/RobotController.cs` | 迷友: visor emotions + body moves (placeholder robot until the model arrives) | Programmer B |
| `Scripts/World/MoodController.cs` | 5 mood lighting presets | Programmer B |
| `Scripts/World/RoomSpots.cs` | Greybox room, 8 spots, posters/figures of learned memes, camera position | Programmer B |
| `Scripts/World/MemeSceneSpawner.cs` | Meme scenes: props + robot animation | Programmer B |
| `Scripts/World/RoomStyleController.cs` | Room styles: watches `room.json`, changes lights, windows and decor (disco placeholders included). See Docs/ROOM_STYLES.md | Programmer B |
| `Scripts/World/Placeholder.cs` | Palette + helpers for placeholder 3D objects | Programmer B |

### The 3 modes
- **chat** — small talk. 迷友 replies and may give 2 reply options.
- **drop_meme** — the game asks 迷友 to send a meme naturally in the chat.
- **vibe_check** — the player tried to use the meme. 迷友 says how natural it was (`natural`, `awkward`, `misused`, `no_meme`), gives a tip and a better sentence. Natural → it picks the next meme. Not natural → it explains the mistake and the game asks the **same question again** (more help each try, "Skip" only after 2 mistakes).

### The 6 action types
| Action | Data | What happens in the room |
|---|---|---|
| `buddy_emotion` | `value` = emotion | Robot's visor face changes |
| `buddy_action` | `value` = bounce, jump, laugh, shake, droop, spin, lie_flat, hide | Robot moves |
| `play_meme_scene` | `meme_id` | Spawn the meme's props (`scene_3d.props`) + play `scene_3d.buddy_anim` |
| `set_mood` | `value` = neon, glitch, acid_rain, rave, blackout | Lights + window change |
| `place_in_room` | `meme_id`, `spot` | A poster/figure of the meme appears at that spot |
| `friendship` | `delta` (−3 to 10) | Friendship meter moves |

---

## 7. Your tasks

**All scripts already exist and work together with placeholders** (box robot, greybox room, simple UI built from code).
Your job: **build the scene, test the flow, make it look and feel good, and plug in the real art.**
The scripts listen to `ActionDispatcher` by themselves: don't wire its events in the Inspector.

| Part | Script(s) | Owner | What is done | What YOU do |
|---|---|---|---|---|
| Game flow | `GameFlow`, `GameState` | A | Full loop, fallback when Claude fails | Test every path (natural / wrong / skip / all learned), fix bugs, tune timing |
| Chat UI | `ChatUI`, `UIStyle` | A | Bubbles with zh/py/en, "?" joke notes, meme cards with images, vibe box, choices, input | Make it beautiful with the palette: bubble shapes, avatars, animations, sounds |
| Meme Lab | `MemeLabUI` | A | 3 steps from `memes.json` | Polish: tile flip animation, transitions, layout |
| Sticker panel | inside `ChatUI` | A | Grid of learned memes (with images), tap to send | Style it like LINE stickers |
| Transcript + debug | `TranscriptLogger`, `DebugPanel` | A | Text log per play, "AI debug" overlay | Make the debug panel nice for the class demo |
| Robot | `RobotController` | B | Placeholder robot, 10 emotions, 8 moves, meme animations (tweens) | Import Visual A's model, faces (`Face_<emotion>`) and Animator |
| Moods | `MoodController` | B | 5 lighting presets | Better lighting, window/skybox, post-processing |
| Room + spots | `RoomSpots` | B | Greybox room, 8 spots, posters/figures, camera | Import Visual B's room, place the 8 spots, poster/figure prefabs |
| Meme scenes | `MemeSceneSpawner` | B | Props by name (placeholder boxes) | Add Visual B's prop prefabs (exact names) |
| Friendship meter | `GameState` + `ChatUI` header | A | Bar in the chat header | Optional: show it in the 3D room too |
| Scene + builds | `Main.unity` | B | — | Build it with [Docs/SCENE_SETUP.md](Docs/SCENE_SETUP.md), make playtest builds |

### Order of work
1. **Both:** First test (section 5) in the `AITest` scene.
2. **Programmer B:** build `Main.unity` with `Docs/SCENE_SETUP.md`, push it. **Programmer A:** pull and play it.
3. **Programmer A:** play through 3 memes with sample replies, fix anything broken in the flow/UI.
4. **Both:** polish your parts. **Programmer B** swaps in art as the visual team delivers it.
5. **Leader:** tests with the real AI (section 8).

**Big milestone (end of week 2): one meme works from start to end** — chat → Meme Lab → vibe check → the room reacts. With these scripts you should reach it in the first days; spend the rest of the time on polish and art.

### Next feature: room styles — start only after the main game works
迷友 can **redecorate the lab by itself**: the player asks for a feeling (cosy student room, disco club, craft room), Claude edits `room.json`, Unity checks it and changes the room.
- Full guide with the tasks for Programmer A and B: **[Docs/ROOM_STYLES.md](Docs/ROOM_STYLES.md)**
- Sizes, slots and file names for the art: **[Docs/ROOM_STYLES_VISUAL.md](Docs/ROOM_STYLES_VISUAL.md)**
- Allowed styles, slots and items (leader, draft): `Content/room_catalog.json`
- This replaces the old idea of a `decor` action in `buddy_turn`. Do not add that action.

---

## 8. Hand-off: the leader tests the real AI

When the game is playable with sample replies, the leader tests it with their own Claude account:
1. Leader: install Unity (same version), clone the repo, open the project (or use a programmer's computer).
2. Leader: do **Step 5** (install Claude Code, run `claude`, log in with the leader's account).
3. In Unity, on `ClaudeClient`: **untick Use Sample Replies**.
4. Press Play and play 2–3 memes from start to end. Watch the debug panel / `[Actions]` log.
5. Leader writes down problems (wrong vibe, strange actions, slow replies) and fixes the prompt/memes,
   or opens a GitHub issue for the programmers.
6. If a programmer's computer was used: run `claude`, then `/logout` when done, so the leader's account isn't left signed in.

---

## 9. Daily Git workflow

**How new memes reach the game:** the repo is **private**, so the game cannot download from GitHub by itself.
The leader pushes changes to `Content/` → programmers run `git pull` → right-click `ContentLoader` → **Reload content**. No rebuild needed.

**Shortcut: read the content straight from your repo folder (no copying).**
If your Unity project is NOT the repo folder (for example a separate art-test project), put the repo's Content folder path in
**Remote Base Url** on `ContentLoader`, for example:
```
C:\Users\<you>\Desktop\TeachYouMeme\Assets\StreamingAssets\Content
```
Then `git pull` in the repo folder → **Reload content**. Text and meme images are both read from there.
If the content ever lives in a PUBLIC repo, you can also put its raw address here
(`https://raw.githubusercontent.com/<owner>/<repo>/main/...`). A private repo's raw address does not work (404). Never put a GitHub token in the game.


```
git pull                                 # 1. get the newest work (and the leader's content)
git checkout -b feature/chat-bubbles     # 2. new branch for your task
# ...work in Unity...
git add .
git commit -m "Add chat bubble with pinyin"   # 3. small, clear commit
git push -u origin feature/chat-bubbles
# 4. open a Pull Request on GitHub → the other programmer reviews → merge into main
```

- **Pull often.** Before you start, and before you push.
- **Leader updated the content?** `git pull`, then right-click `ContentLoader` → **Reload content**. No rebuild needed.
- **Daily (LINE group):** one line — *done / next / blocked*.

---

## 10. Problems and fixes

| Problem | Fix |
|---|---|
| `Claude Code was not found` | Do Step 5. Then paste the path from `where claude` / `which claude` into **Claude Path** on `ClaudeClient`. |
| `Claude Code is not signed in` | Open a terminal, run `claude`, log in, `/exit`. Try again. |
| `usage limit is reached` | Your Claude account hit its limit. Wait for the reset, or let the other programmer test. |
| `took longer than 90s` | Claude was slow or busy. Try again. You can raise **Timeout Seconds** on `ClaudeClient`. |
| Replies fail or look strange only with **Keep Claude Running** ON | Untick **Keep Claude Running** on `ClaudeClient` (slower, but starts Claude Code fresh for every reply) and tell Programmer A. |
| `No structured answer` | Claude didn't follow the format this time. Try again; if it repeats, tell the leader (prompt may need fixing). |
| Works in a terminal but not in Unity (Mac) | Unity doesn't see your terminal PATH. Set **Claude Path** to the full path from `which claude`. |
| `No sample reply for mode …` | `Content/sample_replies.json` is missing or has no answer for that mode. Pull again. |
| `Content not loaded yet` | `ContentLoader` is missing from the scene, or a JSON file is broken (see Console). |
| Errors about `Newtonsoft` | You skipped Step 4. |
| Chinese shows as □□□ | You skipped Step 6 (Chinese font). |
| AI sent a strange action | Normal. `ActionDispatcher` skips it. Tell the leader so they can fix the prompt. |
| Merge conflict in a scene | Don't fix by hand. Talk to each other; the scene owner keeps their version. |

---

## 11. Asking Claude for help

Open the repo folder with **Claude Code** (Claude reads this file automatically), or paste this file into Claude chat. Good questions:

- *"Read CLAUDE.md and memes.json. Build a Unity UI prefab for a chat bubble that shows zh, py and en, using TextMeshPro."*
- *"Write a MoodController that listens to ActionDispatcher.onMood and switches 5 URP lighting presets."*
- *"ClaudeClient gives HTTP 400 with this message: … What is wrong?"*
- *"Make the Meme Lab: 3 steps (chars, origin, usage) from the Meme class in MemeData.cs."*

### Notes for Claude (AI assistant)
- Follow the **Golden rules** in section 3. Do **not** edit files in `Assets/StreamingAssets/Content/` or `Docs/` unless the leader asks.
- The game uses **Claude Code with each person's own account** (`claude -p` in `ClaudeClient`). Do not add API keys or switch to the HTTP API unless the leader asks.
- Never log or commit anyone's Claude login files or tokens.
- Use Newtonsoft JSON and the existing classes (`Meme`, `BuddyTurn`, `BuddyAction`) instead of new ones.
- Keep code simple and commented in plain English — the team are students.
- If a change needs a new action, emotion, mood or memes.json field, **stop and say the leader must update the contract first**.
- When unsure about meme meaning or Chinese wording, use `memes.json` as the truth; don't invent.
