# How localization works (developer guide)

This document explains how the translation system is built, for anyone changing MCGalaxy's code
or merging new upstream releases. If you only want to **translate** MCGalaxy into your language,
read [LOCALES.md](../LOCALES.md) instead — you don't need anything below.

---

## The big picture

```
locale/en.lang  ─┐
locale/es.lang  ─┼─► Locale.Load() at startup ──► in-memory dictionary ──► Locale.Get("key", player)
locale/xx.lang  ─┘         (/Language reload re-reads the files without a restart)
```

Every message a player can see goes through `Locale.Get(key, player)`, which returns the text in
that player's language. The text itself lives in plain UTF-8 files in `locale/`, one per language.
Adding a language means adding a file — no code changes, no recompiling.

## Pieces of the system

| Piece | File | What it does |
|-------|------|--------------|
| Lookup engine | `MCGalaxy/Locale/Locale.cs` | Loads every `locale/*.lang`, answers `Locale.Get` |
| Built-in English | `EmbeddedResource` in `MCGalaxy/MCGalaxy_*.csproj` | Compiles `locale/en.lang` into the DLL as a safety net |
| Server language | `MCGalaxy/Server/ServerConfig.cs` | `language` setting in `properties/server.properties` (default `en`) |
| Player language | `MCGalaxy/Player/Player.Fields.cs` | `p.Language`; empty means "use the server language" |
| Saved player choices | `extra/languages.txt` | Remembers each player's `/Language` choice between visits |
| `/Language` command | `MCGalaxy/Commands/other/CmdLanguage.cs` | Show, list, set or reset personal language, set server language, reload files |
| Applying saved choice | `MCGalaxy/CorePlugin/ConnectHandler.cs` (`LoadLanguage`) | Restores a player's saved language when they join |
| First-run prompt | `MCGalaxy/Server/Server.cs` (`SelectStartupLanguage`) | Asks for a language the first time the server starts |
| GUI first-run dialog | `GUI/Popups/LanguagePrompt.cs` | Drop-down dialog used by the prompt in the desktop app |
| Console first-run menu | `CLI/Program.cs` (`SelectLanguage`) | Numbered menu used by the prompt in the console build |
| GUI language picker | `GUI/PropertyWindow/PropertyWindow.General.cs` | Settings → Server → General → Language |
| GUI labels | `LocalizeUI()` in `GUI/Window/Window.cs` and `PropertyWindow.General.cs` | Translates window/tab/button text (`gui.*` keys) |
| Checker tool | `tools/check_locale.py` | Validates lang files and `Locale.Get` usage; run by CI |
| CI | `.github/workflows/build-locale.yml` | Runs the checker, builds GUI + CLI, uploads ready-to-run builds |

## Lookup and fallback

`Locale.Get(key, p)` picks a language and walks down this chain until it finds the key:

1. the player's own language (`p.Language`), if they set one with `/Language`
2. the server language (`Server.Config.Language`)
3. English (`en.lang`)
4. the key itself (so a missing key is visible as e.g. `zs.round_starting`, never a crash)

`Locale.Get(key)` with no player starts at step 2. Because of steps 3–4, a language file can be
partial: anything it doesn't have shows in English.

### Where the files are loaded from

`Locale.Load()` (called during startup, and by `/Language reload`) looks for a `locale` folder containing
`.lang` files, first relative to the working directory and then next to the server executable
(`AppDomain.CurrentDomain.BaseDirectory`). The second location matters for the single-file standalone
builds, which can't switch the working directory to their own folder, and for shortcuts that start
the server from elsewhere. `Locale.Folder` holds the folder that was used.

English is also **compiled into the server**: `locale/en.lang` is an embedded resource, loaded before
any files. So even with no `locale` folder at all, players see English instead of key names, and the
console logs a warning saying where it looked. An `en.lang` on disk overrides the built-in English
key by key, so edits to it still take effect without recompiling.

Keys are case-insensitive. The files are parsed by `Locale.ParseFile`: blank lines and lines starting
with `#` are skipped, the line is split on the **first** `=`, the key is trimmed, and exactly one space
after the `=` is removed (so indentation inside help text such as `&H  sub-item` is kept).

`Locale.Reload()` builds a complete new dictionary and swaps it in with a single write to a
`volatile` field, so threads looking up text during a reload never see a half-loaded state.

## Which language does a message use?

This is the main rule to follow when writing code:

