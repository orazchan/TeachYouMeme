# Art + Unity hand-off · 26 Dec 2026

From **Han** (visual) to the team.

- **Unity project:** Han shares it in the team Google Drive (it is too different from this repo to merge by itself yet, see section 4).
- **Unity version:** `6000.3.24f1`. Please use exactly this one.
- **Scene:** `Assets/Scenes/ArtTest.unity`

---

## 1. What is finished

| Part | What it does now | Where |
|---|---|---|
| **21 memes** | Every meme has a robot face and a robot animation (10 faces, 11 animations) | `memes.json` (already on GitHub) |
| **Home screen** | Aliens with suitcases, title, start button. The chat waits until the player presses start | `TYMShell` |
| **Tabs** | Home, Meme Lab, My Memes, Settings | `TYMShell` |
| **Room buttons** | Meme Lab, Student Room, Disco Club, Craft Room, under the 3D view | `TYMShell` |
| **4 room styles** | Each room has its own lights, title board, windows and objects | `TYMStyleArt` |
| **Meme images on holograms** | Centre = the meme 迷友 is showing now. Left and right = the newest two learned memes | `TYMMemeScreens` |
| **4 window modes** | Change with the player's answers (section 2) | `TYMMoodRules` |
| **"AI debug" button** | Hidden. The `DebugPanel` component is only switched off, so tick it to get it back | `DebugPanel` |

All `TYM…` scripts are in `Assets/Art/Scripts/`.

### The 4 rooms

| Room | Light colour | Objects |
|---|---|---|
| Meme Lab | Green | The lab |
| Student Room | Warm yellow (3000K) | Two aliens on sofas, moving a little |
| Disco Club | Pink. Only the ceiling and the stage floor flash | Scorpion DJ, dancing alien, 4 disco balls |
| Craft Room | Cyan | Two empty drawing stands, curtains, pens, boxes, paper rolls |

In every room the title board, window lights and table lights are **white and steady**.

---

## 2. Window modes

| When | Mode |
|---|---|
| New meme | `neon` (normal) |
| 1st mistake | `acid_rain` |
| 2nd mistake or more on the same meme | `blackout` |
| Natural answer | `rave` (fireworks) |

- A mistake = the vibe check says anything except `natural`. The AI still decides that.
- `acid_rain` and `blackout` show **only** after mistakes. If the AI asks for them at another time, the room stays `neon`.
- `glitch` is not used any more.

---

## 3. Open and test it

1. Unzip the project. In Unity Hub: **Add → Add project from disk**. The first opening is slow, because Unity rebuilds its `Library` folder.
2. You need **Git** installed and internet the first time (one package comes from GitHub).
3. Open `Assets/Scenes/ArtTest.unity`.
4. **No Claude Pro?** Tick **Use Sample Replies** on `ClaudeClient`. It is OFF now.
5. Clear **Remote Base Url** on `ContentLoader`, or put your own folder there. It still has one teammate's path. On other computers the game uses the local copy, but the Console shows yellow warnings.
6. Press **Play**. Shortcuts while playing, in the menu **TYM → Test**:
   - `Meme Lab`, `Student Room`, `Disco Club`, `Craft Room`
   - `Wrong answer`, `Right answer`, `Go to next meme`
   - `Learn next meme`

**Red Console lines about `TraceRenderingLayerMask.urtshader`** come from Unity's own package. They are harmless.

**Don't remove the `unity-mcp` package** without adding `com.unity.nuget.newtonsoft-json` first. The project gets Newtonsoft JSON through it.

---

## 4. Important: the Unity project and GitHub are different

**Newer on GitHub, missing in the Unity project:**

| File | What is missing |
|---|---|
| `Scripts/Game/GameFlow.cs` | 迷友 explains the mistake and asks the same question again; skip only after 2 mistakes |
| `Content/persona.md`, `Content/buddy_tool.json` | The AI rules for that same feature |
| `Scripts/World/RoomStyleController.cs` | The last student room changes |

**Changed in the Unity project, not on GitHub:**

| File | What changed |
|---|---|
| `Scripts/Game/GameFlow.cs` | Waits for the home screen; "Break it down" can open the lesson again |
| `Scripts/UI/ChatUI.cs`, `MemeLabUI.cs`, `UIStyle.cs` | Chat bubbles, Pinyin/English buttons, lesson layout |
| `Scripts/World/RobotController.cs` | Plays the real robot animations |
| `Scripts/World/MemeSceneSpawner.cs` | Shows the meme image on the hologram, no placeholder boxes |
| `Scripts/Debug/DebugPanel.cs` | Button position |
| `Assets/Art/` | All art and all `TYM…` scripts |

`GameFlow.cs` changed on **both** sides, so please merge it by hand. Don't just replace it.

---

## 5. Next tasks

**Programmer A**
- [ ] Merge `GameFlow.cs`, and copy the newer `persona.md` and `buddy_tool.json` into the Unity project.
- [ ] Play 3 memes from start to end. Check: right answer, 1 mistake, 2 mistakes, skip.

**Programmer B**
- [ ] Put the newer `RoomStyleController.cs` into the Unity project, then check all 4 rooms.
- [ ] Put the Unity project into this repo (with Git LFS), so everybody works on the same version.
- [ ] Add `ArtTest` to the build scenes. Now only `SampleScene` is in the list.

**Leader**
- [ ] Test with the real AI. The holograms and window modes were tested only with the shortcuts above, not with real Claude answers.
- [ ] `paper_garland` is still a default Craft Room item in `room_catalog.json`, but it is hidden in Unity because it covered the centre hologram. Keep it or remove it from the list?
- [ ] Is it OK that `acid_rain` and `blackout` show only after mistakes?

**Han**
- [ ] Fix the art and the rooms after the team's feedback.

---

## 6. Please don't change by accident

- The main camera, the robot and the home screen aliens: their positions are set by hand.
- To change a room's look, select the `MemeLab` object and use the `TYMStyleArt` component. Changes made during Play are lost when you stop.
- **TYM → Room Styles → Set up style art** resets the room colours to the values in `TYMStyleArtSetup.cs`.
