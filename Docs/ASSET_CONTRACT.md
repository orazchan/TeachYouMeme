# Asset contract (Visual ↔ Programmer B)

## Format
- Models: **FBX**, 1 unit = 1 m, Y up, pivot at the bottom centre, apply transforms before export.
- Textures: PNG, power of two (512/1024/2048).
- Style: neon cyberpunk dorm in Taipei (see the web prototype): void violet, cyan, magenta, acid yellow.
- Hand-off: Google Drive `/Handoff/<YYYY-MM-DD>/`, plus a short note of what's inside.

## Names (must match exactly — the game finds assets by name)
| Kind | Pattern | Example |
|---|---|---|
| Meme prop | `Prop_<memeId>_<Thing>` | `Prop_m01_RedX` (full list: `memes.json` → `scene_3d.props`) |
| Robot animation | `Anim_Robot_<Name>` | `Anim_Robot_Shocked`, `Anim_Robot_WalkAway` |
| Robot visor face | `Face_<emotion>` | `Face_happy` … one per emotion below |
| Mood look | `Mood_<mood>` | `Mood_neon`, `Mood_glitch`, `Mood_acid_rain`, `Mood_rave`, `Mood_blackout` |
| Room poster/figure | `Poster_<memeId>`, `Figure_<memeId>` | `Poster_m07` |

## Visual A: robot 迷友
- Emotions (visor faces): neutral, happy, laughing, shocked, sad, smug, thinking, sleepy, cracked, angry
- Body actions: bounce, jump, laugh, shake, droop, spin, lie_flat, hide
- Meme animations: see `scene_3d.buddy_anim` per meme in `memes.json`

## Visual B: room
- 8 spots where learned memes appear: wall_left, wall_center, shelf_1, shelf_2, shelf_3, sill, floor_left, floor_right
- Window with Taipei skyline (101) that changes with the mood
- One prop set per meme (`scene_3d.props`)

## Reference images
`Content/images/` has the leader's meme screenshots for reference only. Several show licensed characters or a real person: **redraw every meme with our own robot**, don't copy them into the game.
