# Room styles: guide for programmers

迷友 can redecorate the lab by itself. The player asks ("turn this place into a disco"), Claude edits one file called `room.json`, and Unity checks the file and changes the 3D room.

**Status (2026-12-24):**
- ✅ `Scripts/World/RoomStyleController.cs` (Programmer B's part) is written: it watches `room.json` and changes the room.
  The disco items (disco ball, DJ booth, boombox) are placeholders that already look like what they are. Other items are labelled boxes.
- ⬜ `RoomAgent.cs` (Programmer A's part: Claude edits `room.json`) is not written yet.
- Tested only by compiling. Nobody has run it in Unity yet.

The visual team has its own guide: **[ROOM_STYLES_VISUAL.md](ROOM_STYLES_VISUAL.md)** (item sizes, colours, file names, files to deliver).

---

## 1. How it works

```
Player: "turn this place into a disco"
   ↓
RoomAgent (Programmer A)            starts a second Claude Code process, separate from the chat
   ↓
Claude reads room_catalog.json, then edits room.json
   ↓
RoomStyleController (Programmer B)  sees that the file changed, checks it, changes the room
```

- **Why a file?** Reading and editing files is what Claude Code is built for. The room is a file that 迷友 owns, so it can look at the room, change one thing, and leave the rest alone.
- **Claude decides, Unity acts.** Claude never touches Unity objects. A bad value is skipped and logged, like in `ActionDispatcher`.
- **The chat stays fast,** because this runs in its own process in the background.

### Style and mood are different things

| | Style (new) | Mood (exists) |
|---|---|---|
| Example | `disco_club` | `rave` |
| Lasts | Until 迷友 changes it, also after you quit the game | A short reaction |
| Changes | Window pictures, base light colours, decor items | Lights and window, on top of the style |
| Set by | `room.json` | `set_mood` action |

The four styles are `meme_lab` (default), `student_room`, `disco_club` and `craft_room`.

**Rule:** mood `neon` means "show the style's own look". Any other mood covers the style for a while. When the mood goes back to `neon`, the style shows again.
`disco_club` uses steady lights and a turning disco ball. Flashing lights and fireworks belong to the `rave` mood only, so players can tell them apart.

---

## 2. The two files

### `Content/room_catalog.json`: what is allowed (leader owns it)
Styles, slots and items. Do not edit it; ask the leader.

| Slot | Takes items of type |
|---|---|
| `ceiling` | ceiling |
| `floor_l`, `floor_r` | floor |
| `desk_l`, `desk_r` | desk |

Decor slots are **not** the 8 meme spots (`wall_left`, `shelf_1`…). Those stay for posters and figures of learned memes. Do not place a decor slot on top of a meme spot.

### `room.json`: the room right now (Claude edits it)
It lives in `Application.persistentDataPath/MiyouWorld/`, not in the repo, so each player has their own room.

```json
{
  "style": "disco_club",
  "decor": {
    "ceiling": "disco_ball",
    "floor_l": "dj_booth",
    "floor_r": "",
    "desk_l": "",
    "desk_r": "cat_plush"
  },
  "say": { "zh": "舞廳開張囉！", "py": "Wǔtīng kāizhāng luo!", "en": "The disco is open!" }
}
```

- An empty slot is `""`.
- `say` is what 迷友 says in the chat when the room changes.
- If the file does not exist, create it with style `meme_lab` and empty slots.

---

## 3. Programmer B: make the room change

**Script:** `Scripts/World/RoomStyleController.cs` (done, with placeholders).

### Add it to the scene (5 minutes)
**In the repo's greybox scene (`Docs/SCENE_SETUP.md`) only step 1 is needed:** the slots, two small desks and the window are set up automatically.

1. Select the `Room` object → **Add Component → Room Style Controller**. The 4 styles and their placeholder colours fill in by themselves.
2. Optional: drag the two window **renderers** (the pictures) into **Window Left** and **Window Right**. Without them the windows don't change.
3. Right-click the component → **Create decor slots**. 5 empty objects appear under `Room/DecorSlots`, near 迷友.
   Move them in the Scene view (ceiling above the screens, floor_l / floor_r on the floor, desk_l / desk_r on a desk), then **save the scene**.
4. Press **Play**. Buttons at the bottom-left switch the style. Click **disco_club**.
   You can also open `room.json` (the Console prints its path) in Notepad, change `"style"`, and save.
5. When Visual B's models arrive, add them to **Decor Prefabs** (id + prefab), or put them in `Resources/Decor/Decor_<id>`. Their colours and window pictures go in **Styles**.

| Problem | Fix |
|---|---|
| Console: `room_catalog.json not found` | Pull the repo. If you don't use **Remote Base Url**, copy `room_catalog.json` into `StreamingAssets/Content`. |
| The disco ball's coloured spots don't show | Too many lights for URP. In the URP asset, use **Forward+**, or raise **Additional Lights → Per Object Limit**. |
| The style colours disappear right away | Another script (e.g. `TYMLabMood`) sets the lights every frame. It must only set them when the mood changes. |
| Items appear in the wrong place | Move the slots (step 3). Items sit at the slot's position; their front faces −Z. |

### What the script does (for reference)

1. **Slots.** Add 5 empty GameObjects named `ceiling`, `floor_l`, `floor_r`, `desk_l`, `desk_r`. First put plain boxes in them, using the sizes in [ROOM_STYLES_VISUAL.md](ROOM_STYLES_VISUAL.md#where-items-go). Check them in the Game view together with the visual team, **before** they model anything.
2. **Style list in the Inspector.** For each style: `id`, left window picture, right window picture, main / accent / shadow colour.
3. **Item list in the Inspector.** For each item: `id` and prefab (`Decor_<id>`). If there is no prefab yet, show a coloured box with the item's name (use `Placeholder`).
4. **Watch the file.** Check the last write time of `room.json` every 0.5 s in a coroutine. Do not use `FileSystemWatcher`: its events arrive on another thread, where Unity calls fail.
5. **Check, then apply:**

| Problem in the file | What to do |
|---|---|
| Not valid JSON | Claude may still be writing. Keep the old room and try again at the next check |
| Unknown style | Keep the current style, write a log line |
| Unknown item, or wrong type for the slot | Leave that slot as it is, write a log line |
| Same as now | Do nothing |

6. **Make the change visible.** Dim the lights (0.5 s), swap everything, bring the lights back (0.5 s), and let new items pop in (`RoomSpots` has a `PopIn` you can copy). Let 迷友 `spin` or `jump`. This is the best moment of the demo.
7. **Work with the mood.** `MoodController` (and `TYMLabMood` / `TYMWindowView` in the art project) must use the style's colours and window pictures when the mood is `neon`.
8. **Tell the chat.** It fires `OnRoomChanged` and shows the `say` line in the chat.

**You can build and test all of this without Claude:** open `room.json` in Notepad, change the style, save, and watch the room.

---

## 4. Programmer A: let 迷友 edit the file

**New script:** `Scripts/AI/RoomAgent.cs`, on the `Systems` object.

1. **Load the catalog** in `ContentLoader` like the other files. If it is missing, turn the feature off and log it. The game must still start.
2. **Prepare the folder** `MiyouWorld/`: copy `room_catalog.json` into it at every start, so Claude can read it there. Put nothing private in this folder.
3. **Add a "Redecorate" button** in the chat UI. It opens a text box ("How should the room feel?") and 2 or 3 quick choices. A button is safer than guessing from normal chat, because in the chat step every message already means "now drop the meme".
4. **Start Claude Code** in that folder. Reuse the process code in `ClaudeClient.RunOnce`, but with these arguments:

```
claude -p "Do the task you received on stdin."
  --restricted
  --tools "Read,Edit"
  --permission-mode acceptEdits
  --permission-prompts none
  --system-prompt-file <room prompt>
  --model haiku  --max-turns 10  --output-format json
  --no-session-persistence  --strict-mcp-config  --disable-slash-commands
```

> ⚠️ **Keep `--restricted` and `--tools "Read,Edit"`.** Players can type anything, and that text goes to Claude.
> These two settings keep Claude inside the `MiyouWorld` folder and stop it from running commands on the computer. Never add `Bash`.

5. **The room prompt** (the leader writes the final text; start with this):

```
You are 迷友, a sassy robot. Your room is the file room.json in this folder.
1. Read room_catalog.json and room.json.
2. Edit room.json so the room fits the player's request.
   Use only styles, slots and items from the catalog. An item's type must match the slot's type.
   Change only what the request needs. Empty slot = "".
3. Write "say": one short line (max 14 characters) in Taiwan Mandarin, with pinyin and English.
If the request does not fit any style, choose the closest one and joke about it in "say".
Edit no other file.
```

6. **On stdin,** send the player's request and the friendship score.
7. **While waiting,** show "迷友 is redecorating…". Allow one request at a time. The chat keeps working.
8. **If Claude fails,** keep the old room and let 迷友 say it is too lazy today. Write the real error in the Console.
9. **Sample mode (no Claude account):** pick the next style in the catalog, write its `default_decor` into `room.json`, and use a fixed `say` line. Then everyone can test the full path.

The arguments above are accepted by Claude Code 2.1.353, but nobody has tested them with a signed-in account yet. Test this first, before you build the UI.

---

## 5. Order of work

| Step | Who | Done when |
|---|---|---|
| 1. Slots with plain boxes | B + visual team | Everyone agrees on sizes in the Game view |
| 2. Edit `room.json` by hand → room changes | B | ✅ Script written; test it in the scene |
| 3. Sample mode + Redecorate button | A | Full path works without Claude |
| 4. Real Claude edits the file | A + leader | 5 different requests all give a valid room |
| 5. `student_room` art | Visual team → B | It looks good in every mood |
| 6. Other styles | Visual team → B | One at a time |

Steps 1 and 2 do not wait for art. Step 4 does not wait for step 5.

## 6. Test before the demo

- [ ] "Turn this into a disco" changes the style
- [ ] "Just add a cat plush" changes one slot and keeps the rest
- [ ] "Make it a spaceship" gives the closest style and a joke, not an error
- [ ] Quit and start again: the room is still the same
- [ ] A natural vibe check still starts `rave`, and the style comes back after it
- [ ] Meme posters still appear and nothing covers them
- [ ] Turn off the internet: the game keeps going
- [ ] To reset the room, delete the `MiyouWorld` folder
