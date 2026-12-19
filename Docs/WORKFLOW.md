# Team workflow

## Roles
| Person | Owns | Hands to |
|---|---|---|
| Leader | memes.json, persona.md, action contract, playtests, final say on content | everyone |
| Programmer A | Claude client, content loading, chat UI, Meme Lab, vibe check flow, debug panel | Leader (playtest builds) |
| Programmer B | room scene, camera, ActionDispatcher, meme scenes, art import, build | Leader |
| Visual A | robot 迷友: model, rig, visor emotions, animations | Programmer B via Drive /Handoff |
| Visual B | room, meme props, mood lighting looks, UI style | Programmer B via Drive /Handoff |

## Two contracts (agree in week 1, change only together)
1. **Data contract:** `Content/memes.json` fields + `Content/actions_contract.json` (emotions, actions, moods, spots, modes).
2. **Asset contract:** `Docs/ASSET_CONTRACT.md` (formats, scale, names).

## Where files go
```
Leader:      edit content → commit to /Assets/StreamingAssets/Content (GitHub)
Visual:      export FBX/PNG → Google Drive /Handoff/<date>/  → Programmer B imports into /Assets/Art
Programmers: /Assets/Scripts, /Assets/Scenes, /Assets/Prefabs (GitHub, feature branches + PR)
```
Visual team doesn't need Git or Unity.

## Working in parallel
- Programmers use **greybox placeholders with the final names**; art replaces them later.
- Programmer A tests with the AITestHarness and saved JSON responses before the real UI exists.
- Leader finishes 3 memes fully first (verified), then the rest.
- Each meme in `scene_3d` lists the props/animations it needs: that's the visual team's task list.

## A meme is DONE when
1. Leader set `status: verified` (pinyin + origin checked)
2. Props in game (no placeholders)
3. Robot animation/emotion in game
4. Leader played it with the real AI: chat → Meme Lab → vibe check → room changes

## Rhythm
- **Daily (LINE group):** one line each: done / next / blocked.
- **Weekly (30 min):** Programmer B runs the latest build; leader playtests; update the task board (one card per meme).

## Milestones (adjust to the real deadline)
| Week | Leader | Programmer A | Programmer B | Visual A | Visual B |
|---|---|---|---|---|---|
| 1 | Contracts, persona, 3 memes verified | Claude works in Unity, basic chat UI | Greybox room, ActionDispatcher hooked | Robot blockout + style | Room blockout + moodboard |
| 2 | 6+ memes verified, tune prompt | Meme Lab, vibe check, reply options | All actions visible on greybox | Robot model + rig, 3 emotions | Room final, props for 3 memes |
| 3 | 10+ memes verified | Content hot reload, debug panel, transcripts | Real art swapped in, all meme scenes | All emotions + animations | All props, 5 mood looks |
| 4 | Playtest + final prompt | Bug fixing | Polish, build | Polish | UI polish, poster |

**Key milestone (end of week 2):** one meme works end to end (chat → Meme Lab → vibe check → room reacts), placeholders allowed.
