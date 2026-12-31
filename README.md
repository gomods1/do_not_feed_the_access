# Do Not Feed the Access

A screen reader mod for **Do Not Feed the Monkeys** by Fictiorama Studios. The whole game by keyboard and speech: the cameras, the clues and the notebook, searches, calls, chats and mail, food, money, sleep, jobs and visitors, up to the endings. It also describes what is only seen: every camera, what moves in it, the pictures in the press and on the web, the items and the people at your door.

It speaks through your screen reader, or through the Windows voices without one, in the six languages of the game: English, Spanish, German, Russian, Simplified Chinese and Korean.

## Install

1. Close the game.
2. Download `DoNotFeedTheMonkeysAccessibilityInstaller.exe` from the [latest release](https://github.com/gomods1/do_not_feed_the_access/releases/latest) and run it. It finds the game through Steam, installs the mod and updates it later. It works with a screen reader.
3. Start your screen reader, then start the game from Steam as always. You hear "Do Not Feed the Access loaded".

You need the Steam version of the game for Windows, version 1.0.6.10 (build 4480036), 64-bit Windows and .NET Framework 4.8, which current Windows 10 and 11 already include.

The mod changes two files of the game, `Assembly-UnityScript.dll` and `Assembly-CSharp.dll`, on your computer. The originals stay in `DoNotFeedTheAccess\Original`. If Steam updates the game or verifies its files, the mod falls silent: run the installer again.

Without the installer: unpack the ZIP of the same release into the game folder, the one with `dnftm.exe` (in Steam: Properties, Installed Files, Browse). Then run `Prepare.exe` in `DoNotFeedTheAccess\Setup`.

To remove the mod, run the installer again and choose Uninstall. It puts the original files back. Your saves and the mod's settings stay.

The mod uses your normal saves and achievements. New Game can erase your progress, and loading an older day can erase later days. Choose Cancel to keep them.

## Keys

Everywhere:

- Up and Down: items. Home and End. Tab and Shift+Tab, or Page Down and Page Up: next and previous group. Left and Right: change a value.
- Enter: activate. Escape or Backspace: back. F10: the game's pause menu.
- F1: help for this screen. R: repeat the current item. Ctrl+R: describe the picture, what is happening and any visible signs or numbers.
- Ctrl+Up and Ctrl+Down: more about the current item. Ctrl+Left and Ctrl+Right: other lists (page, events, story, status).
- Ctrl+H: your needs. Ctrl+T: the time. Ctrl+M: your money.
- F2: go to whatever is waiting, a visitor, a call, a chat or mail. L: open the cage whose light started flashing last. Again for the others.
- F3: hold or resume timed replies. F4: stop the mod's sounds.

At the cameras:

- Type a cage number and press Enter. If a cage has two angles you hear both, and the mod enlarges the one where somebody speaks.
- C: next visible clue. Enter adds it to the notebook. Shift+C: take the first clue in the subtitle.
- Right on a camera pins it as a second picture, Left releases it. Changes in the pinned picture are announced after its cage number.

In the notebook, choose one or two words and press Home for Search. On the sliding tile game the arrows play, R reads the board and Tab opens its menu.

## Good to know

- Timed replies can be held with F3. This help is off until you use it. It does not stop the world clock or visits.
- Two clicks mean a new camera light, a paper flick a new clue, a double beat a worsening need. Left and right follow the screen, and higher notes are higher up. You can adjust and practise them.
- The mod's settings are in the game's settings, under "Do Not Feed the Access settings": what is described, reading, sounds, hints.
- The guides in the six languages are in the folder `DoNotFeedTheAccess` inside the game folder.
- Something is wrong? `access.log` and `bridge.log` in that folder show what happened. They do not contain what was read to you.
- This is the first release. The Russian, Chinese, German and Korean texts have not been checked by native speakers. Corrections are welcome.

## Building

`build.ps1` builds the player files with the C# compiler of .NET Framework, Visual Studio 2022 for the small sound library, Prism and Mono.Cecil. `package.ps1` makes and checks the ZIP. Both need your own copy of the game. The repository and the releases contain no game files: `src/Setup` changes the two libraries on the player's computer. [Translating](docs/TRANSLATING.md) explains the text tables.

## Thanks

Speech: [Prism](https://github.com/ethindp/prism). Sound: [miniaudio](https://github.com/mackron/miniaudio). Linking into the game: [Mono.Cecil](https://github.com/jbevain/cecil). Do Not Feed the Monkeys is by Fictiorama Studios. This mod is not affiliated with its makers.
