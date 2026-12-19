# Programmers: start here (tonight)

Goal for tonight: **talk to 迷友 from inside Unity and see the actions in the Console.** No real UI or art needed yet.

## 1. Repo + Unity project (Programmer B, ~20 min)
1. Install Git LFS once: `git lfs install`.
2. Create a new **Unity 3D (URP)** project with the team's agreed Unity version.
3. Copy this repo's contents into the project root (so `Assets/StreamingAssets/Content` and `Assets/Scripts` sit inside the project's `Assets/`), commit, push.
4. Everyone else: clone, open in Unity Hub with the same version.

## 2. Packages
Window > Package Manager > `+` > **Add package by name** > `com.unity.nuget.newtonsoft-json`.
(All scripts use Newtonsoft JSON; Unity's JsonUtility can't read the Claude response.)

## 3. API key (each computer)
1. Copy `LocalConfig/claude_config.example.json` to `LocalConfig/claude_config.json` (same folder, project root, next to `Assets/`).
2. Paste the API key the leader gives you. **This file is in .gitignore: never commit it, never paste the key in chat or code.**
3. Model: `claude-haiku-5-5` (fast, cheap). Try `claude-sonnet-5-5` if vibe checks feel weak.

## 4. First test scene
1. New scene `AITest`. Create an empty GameObject `AI`.
2. Add components: `ContentLoader`, `ClaudeClient`, `ActionDispatcher`, `AITestHarness`.
3. Press Play. The panel shows "Content: 15 memes".
4. Try the three modes:
   - **chat** + `還沒，報告還沒寫完…` → 迷友 replies with pinyin + actions.
   - **drop_meme** + meme id `m12` + `(drop the current meme naturally)` → expect `drop_meme_id` and a `play_meme_scene` action.
   - **vibe_check** + meme id `m01` + `母湯！杯子會融化啦！` → expect `vibe: natural`, a tip, `place_in_room`.
5. Watch the `[Actions]` lines in the panel/Console. Unknown values are skipped, not crashes.

## 5. Next (this week)
**Programmer A (AI & chat):** chat UI (bubble with zh / pinyin / en, toggles), meme card, Meme Lab (3 steps from memes.json: chars → origin → usage), reply options + sticker row + free text, save transcripts to `Logs-Transcripts/`.

**Programmer B (3D world):** greybox room with the 8 `room_spots`, placeholder robot (capsule + quad visor), hook `ActionDispatcher` events:
- `onEmotion` → swap visor texture / material
- `onBuddyAction` → play animation (use simple tweens until Visual A delivers)
- `onPlayMemeScene` → spawn `Prop_<id>_*` placeholders listed in `memes.json > scene_3d.props`
- `onMood` → 5 lighting presets (`neon, glitch, acid_rain, rave, blackout`)
- `onPlaceInRoom` → poster/figure at spot
- `onFriendship` → meter

Name every placeholder exactly as in `Docs/ASSET_CONTRACT.md` so real art drops in later.

## Rules
- Don't edit `Assets/StreamingAssets/Content/`. If you need a field or action changed, tell the leader.
- Branches: `feature/<name>`, PR into `main`, one person reviews. Don't both edit the same scene: Programmer B owns `Main.unity`, Programmer A works in prefabs/UI scenes.
- Hot reload: after the leader pushes, `git pull`, then click "Reload content" (no rebuild). If the repo is public, set `ContentLoader.remoteBaseUrl` to the raw GitHub URL and you don't even need to pull.
