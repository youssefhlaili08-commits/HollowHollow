# HollowHollow

A small 2D action platformer made with **Unity 6 (URP 2D)** and C#, playable on **Android** and in the browser.

You play a tiny masked wanderer lost under the stones. Run, jump and slash your way through two caves, collect the soul orbs and reach the glowing gate.

![Gameplay](docs/hollowhollow-cover.jpg)

## Download

- **Android:** [HollowHollow.apk](apk/HollowHollow.apk). Open it on your phone and allow "install from unknown sources".
- **Play in the browser:** on my portfolio.

## Features

- 2 levels: **The Mossy Cave** and **Crystal Depths** (moving platforms, lifts, spike pits)
- Hero with run / jump (variable height, coyote time, jump buffer) / sword attack with recoil
- Enemies: **Crawler** (patrols its platform) and **Winged spore** (flies toward the player)
- 5-mask health bar, heal masks, invincibility frames and knockback
- Soul orbs, timer and best time per level (saved with PlayerPrefs)
- Menu, pause, Game Over, Level Complete and Win screens
- On-screen touch controls for Android + keyboard / gamepad (new Input System)
- 2D lights (URP Light2D), parallax cave backgrounds, floating spores

## Controls

| Action | Phone | Keyboard |
|---|---|---|
| Move | `<` `>` | A / D or arrows |
| Jump | JUMP | Space / W |
| Attack | ATK | J / X |
| Pause | II | Esc |

## Project structure

```
Assets/HollowHollow/
  Scripts/      HHGame (flow, UI, level loader), HHPlayer, HHEntities (enemies, platforms...), HHArt
  Editor/       HHProjectSetup: menu "HollowHollow" (build APK, build Web, export art)
  Resources/
    Art/        all the pixel-art sprites (PNG), edit them in any paint program
    Levels/     Level1.txt, Level2.txt: the levels, drawn in text
Assets/WebGLTemplates/HollowHollow/   full-screen page for the web build
```

### Make your own level

Levels are plain text files: one character = one tile.

```
#  ground      ^  spikes        o  soul orb      h  heal mask
P  player      G  exit gate     c  crawler       f  flying enemy
L  lantern     M  moving platform (right)        V  lift (up)
.  empty
```

## Build

Open the project with Unity 6000.6, then use the **HollowHollow** menu:
- **Build Android APK** → `Builds/HollowHollow.apk`
- **Build Web (portfolio)** → `Builds/Web`

## Screenshots

| | |
|---|---|
| ![Menu](docs/hollowhollow-menu.jpg) | ![Attack](docs/hollowhollow-attack.jpg) |
| ![Level 2](docs/hollowhollow-level2.jpg) | ![Unity](docs/hollowhollow-unity-play.jpg) |

---
Made by **Youssef Hlaili**: [GitHub](https://github.com/youssefhlaili08-commits)
