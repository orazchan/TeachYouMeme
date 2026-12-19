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
| **Programmer A** — AI & chat | `Assets/Scripts/AI/`, `Assets/Scripts/Content/`, chat UI, Meme Lab UI | 3D room, art |
| **Programmer B** — 3D world | `Assets/Scripts/World/`, the main scene, importing art | Meme content |
| **Visual A** — robot | Robot model, faces, animations | — |
| **Visual B** — room | Room, meme props, light looks | — |

The visual team sends files in Google Drive `/Handoff/`. **Programmer B** puts them into Unity.

---

## 3. Golden rules (for people AND for Claude)

1. **Do not edit `Assets/StreamingAssets/Content/`.** It belongs to the leader. If you need a change, ask the leader.
2. **Never commit the API key.** It lives only in `LocalConfig/claude_config.json`, which git ignores. Never paste it into code, chat or screenshots.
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

### Step 5 · Add your API key (every computer)
1. Go to the `LocalConfig/` folder (next to `Assets/`).
2. Copy `claude_config.example.json` and rename the copy to `claude_config.json`.
3. Open it and paste the key the leader gave you:
   ```json
   { "api_key": "PASTE-KEY", "model": "claude-haiku-5-5", "max_tokens": 1024 }
   ```
4. Check: `git status` must **not** show `claude_config.json`.

### Step 6 · Chinese font
TextMeshPro's default font has no Chinese characters (you will see boxes □□□).
1. Download **Noto Sans TC** from Google Fonts.
2. **Window → TextMeshPro → Font Asset Creator** → make a font asset, set **Atlas Population Mode = Dynamic**.
3. Use this font for all chat text.

---

## 5. First test (tonight's goal)

Goal: **talk to 迷友 from inside Unity and see the actions.** No real UI or art yet.

1. Create a new scene called `AITest`.
2. Create an empty GameObject called `AI`.
3. Add these 4 components to it: `ContentLoader`, `ClaudeClient`, `ActionDispatcher`, `AITestHarness`.
4. Press **Play**. The panel should say **"Content: 15 memes"**.
5. Try the 3 modes:

| Mode | Meme id | Type this | You should see |
|---|---|---|---|
| `chat` | (any) | `還沒，報告還沒寫完…` | 迷友 answers with Chinese + pinyin + English, plus some actions |
| `drop_meme` | `m12` | `(drop the current meme naturally)` | `drop_meme_id: m12` and a `play_meme_scene` action |
| `vibe_check` | `m01` | `母湯！杯子會融化啦！` | `vibe: natural`, a tip, and `place_in_room` |

6. Read the `▶` lines in the panel. Those are the actions that will move the 3D room later.

If it works: commit your test scene and tell the team in LINE. 🎉

---

## 6. How the code works

