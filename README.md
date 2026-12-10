# Raulette

> A turn-based survival game inspired by *Buckshot Roulette*, set at night in the teachers' room of **Institut Lacetània**.

![Raulette main menu](Media/Capturas/Final/01-menu-principal.png)

**Raulette** is a game for **two players on the same computer**. You sit face to face with a gun loaded with a mix of live and blank rounds, and take turns deciding who to aim at. The **items** you receive on every reload can change the course of the match. The winner is whoever survives two rounds.

It is the project for the **Intermodular Project** module of the 2nd year of CFGM SMX (2026‑2027). The name is a play on *roulette* and **Raúl**, one of the teachers you can pick as a character.

| | |
|---|---|
| **Version** | 1.0.0 |
| **Platform** | Windows 64-bit |
| **Players** | 2, turn-based, on the same computer |
| **Controls** | Mouse and keyboard |
| **Language** | In-game text is shown in Catalan and Spanish at the same time (no language selector) |
| **Size** | About 250 MB |

---

## Contents

1. [Download and run](#1-download-and-run)
2. [How to play](#2-how-to-play)
3. [Items](#3-items)
4. [Controls](#4-controls)
5. [Video and sound settings](#5-video-and-sound-settings)
6. [Troubleshooting](#6-troubleshooting)
7. [Credits](#7-credits)
8. [License and attribution](#8-license-and-attribution)
9. [For developers](#9-for-developers)

---

## 1. Download and run

You need a **64-bit Windows** PC with [Git](https://git-scm.com/downloads) installed. The full repository is over 1 GB (it includes the Unity project and the working files), so the easiest way is to **download only the game folder**.

### Option A: the game only (recommended)

Open a terminal (for example **Git Bash**) in the folder where you want to keep it and run:

```bash
git config --global core.longpaths true
git clone --filter=blob:none --no-checkout https://github.com/iuer0/raulette
cd raulette
git sparse-checkout set --cone Raulette-Final/JuegoWindows
git checkout main
```

The game ends up in **`raulette/Raulette-Final/JuegoWindows/`**.

> **MSYS2:** there, `~` is not your Windows user folder but `C:\msys64\home\<user>`. Type `explorer .` in the terminal to open the folder, or clone into a Windows path instead (for example `cd /c/Games`).

### Option B: the whole repository

```bash
git clone https://github.com/iuer0/raulette
```

You can also use **Code ▸ Download ZIP** on the GitHub page and extract it, but that is the heaviest download.

### Run it

Double-click **`Raulette.exe`**.

- **Do not copy or move the `.exe` on its own.** It has to stay next to the `Raulette_Data/` and `MonoBleedingEdge/` folders and the `UnityPlayer.dll` file.
- If **Windows SmartScreen** warns about an "unrecognized app", click **More info ▸ Run anyway**. The build is not digitally signed.
- The game starts with an intro. Hold **Space** to skip it.

---

## 2. How to play

### Before you start

1. In the main menu, click **JUGAR** (the in-game tutorial explains the rules before your first match).
2. **Each player picks a character** out of four: **Guille**, **Raúl**, **Joan Ramon** and **Albert**. Both players cannot pick the same one.

![Character selection](Media/Capturas/Final/02-seleccion-personajes.png)

3. A short first-person walk takes you into the teachers' room. You sit face to face and the match begins.

![The table at the start of a match](Media/Capturas/Final/03-mesa-inicio-partida.png)

### Network play (LAN)

Two players can also play on **two computers on the same network**: **EN RED** ▸ **CREAR PARTIDA** on one (it shows its IP), **EN RED** ▸ **UNIRSE** with that IP on the other. Each player picks their own character and plays from their own seat. Network play is new and still being tested on real computers; setup, troubleshooting and the test checklist are in [Docs/PVP-GUIA.md](Docs/PVP-GUIA.md) (Spanish).

### Rules

- A match lasts **up to three rounds**, with **2, 4 and 6 lives** respectively. **Whoever wins two rounds wins the match.**
- On every load the gun gets **4 to 8 rounds**, with **at least one live and one blank**. The game announces how many of each there are, but not in which order they will come out.
- On your turn you aim **at your opponent** or **at yourself** and fire:
  - **Live round:** whoever is hit loses one life.
  - **Blank round:** no damage.
  - If you shoot **yourself** and it is a **blank**, you **keep your turn**. In any other case, the turn passes to your opponent.
- When the gun is empty it is **reloaded**, and each player receives **up to two new items** (maximum **eight** on the table).
- If you run out of lives, you lose the round.

![Aiming at the opponent](Media/Capturas/Final/04-apuntando-al-rival.png)

---

## 3. Items

Items are used on your turn, before shooting, with a click.

| Item | Effect |
|---|---|
| **Adrenaline** | Steals one of your opponent's items and uses it right away |
| **Drink** | Ejects the current round and tells you what it was |
| **Handcuffs** | Your opponent skips their next turn |
| **Magnifying glass** | Reveals the current round |
| **Pills** | 50 %: restore up to two lives · 50 %: lose one |
| **Phone** | Reveals a random future round |
| **Joint / cigarette** | Restores one life |

---

## 4. Controls

| Action | How |
|---|---|
| Choose a character, item or target | **Mouse click** |
| Shoot | Click the **gun** on the table, then the **opponent** or the **cross on your side** (to shoot yourself). A second click on the target fires |
| Use an item | Click it |
| Change target | The text at the bottom of the screen |
| Pass the turn | **Space** |
| Cancel the selection or go back to the menu | **Escape** |
| Rematch | **R** |
| Skip the startup intro | Hold **Space** |

---

## 5. Video and sound settings

They are in the **main menu**.

- **Video:** resolution, refresh rate (Hz) supported in fullscreen, FPS limit and V‑Sync.
- With **V‑Sync** on, the FPS are synchronized with your monitor. The FPS limit you set is kept for when you turn it off.
- **Sound:** it also has its own settings in the main menu.

---

## 6. Troubleshooting

| Problem | What to do |
|---|---|
| It **does not open** or closes right away | Make sure you downloaded the whole `JuegoWindows` folder and that `Raulette.exe` sits next to `Raulette_Data/`, `MonoBleedingEdge/` and `UnityPlayer.dll`. If you moved it, go back to the original folder |
| **Windows SmartScreen** blocks the file | **More info ▸ Run anyway** |
| Your antivirus flags it | This is a common false positive for unsigned Unity games. Add the folder to the exclusions if you trust the download |
| The **clone fails** because of long paths | Run `git config --global core.longpaths true` and try again |
| I cannot find the downloaded folder (**MSYS2**) | Type `explorer .` in the terminal, or see the note in [section 1](#1-download-and-run) |
| The game is **slow** or stutters | Lower the resolution or turn on the FPS limit in the video settings |
| I want to **quit** a match | **Escape** goes back to the menu. **Alt + F4** closes the game |

If you find a bug, let the team know what happened and, if you can, include a screenshot.

---

## 7. Credits

| Person | Contribution |
|---|---|
| **[Isaac](https://github.com/Senor-j)** | Art direction, main menu, arrival scene, **models of the four characters** and integration |
| **[Ayman](https://github.com/mainnesk)** | Lead game developer |
| **[Bernat](https://github.com/bernatcasasg-hue)** | Lead game developer; organization, coordination and screenshots |
| **[iuer0](https://github.com/iuer0)** | Development, **character animations**, **soundtrack** and repository organization |
| **[Manel](https://github.com/jhoanmanelcastillo25-afk)** | 3D modeling |
| **[César](https://github.com/SrCente)** | Development documentation on a website |

Third-party assets and the details of each contribution are listed in [`Docs/AUTORIA.md`](Docs/AUTORIA.md) (in Spanish).

---

## 8. License and attribution

- **Code:** [MIT](LICENSE).
- **Original creative work** (models, animations, music, screenshots and documentation made by the team): [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

If you use anything from this repository in your own work, **please credit the Raulette team** and link back to this repository. A line like this is enough:

> Based on *Raulette*, by the Raulette team: https://github.com/iuer0/raulette

Some things are **not** covered: third-party assets (they keep their own licenses, listed in [`Docs/AUTORIA.md`](Docs/AUTORIA.md), in Spanish) and the **images and likenesses of real people**, which you may not reuse. The full details are in [`LICENSES.md`](LICENSES.md).

---

## 9. For developers

The source code is in `Raulette-Final/JuegoUnity/` (Unity **6000.0.84f1**). The repository structure, the Unity, Blender and Mixamo workflows, the Git rules and the pending tasks are in the **[development manual](Docs/DESARROLLO.md)** (in Spanish).

---

<sub>Documentation and repository organization: **[iuer0](https://github.com/iuer0)**.</sub>
