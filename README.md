# Teach You Meme · 教你meme

A 3D Unity game where you play an **alien exchange student in Taipei**. Your robot buddy **迷友 (Mí Yǒu)**, powered by Claude, chats with you about daily life, drops **Taiwanese memes**, explains them, and reacts to how you use them. Its decisions change the 3D room (mood lighting, acting out memes, posters on the wall).

> Final project · Topic: Intelligent Interactive Experience. The AI does more than chat: every reply is a structured `buddy_turn` that drives the Unity scene.

## Who owns what

| Folder | Owner | Notes |
|---|---|---|
| `Assets/StreamingAssets/Content/` | **Leader** | memes.json, persona.md (system prompt), buddy_tool.json, actions_contract.json, images |
| `Docs/` | **Leader** | workflow, contracts |
| `Assets/Scripts/AI`, `Assets/Scripts/Content`, UI | **Programmer A** | Claude calls, content loading, chat UI, Meme Lab |
| `Assets/Scripts/World`, scenes | **Programmer B** | room, ActionDispatcher, meme scenes, importing art |
| `Assets/Art/` | **Programmer B imports** | Visual team hands files over via the Drive `/Handoff` folder |

Programmers: never edit `Content/` directly. Ask the leader, or open a PR (CODEOWNERS requires the leader's approval).

## Start here

- Programmers: **[CLAUDE.md](CLAUDE.md)** (step-by-step setup and tasks; Claude Code reads it automatically), then **[Docs/SCENE_SETUP.md](Docs/SCENE_SETUP.md)** (build the game scene)
- Everyone: [Docs/WORKFLOW.md](Docs/WORKFLOW.md)
- Visual team: [Docs/ASSET_CONTRACT.md](Docs/ASSET_CONTRACT.md)

## How the AI loop works

```
Player types / taps a reply
   → ClaudeClient runs Claude Code on this computer (claude -p, the player's own Claude account)
     with persona.md + meme list (system prompt) + MODE + GAME STATE + player text
   → Claude answers in the buddy_turn JSON format (lines with pinyin, vibe, actions, next meme)
   → Chat UI shows the lines   → ActionDispatcher runs the actions in the 3D room
```

Meme Lab content (characters, origin, usage) comes straight from `memes.json`, not from the AI, so it is always accurate.

## Content status (2026-12-22)

19 memes, all from the leader's images, all `status: draft`. The leader verifies each one and sets `status: verified`.
Only memes whose meaning and origin are clear are kept; simplified-Chinese and mainland-origin memes were left out.

- m06 是在哈囉 (2 images) · m11 喔是喔，真的假的 5555 · m12 真的假的啊！！ · m13 漂亮寶貝不幹了 · m14 就是我 · m15 啊你是在衝三小
- m16 87分，不能再高了 · m17 李組長眉頭一皺，發覺案情並不單純 · m18 本來應該從從容容、游刃有餘 · m19 是這樣嗎 · m20 你是在哭喔
- m21 蛋雕！ · m22 修但幾勒 / 先不要 (3 images) · m23 真嗣拿你沒辦法 · m24 好敢講，真是不要臉 · m25 與其噓寒問暖，不如匯筆巨款
- m26 蛤？ · m27 關我屁事 · m28 有本事你就開除我

**One meme, many images:** a meme can list several `images` (versions with the same meaning). 迷友 shows a random one;
when the player answers with the same meme, the game shows a *different* image. `aliases` lists other spellings
(e.g. 是在哈囉？), so the game still recognises the meme in the player's text.

Meme images in `Content/images/` are shown in the game as they are (chat cards and stickers). This is a small class project, so using the original meme images is fine.

Art style and colours: see [Docs/ASSET_CONTRACT.md](Docs/ASSET_CONTRACT.md) (palette: `Docs/palette.jpg`).
