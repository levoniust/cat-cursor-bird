# Cat Cursor

Your mouse pointer, replaced by a little cat that runs after your mouse. Or a fox. Or a bunny. Or a bird — a jenday or a green-cheeked conure.

![The jenday conure standing, flying, squawking, eating a fry, walking away, pecking, dizzy and asleep. New in this fork](docs/jenday.png)

![The green-cheeked conure standing, walking, flying, pecking, squawking, eating a fry and dizzy on its back. New in this fork](docs/conure.png)

![Characters running and talking](docs/demo.gif)

*This fork adds two birds (see [`BIRD-FORK.md`](BIRD-FORK.md)). The demo and character sheets above are upstream renders, made on a Mac — rebuild to see the bird in them; the promo sources already include it (`promo/main.swift`).*

**[Download for Mac](https://github.com/brocketdesign/cat-cursor/releases/latest/download/Cat-Cursor.zip)** · macOS 14 or later, Apple Silicon and Intel

**[Download for Windows](https://github.com/brocketdesign/cat-cursor/releases/latest/download/Cat-Cursor-Windows.zip)** · Windows 10 or 11, new and a little less tested

[Watch the video](https://github.com/brocketdesign/cat-cursor/releases/latest/download/cat-cursor-square.mp4)

## Install on a Mac

1. Download and open the zip, then drag **Cat Cursor** to your Applications folder.
2. Open it. macOS blocks it the first time, because the app isn't registered with Apple (that needs a paid developer account).
3. Go to **System Settings > Privacy & Security**, scroll down and click **Open Anyway**. You only do this once.

## Install on Windows

1. Download the zip, right-click it and choose **Extract All**.
2. Open **Cat Cursor.exe**. Windows shows a blue warning, because the app isn't signed (that needs a paid certificate). Click **More info > Run anyway**.

There is nothing else to install. The cat's icon sits next to the clock, and Control-Alt-Shift-C turns it on or off. To remove the app, quit it from that icon and delete the file.

## Turning it off

The app asks for no permissions and never goes online. On a Mac, to turn the cat off, press Control-Option-Command-C or use its menu bar icon. Quitting brings your normal arrow back.

## What it does

![Every reaction](docs/reactions.png)

Clicks, scrolling, purring and dizzy falls have soft sound effects, and each animal has its own voice. Turn them on or off in the app's icon menu, or set the volume in the **Cursor** tab.

It also has a ball of yarn you can throw around the screen (in the same menu).

## Toys

![Batting yarn, stalking a wind-up mouse, swatting a feather, hugging a plush fish](docs/toys.png)

Leave the mouse alone for a few seconds and your cat starts to play. Pick its toy in the **Cursor** tab: a ball of yarn, a wind-up mouse, a feather, a plush fish, a surprise, or nothing.

## 14 characters

![The built-in characters](docs/characters.png)

Two of the 14 are birds: the jenday conure (yellow head, orange-red belly, green wings with blue tips, black beak) and the green-cheeked conure (green back and wings, yellow chest, orange head). This sheet predates them; regenerate with `promo poster docs/characters.png` on a Mac to include it.

## 3 reptiles (Windows only for now)

![Beardie the bearded dragon, Cleo the snake and the corn snake](docs/reptiles.png)

Beardie the bearded dragon runs on two legs and puffs up a dark beard. Cleo, a red corn snake, slithers, coils up to rest and rolls like a hoop, and so does her cousin in the usual corn snake colours. Hold the right mouse button and drag: Beardie hangs on to the pointer with its tongue, a snake is pulled along by its tail, and a bird by one foot.

## A crown and a tiara (Windows only for now)

![A black cat, Cleo and a fox with a gold crown, a bunny and a jenday conure with a silver tiara](docs/crowns.png)

They fit every character. The colour under **Wearing** is the colour of the jewels.

## 6 superheroes (Mac only for now)

![Voltpaw, Emberfox, Frostbun, Bouldor, Duskclaw and Novahound](docs/heroes.png)

Move fast or click to see their powers: lightning, fire, ice, earthquakes, shadow smoke and stars. They're at the end of the **Styles** row. You can also give a cape, a hero suit or a power to your own characters.

[Watch them in action](https://www.youtube.com/shorts/15-0VEQwVsY)

## Your language

![The language picker, where every language has its own meow](docs/languages.png)

English, 简体中文, Français, 日本語 and Español. The app follows your computer, and the speech bubble at the top of its window changes it.

Yours isn't there? Click the speech bubble, then **Create a language…**. You get a small text file to translate, and **Add a language…** puts it in the app right away. To share it with everyone, see [how to translate](Languages/README.md).

## Full-screen programs

The pet leaves games, films and presentations alone. With more than one screen it runs into the edge of its own, POW!, and waits there until your mouse comes back. With one screen it goes away until you leave the program.

## Saving power

**Save power** in the **Cursor** tab draws fewer pictures per second. Each picture looks the same, the movement is a little less smooth. It is off unless you turn it on.

## Make your own

Change the colours, pattern, eyes, ears, tail and accessories, use any emoji or your own picture, or press **Surprise me**. The app's icons change to match.

The settings come in two designs, red yarn and golden cat parts. Switch between them at the top of the window.

![The settings in both designs](docs/make-your-own.png)

## Build it yourself

`./build.sh` builds the app, zips it and installs it in `~/Applications`. It needs Xcode's command line tools and nothing else.

| File | What's in it |
|---|---|
| `Pose.swift` | The moves |
| `Rig.swift` | The bones |
| `Bird.swift` | The bird's own body and moves |
| `Renderer.swift` | The GPU drawing |
| `Cells.swift` | Which bones each part of the picture needs, so drawing stays cheap |
| `Follower.swift` | Reactions to the mouse |
| `Style.swift` | The built-in characters |
| `Powers.swift` | The superheroes' powers |
| `Toys.swift` | The toys, and how they are played with |
| `Play.swift` | The two designs of the settings, and the Mac menu |
| `Lang.swift` | Languages, with one file each in `Languages/` |

The Windows version is in `windows/` (C#, no extra packages). `dotnet build windows` makes it on a Windows PC, and GitHub builds and tests every change.

On a Mac, your own styles are saved in `~/Library/Application Support/Cat Cursor/styles.json`. `CATCURSOR_DIR=$(mktemp -d) "build/Cat Cursor.app/Contents/MacOS/CatCursor" --logictest` runs the checks without moving your pointer. `promo/` draws the video and pictures, and `promo/sound.py` makes every sound and the music.

Inspired by the "Cat cursor" concept by [bitan paul (@bitan_builds)](https://x.com/bitan_builds/status/2136065279038029899). All code and drawings here were made from scratch.