```
Player says something
   ↓
ClaudeClient  → sends to Claude:
                 • system prompt = Content/persona.md + the meme list
                 • MODE (chat / drop_meme / vibe_check)
                 • GAME STATE (current meme, friendship, free spots…)
                 • what the player said
   ↓
Claude must answer with the tool "buddy_turn" (schema: Content/buddy_tool.json)
   ↓
BuddyTurn object: lines, drop_meme_id, vibe, tip, better, reply_options, actions, next_meme_id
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
| `Scripts/Content/ContentLoader.cs` | Loads the 4 files above. Has **Reload content** | Programmer A |
| `Scripts/Content/MemeData.cs` | C# classes for memes.json | Programmer A |
| `Scripts/AI/ClaudeClient.cs` | Calls the Claude API, keeps short memory | Programmer A |
| `Scripts/AI/BuddyTurn.cs` | C# classes for Claude's answer | Programmer A |
| `Scripts/AI/ClaudeConfig.cs` | Reads the API key file | Programmer A |
| `Scripts/World/ActionDispatcher.cs` | Checks each action, then fires a UnityEvent | Programmer B |
| `Scripts/Debug/AITestHarness.cs` | Simple on-screen test panel | Both |

### The 3 modes
- **chat** — small talk. 迷友 replies and may give 2 reply options.
- **drop_meme** — the game asks 迷友 to send a meme naturally in the chat.
- **vibe_check** — the player tried to use the meme. 迷友 says how natural it was (`natural`, `awkward`, `misused`, `no_meme`), gives a tip and a better sentence, and picks the next meme.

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

### Programmer A — AI & chat
1. Chat UI: each bubble shows **Chinese / pinyin / English** (with buttons to hide pinyin or English).
2. Meme card in chat (image + Chinese + pinyin + "Break it down" button).
3. **Meme Lab** with 3 steps, all from `memes.json`:
   - 拆字 characters (tap a tile → show pinyin + meaning)
   - 出處 origin (lines one by one)
   - 怎麼用 usage (A/B example)
4. Player reply: tap a reply option, send a meme sticker, or type freely.
5. Game flow: `chat` → `drop_meme` → Meme Lab → practice → `vibe_check` → next meme.
6. Save each conversation to a text file in `Logs-Transcripts/` (for the leader).
7. Debug panel in game that shows the last AI JSON (the teacher will love it).

### Programmer B — 3D world
1. Greybox room with 8 spots: `wall_left, wall_center, shelf_1, shelf_2, shelf_3, sill, floor_left, floor_right`.
2. Placeholder robot (a capsule + a quad as the visor).
3. Connect the `ActionDispatcher` events:
   - `onEmotion` → change visor texture/material
   - `onBuddyAction` → play animation (use simple tweens until real animations arrive)
   - `onPlayMemeScene` → spawn placeholders named like the real props (`Prop_m01_RedX`)
   - `onMood` → 5 lighting presets
   - `onPlaceInRoom` → poster/figure at the spot (first free spot if `spot` is empty)
   - `onFriendship` → meter
4. Swap placeholders for real art from the visual team (same names = easy swap).
5. Make the builds for playtests.

**Big milestone (end of week 2): one meme works from start to end** — chat → Meme Lab → vibe check → the room reacts. Placeholders are OK.

---

## 8. Daily Git workflow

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

## 9. Problems and fixes

| Problem | Fix |
|---|---|
| `Missing API key` | You skipped Step 5, or the file name is wrong. It must be `LocalConfig/claude_config.json`. |
| `HTTP 401` | The key is wrong or was turned off. Ask the leader. |
| `HTTP 400` | Read the message under it. Usually a broken request or a wrong model name. |
| `HTTP 429` or `529` | Too many requests / the service is busy. Wait a few seconds and try again. |
| `Content not loaded yet` | `ContentLoader` is missing from the scene, or a JSON file is broken (see Console). |
| Errors about `Newtonsoft` | You skipped Step 4. |
| Chinese shows as □□□ | You skipped Step 6 (Chinese font). |
| AI sent a strange action | Normal. `ActionDispatcher` skips it. Tell the leader so they can fix the prompt. |
| Merge conflict in a scene | Don't fix by hand. Talk to each other; the scene owner keeps their version. |

---

## 10. Asking Claude for help

Open the repo folder with **Claude Code** (Claude reads this file automatically), or paste this file into Claude chat. Good questions:

- *"Read CLAUDE.md and memes.json. Build a Unity UI prefab for a chat bubble that shows zh, py and en, using TextMeshPro."*
- *"Write a MoodController that listens to ActionDispatcher.onMood and switches 5 URP lighting presets."*
- *"ClaudeClient gives HTTP 400 with this message: … What is wrong?"*
- *"Make the Meme Lab: 3 steps (chars, origin, usage) from the Meme class in MemeData.cs."*

### Notes for Claude (AI assistant)
- Follow the **Golden rules** in section 3. Do **not** edit files in `Assets/StreamingAssets/Content/` or `Docs/` unless the leader asks.
- Never print, log, or commit the API key. Never move it out of `LocalConfig/`.
- Use Newtonsoft JSON and the existing classes (`Meme`, `BuddyTurn`, `BuddyAction`) instead of new ones.
- Keep code simple and commented in plain English — the team are students.
- If a change needs a new action, emotion, mood or memes.json field, **stop and say the leader must update the contract first**.
- When unsure about meme meaning or Chinese wording, use `memes.json` as the truth; don't invent.
