# Asset contract (Visual ↔ Programmer B)

## Format
- Models: **FBX**, 1 unit = 1 m, Y up, pivot at the bottom centre, apply transforms before export.
- Textures: PNG, power of two (512/1024/2048).
- Style: see **Colour palette** below (`Docs/palette.jpg`).
- Hand-off: Google Drive `/Handoff/<YYYY-MM-DD>/`, plus a short note of what's inside.

## Colour palette (chosen by the visual team)
Alien / robotic palette, inspired by Gillet. Picture: `Docs/palette.jpg`.

| Name | Hex | Use |
|---|---|---|
| Void | `#1C0F1F` | backgrounds (room walls, night sky, UI background) |
| Alien plum | `#7A1452` | main colour (player/alien side, UI buttons, chat bubbles) |
| Slime green | `#86D24A` | main colour (迷友 robot body, highlights, "natural" vibe) |
| Ink | `#111111` | outlines (thick, on everything) and the robot's visor |
| Paper | `#EFEBE2` | panels (chat panel, Meme Lab cards, posters) |
| Signal pink | `#F2A7CF` | accent (robot eyes and antenna, notifications, small details) |

- **Ratio:** 60% void · 25% plum + green · 10% paper · 5% pink.
- **Look:** flat colours, rounded shapes, thick black (Ink) outlines.
- **迷友 robot:** slime-green head, black visor, pink eyes, pink antenna tip (as in the palette sheet).
- **Moods** (`neon, glitch, acid_rain, rave, blackout`) are lighting changes on top of this palette, e.g. glitch = flicker + plum/pink tint, rave = green/pink party lights, blackout = mostly void with the visor glowing.

## Names (must match exactly — the game finds assets by name)
| Kind | Pattern | Example |
|---|---|---|
| Meme prop | `Prop_<memeId>_<Thing>` | `Prop_m03_QuestionMarks` (full list: `memes.json` → `scene_3d.props`) |
| Robot animation | `Anim_Robot_<Name>` | `Anim_Robot_Shocked`, `Anim_Robot_WalkAway` |
| Robot visor face | `Face_<emotion>` | `Face_happy` … one per emotion below |
| Mood look | `Mood_<mood>` | `Mood_neon`, `Mood_glitch`, `Mood_acid_rain`, `Mood_rave`, `Mood_blackout` |
| Room poster/figure | `Poster_<memeId>`, `Figure_<memeId>` | `Poster_m03` |

## Visual A: robot 迷友
- Emotions (visor faces): neutral, happy, laughing, shocked, sad, smug, thinking, sleepy, cracked, angry
- Body actions: bounce, jump, laugh, shake, droop, spin, lie_flat, hide
- Meme animations: see `scene_3d.buddy_anim` per meme in `memes.json`

## Visual B: room
- 8 spots where learned memes appear: wall_left, wall_center, shelf_1, shelf_2, shelf_3, sill, floor_left, floor_right
- Window with Taipei skyline (101) that changes with the mood
- One prop set per meme (`scene_3d.props`)

## Meme images
`Content/images/` has the meme images (from the leader). The game shows them as they are in chat cards and the sticker panel.
This is a small class project, so original meme images (including licensed characters or real people) are fine. Visual B can still frame them with the palette (Paper border, Ink outline) so they match the game.