| Kind of output | Call | Language |
|----------------|------|----------|
| Message to one player | `p.Message(Locale.Get("key", p), args...)` | that player's |
| Broadcast to many players (`Chat.MessageGlobal`, `MessageFrom`, `level.Message`, …) | `Locale.Get("key")` | server's |
| Console and log files (`Logger.Log`) | plain English string, **no** `Locale.Get` | always English |
| Reply to the console (`p` is `Player.Console`) | `Locale.Get("key", p)` as usual | English, automatically (the console can't pick a personal language) |

Logs deliberately stay English so admins get one consistent, searchable log and bug reports
are readable by everyone. When a message goes to chat *and* to the log, build two strings:
see `ModActionHandler.LogAction` and `AccessController.OnListChanged` for the pattern.

## Writing code that uses translations

```csharp
// 1. Simple message
p.Message(Locale.Get("cmd.warp.not_found", p));

// 2. With values: placeholders {0}, {1}... are filled by Player.Message's string.Format overload
p.Message(Locale.Get("cmd.warp.moved", p), warp.Name, lvl.ColoredName);

// 3. Methods that take no format arguments (Chat.MessageFrom, Level.Message, MessageAll...)
Chat.MessageFrom(p, string.Format(Locale.Get("zs.infected_by"), victim, killer));
```

Rules that keep things working:

- **One sentence = one key.** Never glue translated pieces together (`"You have " + n + " coins"`);
  use one value with `{0}`. Other languages need to reorder words.
- `Player.Message(string)` does **not** run `string.Format`; only the overloads with arguments do.
  So a value used with arguments must escape literal braces as `{{ }}`.
- Pass the number of arguments the English value needs. Translations may reorder or drop
  placeholders but must never use an index English doesn't have (the checker enforces this).
- Add every new key to **both** `en.lang` and `es.lang`. English must be the exact original text.
- Keys are lowercase, dot-separated and grouped by feature: `cmd.<command>.*` or `<command>.*` for
  commands, `zs.*` Zombie Survival, `tw.*` TNT Wars, `ls.*` Lava Survival, `ctf.*`, `economy.*`,
  `level.*`, `player.*`, `gui.*` and so on. Look at existing keys for the area you're working in.
- Then run `python3 tools/check_locale.py --code` (CI runs it too).
- **Keep old systems working.** MCGalaxy, like upstream, must compile for .NET Framework 2.0 and 4.0
  with a C# 4 compiler. Don't use `Func<...>`, `Action<...,...>` or LINQ (declare a named `delegate`
  instead, as upstream does), and avoid newer syntax such as `$"..."`, `?.` or `=>` members.
  `python3 tools/check_old_frameworks.py` checks this (CI runs it too).

### Translated nouns inside messages

Some messages insert a word chosen by code, such as the type of list or the property being changed.
Those words get their own key family plus a small helper that falls back to the English word for
anything not in the files (so plugins that pass their own words still work):

| Helper | Key family | Example |
|--------|------------|---------|
| `Paginator.LocalizeType(p, type)` | `paginator.type.*` | "players" in "No players match …" |
| `EntityPropertyCmd.LocalizeDataType(p, type)` | `entityprop.type.*` | "model scale" in /ModelScale tips |
| `AccessController.LType / LAction / LActing` | `access.type_*`, `access.action_*`, `access.acting_*` | "build"/"visit" permissions |

### Keys built at runtime

A few keys are assembled with `+`, so searching for them by full name won't find the code:
`access.type_|action_|acting_` + `visit`/`build`, `entityprop.tip_own_|tip_other_` + `change`/`remove`,
`entityprop.type.*`, `paginator.type.*`, `eat.file_comment1-8`, `eat.default1-3`.
Don't rename these families without updating the code that builds them.

### Default text files

Some text files in `text/` are created with default content the first time the server runs (for
example the welcome message and the `/eat` messages). `TextFile.DefaultTextProvider` lets that
default content come from `Locale.Get`, so a server set up in Spanish starts with Spanish files.
Once a file exists it belongs to the server owner and is never rewritten, with one exception: if a
file contains nothing but translation key names (which an older build could write when it couldn't
find the locale folder), it is regenerated. Any line a person wrote prevents that.

The same "translate only the stock default" idea applies to the `default-login-message` /
`default-logout-message` settings: while they're still `connected` / `disconnected`, the translated
text is used; once an owner changes them, their text is shown as written.

## The GUI and first start

- On the first start (no `properties/server.properties` yet) the server calls
  `Server.StartupLanguageSelector` if a frontend registered one and more than one language exists.
  The desktop app shows `LanguagePrompt`; the console build shows a numbered menu, and skips it
  safely when there's no interactive console (e.g. running as a service).
- Settings → Server → General has a Language drop-down listing every loaded locale.
- Window, tab and button labels use `gui.*` keys and follow the server language.

## Checklist for new commands and features

Use this whenever you add or change a command, a game, or anything in the server's internals.
Most items take seconds, and each one prevents a bug that has actually happened in this project.

### Keeping it multilingual

1. **No player-facing English in code.** Every message a player can read goes through
   `Locale.Get`. Add the key to `en.lang` (the exact English text) and `es.lang`. If you can't
   translate it, leave it out of `es.lang`: Spanish players see English for that line, and
   `check_locale.py` lists it as missing, so it's never silently forgotten.
2. **Pick the right language for the reader** (see the table above): `Locale.Get(key, p)` for one
   player, `Locale.Get(key)` for broadcasts, plain English for `Logger.Log`. If a message goes to both
   chat and the log, build two strings: never pass a translated string to `Logger.Log`.
