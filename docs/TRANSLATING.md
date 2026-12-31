# Translating Do Not Feed the Access

The mod follows the game's language, including changes made in Options. The identifiers follow the installed build. The six codes in order are en for English, es for Spanish, ru for Russian, ch for Simplified Chinese, ge for German and ko for Korean. An unknown preference selects English. The game's Korean language control misidentifies the active language, so the mod uses the Korean name in its own focus strip and speech.

## Working with the tables

Edit the UTF-8 files in [src/Locale](../src/Locale). Use one line per entry, with a key followed by six translations separated by vertical bars. There is no escape sequence for a vertical bar. A line starting with # is a comment. Keep the keys exactly as written. A few image keys include a space at the end because the sprite lookup needs it.

Keep argument numbers and format specifiers such as `{0}` and `{1:00}` intact. Their order can change. Phrase boundaries matter for speech. Use natural punctuation and short sentences, particularly for help on timed choices. Control Up reads the next sentence of the focused item. An automatic document reading can make shorter pauses at commas. Chinese full stops work without a following space.

* The menu, control labels, help, status prompts, keyboard instructions and sounds use original mod text. Preserve distinctions between a value, a disabled control, a clue available now and a clue already saved.
* Use the player's native words for key names where practical. Preserve the actual keys and the order in which the user should press them. Enter activates, F2 finds prompts and F3 toggles reply hold.
* The game supplies its own visible messages, articles, dialogue, titles, prices and clue text at runtime. Use those terms to check context. Keep any local resources and game transcripts under .work.
* In scenes.txt describe the setting from the chosen angle. Give locations and visible details. In art-*.txt describe the displayed image. In motion*.txt describe a current pose, movement or change. Keep the subject clear when consecutive messages can be skipped. Avoid names, intentions and outcomes inferred from internal identifiers. A partial silhouette stays a silhouette.
* Text printed inside a picture is read word for word and stays as printed in every language, such as SHOPPING or KNOCK!!. Say where it is. Do not translate it, and do not put it in quotation marks.
* An action text must fit every clip and pose on its key. Name the subject, because the texts of one camera are read one after another.
* [The action index](action-index.tsv) links animation cues to their private visual references. See [NARRATION.md](../NARRATION.md) for what triggers a cue.

## Checks

From the repository root, run these commands in PowerShell.

```powershell
python tools/check_locales.py --sample 4
python tools/motion.py --check
./tests/logic.ps1
```

The Python checks flag missing fields, unexpected scripts, broken argument lists, duplicate keys and missing mod references. The logic tests use the actual reader and formatter with fake time and speech. They also check language changes, money and sentence breaks. Use `--partial` only to inspect a work in progress. The bundle requires a full check.

With the personal game index already available, `python tools/check_locales.py --terms '^interface\.' --limit 4` prints aligned local terminology to the console. It does not generate any strings for distribution.

Rebuild the private test copy and exercise the changed screens. Check the on-screen focus strip, detail order, the native value or picture, and the private Prism dispatch log. Search the access log for fallback, missing labels and exceptions. Compare changing languages without restarting to fresh launches. A matching dispatch log establishes delivery to the reader. A listening pass and a fluent speaker's review still matter for timing, pronunciation and wording.
