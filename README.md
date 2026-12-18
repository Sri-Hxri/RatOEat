# rat O eat: remastered

![title](Docs/title.jpg)

A top-down survival snack. You're a rat in a dark house, and your flashlight is your life. It fades over time, cheese keeps it alive, and the house cat would very much like to meet you.

## Play

Open the project in **Unity 6000.6.2f1** (URP 2D, Input System), open `Assets/RatOEat/Scenes/RatOEat.unity`, then press Play. The whole game builds itself at runtime from `Assets/RatOEat/Resources`, so the scene only needs to exist.

| | |
|---|---|
| Move | Mouse (the rat follows the cursor, as in the original), **WASD** / arrows, or left stick |
| Dash | **Space**, right-click, Shift, or gamepad A / RT (costs a little light and makes noise) |
| Pause | Esc / P / Start |
| Quick retry | R |
| Autopilot (editor only) | F8 |

## What's new

* **Three houses.** The Apartment (the original floor plan, redrawn), The Cottage and The Manor. You unlock each one by surviving long enough in the one before.
* **The cat.** It patrols with glowing eyes, hears dashes and snapping traps, spots you in its vision cone (or if you shine your light at it), and pounces. Hide under beds, sofas, desks and tables to lose it.
* **Mousetraps** hide in the shadows.
* **Power-ups.** The firefly jar stops the fade, the coffee bean gives you speed, and the bell distracts cats. Golden cheese refills your light and is worth 5x.
* **Scoring.** Combos (eat quickly for up to x3), a best score and longest time per house, and lifetime cheese stats.
* **Game feel.** Wall and furniture shadows, moonlight through windows, flickering lamps, a verlet-rope tail, walking feet, squash and stretch, crumb and sparkle particles, screen shake, hit-stop, bloom, a danger vignette with heartbeat, and music that muffles when you pause.
* **Full UI.** Main menu, house select, how-to-play, settings (music, sound effects, screen shake, fullscreen), pause, game over, and an off-screen cheese pointer.
* **New art.** Every asset is redrawn as clean vector art in the original style (`tools/` contains the generators).

<p float="left"><img src="Docs/level1.jpg" width="32%"/> <img src="Docs/level2.jpg" width="32%"/> <img src="Docs/level3.jpg" width="32%"/></p>

## Building for itch.io

Use the **RatOEat** menu in the Unity editor:

* **Build Web (itch.io)** writes `Builds/Web/` (gzip with decompression fallback, plus a custom orange loading page from `Assets/WebGLTemplates/RatOEat`).
* **Build Windows** writes `Builds/Windows/RatOEat.exe`.
* **Build Both** runs both.

Zip the *contents* of `Builds/Web` (with `index.html` at the root) and upload it as an HTML game at 1280×720. Zip `Builds/Windows` without the `*_BackUpThisFolder_ButDontShipItWithYourGame` folder for the download. The page text, cover and screenshots are in `Docs/itch/`.

![gameplay](Docs/screenshot_gameplay.png)

## Project layout

```
Assets/RatOEat/
  Scenes/RatOEat.unity      boot scene (empty on purpose)
  Scripts/Core              Game (state, spawning, scoring), Controls, Sfx (synthesised SFX), Save, Res
  Scripts/World             LevelBuilder (lights, walls, shadows, furniture), NavGrid (A*), LevelData
  Scripts/Actors            Rat, Cat, Tail, Pickup/Trap
  Scripts/FX                CameraRig (follow, shake, post FX), Fx (particles, floating text)
  Scripts/UI                UIKit + Screens (all menus and the HUD)
  Resources/Art|Levels|Audio|Fonts
tools/                      Python art and level generators (cairo)
```

Fonts: Emilys Candy and Fredoka (SIL Open Font License). Music and the eat sound come from the original project.
