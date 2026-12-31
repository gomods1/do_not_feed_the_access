Do Not Feed the Access
Screen reader mod for Do Not Feed the Monkeys, Windows game build 4480036

Español, README.es.txt. Deutsch, README.de.txt. Русский, README.ru.txt. 简体中文，README.zh-CN.txt。한국어, README.ko.txt.

Before playing

You need the game from Steam in version 1.0.6.10 (build 4480036), 64-bit Windows and .NET Framework 4.8, which current Windows 10 and 11 already include.

The mod uses your normal game saves, settings and achievements. New Game can erase your progress. Loading an older day can erase later days. Choose Cancel to keep them.

Install and update

Close the game. Run DoNotFeedTheMonkeysAccessibilityInstaller.exe. It finds the game through Steam. Check the folder or select it with Browse, then choose Install. For a text menu start the installer with --cli. Then start your screen reader and start the game from Steam as always. You hear "Do Not Feed the Access loaded".

The mod changes two files of the game, Assembly-UnityScript.dll and Assembly-CSharp.dll. The originals stay in the folder DoNotFeedTheAccess\Original.

To update the mod, run the installer again. If Steam updates the game or verifies its files, the mod falls silent. Run the installer again to bring it back. After a game update you may need a newer version of the mod. The installer tells you.

Install by hand from the ZIP

Close the game. In Steam, open the game's Properties, Installed Files, Browse. That is the folder with dnftm.exe. Unpack the whole ZIP there. Then open the folder DoNotFeedTheAccess\Setup and run Prepare.exe. It says when the mod is installed.

Remove

Close the game. Run the installer and choose Uninstall. It puts the two original files back and removes the mod. Your saves and the mod's settings stay.

By hand, open a terminal in DoNotFeedTheAccess\Setup and run .\Prepare.exe uninstall. Then delete the folder DoNotFeedTheAccess.

First steps

F1 opens help for this screen. Use Up and Down to read one entry at a time. F1, Enter or Escape closes help.
Up and Down move through controls. Home and End go to the ends. Tab or Page Down moves to the next group. Shift+Tab or Page Up goes to the previous group.
Enter activates. Left and Right adjust. Escape or Backspace goes back. F10 opens the game's pause menu during play.
R repeats the current control. Control+R describes the scene, current activity and visible signs or numbers.
Control+Up reads the next detail. Control+Down goes back. Control+Left and Control+Right switch between focus, page, events, story and status. Empty lists are skipped.
Control+H reads needs. Control+T reads time. Control+M reads money.

Watching and investigating

On the camera grid or in an enlarged view, type a cage number and press Enter. There is no time limit between digits. If there are two angles, Up and Down choose one. Backspace removes a digit and Escape cancels. Some cages occupy two screens and share one number.
The mod names each cage when its light starts flashing, on every screen while MonkeyVision is open. L opens the newest flashing cage from any screen. Press it again for the others. A cage with two angles is one entry. You hear both, and the mod enlarges the one where somebody speaks. A checkbox in the Do Not Feed the Access settings separates them again. On a camera row, Right pins a second picture and Left releases it. The pinned picture is described, and its changes are announced after its cage number. A checkbox in the Do Not Feed the Access settings turns this off.
C focuses the next visible clue. Enter adds it to the notebook. If a selected clue disappears, Enter stays on the notice. Press C to find another one.
Shift+C takes the first available clue in the current camera subtitle with one press. It works in a live picture and a recorded clip. It skips objects.
Choose one or two terms in the notebook. Home goes to Search once a term has been chosen. For circled clues, select the circle and choose a name. On a web page, Enter reads the whole passage.
Both angles share one recording. The mod asks before replacing it. Open a saved clip from the notebook. Control+R describes the recorded picture, including the frame left on screen after Stop. A paused caption can still have links.

Messages and time

F2 finds replies or cycles through alerts. In the notebook it also finds groups waiting for a label. Enter turns to the apartment when a visitor or note is waiting. Enter again at the door opens it. In the apartment, F2 also finds an incoming chat or call, and Enter returns to the desk for it. For new mail, Enter opens the inbox at the first unread letter.
Enter can reveal the rest of a line, then advance. A rapid press as a reply appears may repeat the choice for safety. Listen before confirming. F2 or moving to a choice lets you answer immediately.
F3 holds or resumes timed replies. This optional assist starts off. It leaves the world clock and visits alone.
Minimize keeps a window open. Show desktop minimizes all windows. Open an app from its taskbar entry to resume. A minimized letter returns to its page if still available.
Automatic reading stops when you navigate. Use the read control on the page to start again. Events keeps missed alerts. Story includes recent text and descriptions.
Between midnight and 9 a.m. the game calendar can still start on yesterday's date. Listen for today's day number. If a shift opens or closes while you read an offer, refresh it, then decide separately whether to accept.
In the apartment, review a food item's effects with Control+Up before pressing Enter. On the sliding tile board the arrows play, R reads the board and Tab opens its menu.

Sound

Two clicks signal a new camera light. A paper flick signals a new clue. A double beat warns of a worsening need. Left and right follow the screen. Higher notes mean higher up. In the game's settings, open Do Not Feed the Access to adjust levels and practice. Choose a sample with Up or Down, change position with Left or Right and press Enter. F4 stops current mod sounds and leaves speech and music alone.

Prism connects to your screen reader. The player build does not save a speech transcript. See access.log and bridge.log in the DoNotFeedTheAccess folder inside the game folder for connection diagnostics. That folder also contains preferences.txt, Prism's NOTICE and licenses, and the miniaudio license. LICENSE-Cecil.txt covers the setup library.
