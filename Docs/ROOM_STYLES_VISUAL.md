# Room styles guide for the visual team

> Copy of the visual team's doc: https://claude.ai/artifact/2i3ZXNTPm5DeQ3cKxY9dVU (copied 2026-12-22; the leader shares access).
> If the two differ, the doc is right. Style and item names must always match `Content/room_catalog.json`.
> Programmers: your tasks are in [ROOM_STYLES.md](ROOM_STYLES.md).

## What we are making

The player can tell 迷友 "turn this place into a disco", and the lab redecorates itself in front of them. The AI picks from styles and items that you design. It cannot invent new 3D objects.

**You do not build new rooms.** The Meme Lab you already made stays. Each style is a set of changes on top of it:

1. Two window pictures
2. Three light colours
3. Three decor items: one hanging, one on the floor, one on a desk

The lab building, the hologram screens, the MEME LAB sign, 迷友 and the learned-meme posters never change.

A **style** lasts until 迷友 changes it. A **mood** (neon, acid_rain, blackout, rave) is a short reaction on top of the style. You do not need to make a mood version of every style.

## Styles to design

Make `student_room` first and get it working in Unity before you start the next one. The four styles are fixed. The items are a draft: tell the leader if you want to swap one.

| Style | Feeling | Window view | Hanging item | Floor item | Desk item |
|---|---|---|---|---|---|
| `meme_lab` | The lab as it is now | Taipei at night (done) | none | none | none |
| `student_room` | Cosy and warm: alien classmates resting in armchairs | Apartment windows and balconies at night | none | `alien_student` (left), `scorpion_alien` (right), each in an armchair | none |
| `disco_club` | Loud, shiny, party all night | Street full of neon signs and light beams | `disco_ball` | `dj_booth` | `boombox` |
| `craft_room` | Creative, colourful, handmade | Rooftops and plants in warm afternoon sun | `paper_garland` | `easel` | `paint_jars` |

The AI can also mix items, for example the cat plush in the disco club. So each item must look right in every style.

**Alien classmates:** `alien_student` and `scorpion_alien` are the aliens you already made, each sitting in a cosy armchair (prefabs `Decor_alien_student` and `Decor_scorpion_alien` in `Assets/Art/Aliens` of the art project; the alien's legs are posed to sit). They face the player camera by themselves. If they have an idle animation, keep it on their Animator so they move in the room. `gaming_chair` stays in the catalog as a spare floor item.

**Look**

- Same family as the lab: rounded shapes, flat colours, thick dark outlines.
- Keep Void `#1C0F1F` as the base in every style. Give each style its own accent colours on top.
- The three styles must be easy to tell apart in a small, blurry screenshot.
- Taipei 101 may appear in the left window only, as in the current lab.

`disco_club` must not look like the `rave` mood. Keep its lights steady and let the disco ball do the work. Flashing lights and fireworks belong to `rave`.

## Where items go

There are five decor slots. 迷友 chooses which item goes in which slot, so every item must fit any slot of its type.

![Front view of the lab with the five decor slots](room_slots.png)

| Slot type | Slots | Largest size (width × depth × height) | Pivot point |
|---|---|---|---|
| Hanging | `ceiling` | 3.0 × 0.5 × 0.5 m | Top centre |
| Floor | `floor_l`, `floor_r` | 1.2 × 1.2 × 1.6 m | Bottom centre |
| Desk | `desk_l`, `desk_r` | 0.4 × 0.4 × 0.4 m | Bottom centre |

These sizes are a starting point. Place plain boxes of these sizes in the lab with Programmer B first, look through the player camera, and agree on the final numbers before you model.

- Nothing may cover the screens, the sign, the windows or 迷友.
- Learned memes also appear as posters in the lab. Ask Programmer B where they are, and leave that space free.
- In the game, the lab is a small view beside the chat. Check your layout in Unity's Game view, not only in Blender.

## Files to deliver

Give these to Programmer B, one folder per style. The game finds files by name, so copy the style and item names exactly from the styles table.

| File | Example | Format |
|---|---|---|
| Left window picture | `Window_student_room_L` | PNG, same size as your current window pictures |
| Right window picture | `Window_student_room_R` | PNG, same size as your current window pictures |
| Decor item | `Decor_fairy_lights` | FBX plus its PNG textures |
| Style card | `Style_student_room` | One picture: a mock-up of the whole look, plus the light colours below |

**Light colours on the style card:** three hex codes.

- **Main:** the light on 迷友 and the floor
- **Accent:** the strips and glowing parts
- **Shadow:** the colour of the dark areas

**Rules for the models**

- 1 unit = 1 metre, Y up, transforms applied before export.
- Up to about 5,000 triangles and one 1024 texture per item.
- If a part glows, give it its own material and put `Glow` in the material name.
- Animation is optional. If you add one, make it a short loop, such as the disco ball turning.

## Order of work

1. Test the slot sizes with plain boxes, together with Programmer B.
2. Draw the style card for `student_room` and show it to the leader.
3. Make the two window pictures. They change the room the most for the least work.
4. Model the three items.
5. Check everything in Unity through the player camera.
6. Start the next style only when this one works in the game.

If time runs short, a style with only its window pictures and light colours still works. The AI can borrow items from another style.

## Check before you send a style

- [ ] File names match the table exactly
- [ ] Pivot points are correct: hanging items at the top, the others at the bottom
- [ ] Each item fits its slot size
- [ ] The meme on the hologram screen is still easy to read
- [ ] 迷友's face is still easy to see
- [ ] It still looks good in the `rave` and `blackout` moods
- [ ] You can tell the style in two seconds from a small screenshot
