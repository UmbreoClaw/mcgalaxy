# MCGalaxy — multilingual edition

MCGalaxy is a fully featured and customisable **ClassiCube Server Software** based on MCForge/MCLawl.

This fork adds **multi-language support**. Every message players see can be shown in their own
language, and new languages are added by dropping in a text file, with no programming or
recompiling. It ships with **English** and a complete **Spanish** translation, and otherwise
tracks the official [ClassiCube/MCGalaxy](https://github.com/ClassiCube/MCGalaxy) releases.

### What it adds

* **Per-player languages.** Each player picks their own language with `/Language <code>`, and it's
  remembered between visits (`/Language reset` goes back to the default). Players who don't choose
  one see the server's language.
* **Server language.** Chosen on the first start (a drop-down in the desktop app, a numbered menu in
  the console), and changeable later in **Settings → Server → General**, with
  `/Language server <code>`, or with `language = <code>` in `properties/server.properties`.
* **Translated gameplay.** Commands and their `/Help` pages, chat and moderation messages, `/WhoIs`,
  list pages, map and permission messages, the economy, and the minigames (Zombie Survival, TNT
  Wars, Lava Survival, CTF, Countdown).
* **Translated desktop app.** Main window, Settings tabs and buttons follow the server language.
* **Language-aware first-run files.** Default files such as the welcome message and `/eat`
  messages are created in the server's language.
* **Never shows broken text.** English is built into the server itself, so a missing or misplaced
  `locale` folder falls back to English instead of showing raw key names.
* **Logs stay in English.** The console and log files are always English, so admins can search
  them and share them in bug reports, whatever language players use.
* **Add a language without restarting.** Put `locale/<code>.lang` in place and run
  `/Language reload`.
* **Built-in checker.** `tools/check_locale.py` checks a translation for mistakes that would
  break messages in game and reports how complete it is. It also runs automatically on every push
  and pull request.

### Add your own language

```
python3 tools/check_locale.py --new fr     # creates locale/fr.lang, ready to translate
python3 tools/check_locale.py fr           # checks your work
/Language reload                           # in game: load it, no restart needed
/Language fr                               # in game: try it
```

Anything you haven't translated yet falls back to English, so a partial translation is safe to use.
The full guide for translators is **[LOCALES.md](LOCALES.md)**. Developers changing the code should read
**[docs/LOCALIZATION.md](docs/LOCALIZATION.md)**, which includes a checklist for adding commands and
features without breaking translations or old systems.

### Downloading a build

Ready-to-run builds are produced automatically on every push: open the **Actions** tab, pick the
latest *Build locale branch* run and download the one for your computer. Every download includes a
`HOW-TO-RUN.txt` with these steps.

| Download | For | Start with |
|----------|-----|------------|
| `MCGalaxy-GUI-mono` | **Old and new systems**: Windows with .NET Framework 4.0+, or macOS/Linux with [Mono](https://www.mono-project.com/download/stable/) | `MCGalaxy.exe` (desktop app) or `MCGalaxyCLI.exe` on Windows; `mono MCGalaxyCLI.exe` on macOS/Linux |
| `MCGalaxy-win64-standalone` | Windows 10/11, nothing to install | `MCGalaxyCLI.exe` |
| `MCGalaxy-mac-arm64-standalone` | Apple Silicon Macs (M1+), macOS 12+ | `./MCGalaxyCLI` |
| `MCGalaxy-mac64-standalone` | Intel Macs, macOS 12+ | `./MCGalaxyCLI` |
| `MCGalaxy-linux64-standalone` | 64-bit Linux | `./MCGalaxyCLI` |
| `MCGalaxy-CLI-net8.0` | Any system with .NET 8 installed | `dotnet MCGalaxyCLI.dll` |

Standalone builds are native programs, so run them directly, not with `mono` ("does not contain a valid
CIL image" means exactly that). On macOS/Linux, first run `chmod +x MCGalaxyCLI` (and on macOS
`xattr -dr com.apple.quarantine .`) inside the folder. Keep the `locale/` folder next to the program.

| Folder / file | What's in it |
|---------------|--------------|
| `locale/` | Language files (`en.lang`, `es.lang`, and any you add) |
| `LOCALES.md` | Translator guide |
| `docs/LOCALIZATION.md` | How the translation system works, for developers |
| `tools/check_locale.py` | Translation checker and new-language generator |
| `tools/check_old_frameworks.py` | Confirms the server still compiles for .NET Framework 2.0/4.0 (old systems) |
| `docs/HOW-TO-RUN.txt` | Which download to use and how to start it (included in every download) |
| `MCGalaxy/Locale/Locale.cs` | The lookup engine |
| `Makefile` | Shortcut for building from source: `make build`, `make run`, `make publish` (copies `locale/` next to the result) |

---

*The rest of this README is the standard MCGalaxy guide from upstream.*


**Setup**
-----------------
Download the latest MCGalaxy release [from here](https://www.classicube.net/mcg/download/)
* Windows: You need to install .NET framework 4.0. Windows 8/10/11 already have this included.
* macOS:   You need to install the [Mono framework](https://www.mono-project.com).
* Linux:   You need to install the [Mono framework](https://www.mono-project.com). (or just `apt install mono-complete` if on Ubuntu)

Run **MCGalaxy.exe** for a graphical interface, or run **MCGalaxyCLI.exe** for command line only.

Joining your server
-----------------
Run MCGalaxy.exe or MCGalaxyCLI.exe firstly. You'll see something like:
![opt3](https://github.com/user-attachments/assets/e46128bd-6a3f-422a-8076-fbd9d86fa28e)

If you are signed in to classicube.net, you can copy this URL straight into your web browser and start playing.

#### Joining from the ClassiCube client
Click **Direct connect** at the main menu.
![opt1](https://github.com/user-attachments/assets/46ad28c2-ac42-418b-a1c8-88d161503cd5)

Type your username into *Username*, ```127.0.0.1:25565``` into *IP:Port*, and leave *Mppass* blank. Then click **Connect**.
![opt2](https://github.com/user-attachments/assets/8f57d45d-ef2f-4573-95d7-bf0eb22f21af)

#### Make yourself owner
After joining, you will want to rank yourself owner so you can use all commands.

Type ```/rank [your account] owner``` into the bottom text box, then press Enter.

![opt4](https://github.com/user-attachments/assets/7d8fc147-2183-4a96-88cb-47658051eace)


Letting others join your server
-----------------
### LAN players
You need to find out your LAN/local IP address.
*  Windows: Type ```ipconfig``` into **Command Prompt**. Look for ```IPv4 address``` in the output
*  macOS: Type ```ipconfig getifaddr en0``` or ```ipconfig getifaddr en1``` into **Terminal**
*  Linux: Type ```hostname -I``` into **Terminal**. Lan IP is usually the first address in the output

#### Joining from a web browser
Enter the server URL followed by ```?ip=[lan ip]``` into the web browser.<br>
(e.g. http://www.classicube.net/server/play/d1362e7fee1a54365514712d007c8799?ip=192.168.1.30)

#### Joining from the ClassiCube client
* Click **Direct connect** at the main menu
* Type your username into *Username* textbox
* Type ```[lan ip]:25565``` into *IP:Port* textbox (e.g. ```192.168.1.30:25565```)
* Click **Connect**

### Across the internet
You usually need to port forward in your router before other players can join.

#### Joining from a web browser
Enter the server URL into the web browser

#### Joining from the ClassiCube client
* Click **Sign in**
* Type/paste the hash (e.g. ```d1362e7fee1a54365514712d007c8799```) into the *classicube.net/server/play* text box
* Click **Connect**


### Show on classicube.net server list
Click **Settings** in the MCGalaxy window, then tick the **Public** checkbox. Then click **Save**.

This makes your server appear in the server list on classicube.net and in the ClassiCube client.

Compiling - mono and .NET framework
-----------------
**With an IDE:**
* Visual Studio : Open `MCGalaxy.sln`, click `Build` in the menubar, then click `Build Solution`. (Or press F6)
* SharpDevelop: Open `MCGalaxy.sln`, click `Build` in the menubar, then click `Build Solution`. (Or press F8)

**Command line:**
* For Windows: Run `MSBuild command prompt for VS`, then type `msbuild MCGalaxy.sln` into command prompt
* Modern mono: Type `msbuild MCGalaxy.sln` into Terminal
* Older mono: Type `xbuild MCGalaxy.sln` into Terminal

Compiling - .NET 6 / .NET 7 / .NET 8
-----------------

* Compiling for .NET 6: Navigate into `CLI` directory, and then run `dotnet build MCGalaxyCLI_dotnet6.csproj`
* Compiling for .NET 7: Navigate into `CLI` directory, and then run `dotnet build MCGalaxyCLI_dotnet7.csproj`
* Compiling for .NET 8: Navigate into `CLI` directory, and then run `dotnet build MCGalaxyCLI_dotnet8.csproj`

Copyright/License
-----------------
See LICENSE for MCGalaxy license, and license.txt for code used from other software.

Docker support
-----------------
Some **unofficial** dockerfiles for running MCGalaxy in Docker:
* [using Mono](https://github.com/ClassiCube/MCGalaxy/pull/577/files)
* [using .NET core](https://github.com/ClassiCube/MCGalaxy/pull/629/files)

Documentation
-----------------
* [General documentation](https://github.com/ClassiCube/MCGalaxy/wiki)
* [API documentation](https://github.com/ClassiCube/MCGalaxy-API-Documentation)