3. **Whole sentences only.** One key per sentence, values via `{0}`, `{1}`. Never build a sentence
   from pieces (`"You have " + n + " coins"`), and never paste an English word chosen by code into a
   translated sentence; give that word its own key family (`paginator.type.*` style).
4. **Pronouns and grammar differ.** English pronouns (`p.pronouns...`) and possessives like
   `"{0}'s"` don't fit other languages. Pass them as a placeholder translations may leave out, or put
   the whole phrase in the key.
5. **Translate text, not identifiers.** Keep these in English and out of the lang files: command
   names and aliases, sub-command words players type (`add`, `list`, `on`/`off`), config property
   names, anything compared against input, file formats, and database values.
6. **Don't save translated text.** Ban reasons, notes, economy history and other stored data must be
   saved as data or in English. Otherwise a server that changes language later is left with a mix.
7. **Help pages:** one key per `p.Message` line (`<command>.help1`, `help2`, …). When you add a line
   between existing ones, give it a new name (`help_search`) rather than renumbering, so existing
   translations stay matched to the right line.
8. **Formatting:** pass as many arguments as the English value has placeholders; escape literal braces
   as `{{ }}` in values that are formatted; keep `&` colour codes and `λNICK`-style tokens.
9. **Plugins** can use `Locale.Get` with their own keys too. Since their keys aren't in the shipped
   files, check for a missing key and fall back to built-in text:
   ```csharp
   string msg = Locale.Get("myplugin.welcome", p);
   if (Locale.IsMissing("myplugin.welcome", msg)) msg = "Welcome to my minigame!";
   ```

### Keeping it running on old systems

10. **No `Func<...>`, `Action<...,...>` or LINQ.** They don't exist on .NET 2.0, which upstream still
    supports (and the project doesn't reference `System.Core`). Declare a named delegate instead:
    `public delegate string LanguageSelector(List<string> locales);`.
11. **C# 4 syntax only.** No `$"..."` strings, `?.`, `nameof`, `=>` bodied members, `out var`, tuples,
    `async`/`await` or pattern matching. Use `string.Format`, explicit null checks and full methods.
12. **No newer .NET APIs.** Stick to what .NET 2.0/4.0 has: no `Task`, `HttpClient`,
    `string.IsNullOrWhiteSpace` and so on. If something only exists on newer runtimes, guard it with
    `#if NET_20` / `#if MCG_DOTNET` like upstream does.
13. **Don't assume the working directory.** Paths are relative to the server folder (the CLI switches
    there at startup, including single-file builds). Don't create empty folders as a side effect,
    and fail with a clear console message rather than silently.

### Keeping upstream merges easy

14. **Keep each file's line endings and BOM.** Most upstream `.cs` files are CRLF. An editor or tool
    that rewrites them as LF makes every line look changed, and the next upstream merge conflicts on
    the whole file.
15. **Change as little upstream code as possible.** Swap strings for `Locale.Get` calls, keep logic
    and layout as they are, and put new logic in new files or methods.

### Before you push

```bash
dotnet build CLI/MCGalaxyCLI_dotnet8.csproj      # it compiles
python3 tools/check_locale.py --code             # keys exist, placeholders safe, translations valid
python3 tools/check_old_frameworks.py            # still compiles for .NET 2.0 / 4.0 with C# 4
```

CI runs all three on every push and pull request, so a mistake can't slip through unnoticed.

## Merging new upstream MCGalaxy releases

This fork tracks [ClassiCube/MCGalaxy](https://github.com/ClassiCube/MCGalaxy). To update:

```bash
git remote add upstream https://github.com/ClassiCube/MCGalaxy.git   # once
git fetch upstream master
git merge upstream/master
```

When resolving conflicts:

1. **Keep upstream's logic, re-apply the `Locale.Get` calls on top.** Upstream fixes bugs and adds
   features; the localization layer only swaps strings.
2. **Line endings:** most upstream `.cs` files use CRLF and some have a BOM. If a file in this fork
   gets converted to LF, git sees every line as changed and the next merge becomes a whole-file
   conflict. Keep each file's original line endings. If you do get a whole-file conflict, merge
   with line endings normalized and convert the result back to the file's original style.
3. **New English strings from upstream** need keys in `en.lang` and `es.lang`. When upstream
   changes help text that already has keys, update the English value and its translations, and add
   new keys rather than renumbering existing ones.
4. Build, then run `python3 tools/check_locale.py --code` before pushing.

## Known limits

- Broadcasts use the server language, not each receiver's language. Sending every broadcast in each
  player's own language would mean changing MCGalaxy's chat plumbing, which would make every
  upstream merge harder.
- Text written by server owners (rules, news, welcome message, custom commands, map MOTDs, plugin
  messages) stays in whatever language they wrote it in.
- Some admin-only output (e.g. `CommandPerm` descriptions) is still English.
