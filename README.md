# 🗡️ Swordigo Native Windows Port — Pure Runner Edition

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-blue)
![Game files](https://img.shields.io/badge/game%20files-NOT%20included-red)
![Runner](https://img.shields.io/badge/runner-included-brightgreen)
![Emulator](https://img.shields.io/badge/Android%20emulator-not%20needed-lightgrey)
![Language](https://img.shields.io/badge/language-English-informational)

**A clean, game-file-free runner setup that plays Swordigo natively on Windows — no Android emulator, no wrapper tricks, no extra junk.**

> ⚠️ **This repository does NOT contain any game files.**
> You must provide your own legally obtained copy of Swordigo (your own APK).

---

## 📖 What Is This?

**Swordigo** is a classic action-RPG made by **Touch Foo** (originally released on iOS and Android).

This project is a **pure native Windows runner** — the game runs directly on your PC. This repository ships **ONLY the runner**: one smart launcher script, one engine executable, and simple guides. **Nothing else. No game files. No bloat.**

---

## ✨ Features

- 🧠 **Smart engine discovery** — automatically finds `SwordigoRE.exe` on your PC (near the bat, common folders, or a full C: drive scan). No manual path setup needed.
- 📱 **APK drop & play** — drag your own Swordigo APK onto `RUN-SWORDIGO.bat` and the game starts by itself.
- 📦 **Auto-extraction** — extracts your APK using built-in Windows tools (`tar` / PowerShell). No extra software required.
- ⚡ **Direct APK mode** — if the engine supports `--apk`, the game runs straight from your APK without extraction.
- 🧳 **Portable** — everything lives in one folder. Run it from any drive, any folder, even a USB stick.
- 🧹 **Clean** — no game files, no ads, no bundled downloads, no background processes.
- 🗣️ **100% English** — clear `[OK]` / `[X]` messages at every step, nothing runs silently.
- 🔍 **Move-proof** — move the folder anywhere; the runner finds everything again by itself.

---

## 📦 What's Included — and What's NOT

| ✅ Included in this repo | ❌ NOT included (never will be) |
|---|---|
| `RUN-SWORDIGO.bat` — smart runner script | Game files (`assets/`, `res/`, textures, scenes) |
| `SwordigoRE.exe` — the game runner engine | Music tracks (`*.mp3`) and sound files (`*.wav`) |
| `Run.md` — run guide | The Swordigo APK itself |
| `CONTRIBUTORS.md` — credits | Any copyrighted content from the game |

---

## 💻 Requirements

| Item | Need |
|---|---|
| Operating system | Windows 10 / 11 (64-bit) |
| Game files | **Your own** Swordigo APK (or already-extracted assets) |
| Engine | `SwordigoRE.exe` (included in this release) |
| Internet | Not required — everything runs offline |

---

## 🚀 How to Run — 3 Easy Ways

### ▶️ Method 1 — Drag & Drop (easiest!)
1. Download this release and keep the files together in one folder.
2. **Drag your own `Swordigo.apk` onto `RUN-SWORDIGO.bat`.**
3. The runner extracts your game, finds the engine, and starts the game. **Done. 🎮**

### ▶️ Method 2 — Double-Click (already extracted)
1. Extract your APK yourself (rename `.apk` → `.zip`, then unzip it).
2. Put `RUN-SWORDIGO.bat` **next to your `assets` folder** (the one that contains `resources`).
3. Double-click the `.bat`. Don't touch anything else. **Game runs.**

### ▶️ Method 3 — Manual (for advanced users)
1. Keep `SwordigoRE.exe` anywhere on your PC — the runner finds it automatically.
2. Or run the engine directly: open a terminal and run `SwordigoRE.exe --help` to see the exact options your version supports, then point it at your assets folder.

---

## 📁 Folder Structure (after setup)


your-game-folder
├── RUN-SWORDIGO.bat <- smart runner script (this repo)
├── SwordigoRE.exe <- game runner engine (this repo)
├── Run.md <- run guide (this repo)
└── assets\ <- YOUR game files (from YOUR APK)
└── resources\ <- scenes, sounds (your copy of the game)



> The runner detects `assets\resources` automatically. Your extracted layout may vary slightly — the bat adapts by itself.

---

## 🧠 How the Smart Runner Works

1. **Looks for an APK** — first the one dropped on the bat, then the same folder, then Downloads / Desktop.
2. **Looks for `SwordigoRE.exe`** — beside the bat → parent folders → Engine folders → Downloads / Desktop / Documents → `E:\OTHERS\PCGAMES` → full C: drive scan.
3. **Checks the engine** — reads `--help` output; if the engine accepts `--apk`, it launches straight from your APK.
4. **Extracts if needed** — unpacks your APK into `SwordigoAssets\` using built-in Windows tools.
5. **Launches the game** with your assets folder.

Every single step prints a clear `[OK]` or `[X]` line. Nothing runs behind your back.

---

## 🔧 Troubleshooting

| Message / Problem | Fix |
|---|---|
| `[X] SwordigoRE.exe not found anywhere!` | Put `SwordigoRE.exe` next to the `.bat` (or anywhere on your C: drive) and run again. |
| `[X] Game assets folder not found beside this bat!` | The `.bat` must sit **next to** your `assets` folder (with `resources` inside it). |
| `[X] Could not extract the APK with built-in tools!` | Rename your `.apk` to `.zip` and unzip it manually, then run the `.bat` again. |
| Game runs but **no music** | The music lives in `res/raw/*.mp3` inside the APK — extract the **FULL** APK, not only `assets/`. |
| Windows SmartScreen warning | The exe is unsigned — click **More info → Run anyway** if you trust this release. |
| Window opens then closes instantly | Make sure you extracted the release ZIP first (don't run from inside the ZIP) and read the printed error code. |

---

## ❓ FAQ

**Q: Is this piracy?**
**A: No.** Zero game files are included here. You must use your own legally obtained copy of Swordigo (your own APK). The runner only makes setup easier.

**Q: Do I need an Android emulator?**
**A: No.** This is a native Windows runner. No emulator involved.

**Q: Do I need an internet connection?**
**A: No.** Everything runs fully offline.

**Q: Where are my save files?**
**A:** Saves are handled by the engine itself. Keep your game folder intact and your progress stays safe.

**Q: Can I share this repository?**
**A: Yes** — it contains no game files. But **never** upload or share game files, APK files, or any copyrighted game content here.

**Q: Will it run on my PC?**
**A:** It runs on ordinary Windows 10/11 PCs — no high-end hardware required. Performance depends on your machine.

---

## ❤️ Credits & Thanks

- **Touch Foo** — original creators of *Swordigo*. This is a fan-made runner project, **not affiliated with or endorsed by Touch Foo**.
- **Aevora Labs / Quantum Creeper** — the ReCaver engine → https://github.com/TheAevoraLabs/ReCaver-SDK
- **VEGITO-Texel** — port, runner & this release
- **Mr Sinups** — thanks & support
- **Reallinusweiss** — thanks & support
- **Arena AI** (agent on Arena.ai) — runner script & documentation

---

## 🤝 Contributing

- Issues, ideas and bug reports are welcome — open an issue.
- **Never upload game files, APK files, or any copyrighted content** in issues or pull requests.
- Code contributions to the runner script are welcome!

---

## ⚖️ Legal & Disclaimer

- *Swordigo* is © **Touch Foo**. This project is **not affiliated with, endorsed by, or connected to Touch Foo**.
- **No game files are provided, hosted, or distributed here.** Get game files only from your own legally obtained copy of the game.
- The runner is provided **"as is"**, without warranty of any kind. Use at your own risk.
- All trademarks are the property of their respective owners.
