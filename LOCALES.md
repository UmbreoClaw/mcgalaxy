# Translating MCGalaxy into your language

MCGalaxy's in-game text lives in plain text files in the `locale/` folder, one file per language.
To add a language, you create one file. You don't need to know how to program, and you don't need
to recompile or restart the server.

Already included: **English** (`en.lang`) and **Spanish** (`es.lang`).

---

## Quick start

### 1. Create your file

Name it after your language's code: `fr` (French), `de` (German), `pt_BR` (Brazilian Portuguese),
`ja` (Japanese), and so on.

**Option A, with the helper (needs Python 3):** run this from the MCGalaxy folder:
```
python3 tools/check_locale.py --new fr
```
It creates `locale/fr.lang` with every line ready to translate, plus a short reminder at the top.

**Option B, by hand:** copy `locale/en.lang` and rename the copy to `locale/fr.lang`.

### 2. Translate

Every line looks like this:

```
key = text shown in game
```

Change only the text **after** ` = `. Never change the key before it.

```
# Before
goto.already_joining = You are already joining a level.
# After (French)
goto.already_joining = Vous rejoignez déjà un niveau.
```

You don't have to translate everything at once. Any line you haven't translated yet (or delete)
shows in English, so a half-finished file is safe to use.

Save the file as **UTF-8** (most editors do this by default; in Notepad choose *Save as* → *UTF-8*).

### 3. Try it in game (no restart needed)

```
/Language reload      reload the files from disk (Operator rank or higher)
/Language fr          switch yourself to your language
```

### 4. Check it for mistakes

```
python3 tools/check_locale.py fr
```

This tells you how much is translated, lists problems that would show up wrong or break a message
in game, and points at the exact line. Add `--missing` to list every line still to translate.

### 5. Make it the server default (optional)

```
/Language server fr
```
Or pick it in the desktop app under **Settings → Server → General → Language**, or set
`language = fr` in `properties/server.properties`.

---

## The special symbols — keep them exactly as they are

| Symbol | What it is | Example |
|--------|-----------|---------|
| `{0}` `{1}` `{2}` … | Replaced by a value: a player name, a number, a map… | `{0} joined {1}` → `Alice joined lobby` |
| `&` + letter/digit (`&a`, `&c`, `&S`, `&T`, `&H`, `&W`) | Colour codes. `&S` = normal text colour, `&T` = command colour, `&H` = help colour, `&W` = warning colour | `&cDanger&S!` |
| `λNICK` | The player's name | `λNICK joined the game` |
| `λFULL` | The player's title, colour and name | `λFULL: hello` |
| `λACTOR` / `λTARGET` | Who did something, and who it was done to | `λACTOR hugged λTARGET` |
| `@p` | The player's name (only in the `/eat` messages) | `@p ate a cake` |
| `/Command` names | Commands are typed in English, so keep them | `/Goto`, `/Help` |

Rules for placeholders:

- You may **move** them to fit your grammar: `{0} gave {1} coins` → `{1} monedas fueron dadas por {0}`.
- You may **leave one out** if your sentence doesn't need it.
- **Never invent a new number.** If the English line only has `{0}` and `{1}`, don't write `{2}`.
  The checker reports this as an ERROR because the message would fail to show in game.

A line whose key ends in `help1`, `help2`… is one line of a command's `/Help` page; keep each on one line.

---

## How players and the server pick a language

```
the player's own choice  →  the server's language  →  English  →  (the key name, if even English is missing)
```

- Each player can choose their own language with `/Language <code>`. It's remembered the next time
  they join; `/Language reset` goes back to the server language.
- Players who never chose one see the **server language**.
- Messages sent to everyone at once (join messages, game announcements…) use the server language.
- The server console and log files always stay in English, so admins can search logs and share
  them in bug reports.
- On the very first start, the server asks which language to use (a drop-down in the desktop app,
  a numbered menu in the console).

## Where the language files go

Keep the `locale` folder **next to the server program** (MCGalaxy.exe / MCGalaxyCLI). English is
built into the server, so if the folder goes missing, players still see English, never broken text,
and the console shows a warning saying where it looked.

## In-game commands

| Command | What it does |
|---------|-------------|
| `/Language` | Show your language and the server's |
| `/Language list` | List the languages available on this server |
| `/Language <code>` | Choose your own language (remembered next time you join; players only, the console always shows English) |
| `/Language reset` | Go back to the server's language |
| `/Language server <code>` | Set the server's default language (Operator+) |
| `/Language reload` | Reload all language files from disk (Operator+) |

## What's in a language file

About 3,300 lines, grouped by the first part of the key:

| Keys starting with | Text for |
|--------------------|----------|
| `<command>.help…` / `cmd.<command>.…` | Each command's help and replies |
| `access.` | Visit/build permission messages |
| `chat.`, `modaction.`, `rank.` | Chat, punishments, promotions |
| `whois.`, `paginator.`, `search.`, `matcher.` | `/WhoIs` output, page footers, search results |
| `zs.`, `tw.`, `ls.`, `ctf.`, `countdown.` | Zombie Survival, TNT Wars, Lava Survival, CTF, Countdown |
| `economy.`, `level.`, `player.`, `pass.` | Economy, map settings, player actions, passwords |
| `gui.` | The desktop app's windows and buttons |
| `eat.file_comment…`, `eat.default…` | Default `/eat` messages written when a server is first set up |
| `paginator.type.`, `entityprop.type.` | Single words placed inside other messages ("players", "model scale") |

## What isn't translated

Text the server owner writes themselves (rules, news, welcome message, map messages, custom
commands), text from plugins, and the console/log output stay as written.

## Sharing your translation

1. Fork this repository on GitHub and add your `locale/<code>.lang`.
2. Run `python3 tools/check_locale.py <code>` and fix any ERROR lines.
3. Open a pull request. The automatic check runs on it and confirms the file is valid and the
   server still builds.

Any amount of translation is welcome. A 20% file is still useful, because English fills the gaps.

---

*Changing MCGalaxy's code rather than translating? See [docs/LOCALIZATION.md](docs/LOCALIZATION.md).*
