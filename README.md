# Curry (CurryurBuddy)

A pixel robot who lives on your Windows screen. He walks on top of your windows, listens for "Hey Curry", opens your apps and quizzes you on your notes.

[![Curry floating in, opening Calculator, explaining an error, playing fetch and doing tricks](docs/demo.gif)](docs/curry-demo.mp4)

**[Watch the full demo](docs/curry-demo.mp4)** (58 seconds, no sound)

![Curry's moves](docs/moves.gif)

He is one C# program of about 350 KB with no installer and no packages. It is built with the compiler that already comes with Windows.

## What he does

- **Talks with you.** Say "Hey Curry" or click him. He answers in a speech bubble, or out loud if you turn his voice on.
- **Opens things.** "Open Teams" or "open my resume" works for apps, websites, folders and files.
- **Eats your notes.** Drag a PDF, PowerPoint, Word or text file onto him. He writes a quiz, and what you miss comes back first next time.
- **Explains what you highlight.** Select any text and press Ctrl+Alt+E.
- **Keeps you company.** He dances to music, brings popcorn to videos, works next to you during a focus timer and makes an entrance when you open a window.
- **Plays.** Fetch, hide and seek, rock paper scissors, and a networking quiz that makes up its own subnetting questions.

## Try him

You need Windows 10 or 11.

1. Click **Code > Download ZIP** and unzip it.
2. Double-click **Start Curry.bat**. It builds `Curry.exe` in the same folder and wakes him up. Windows may warn you about a downloaded file. You can read the whole script and the source first.
3. To let him think, get a free Gemini API key from [Google AI Studio](https://aistudio.google.com/apikey), right-click him and pick **Plug in my brain**.

Without a key he still walks around, plays, runs the networking quiz and follows simple commands.

## How he works

| Part | What it does | File |
| --- | --- | --- |
| Drawing | A small 3D renderer written from scratch. Every joint is a number, so any two poses can blend. | `Figure.cs`, `Moves.cs` |
| Body | Walking, climbing, falling and being thrown. Window edges are the ground. | `Buddy.cs` |
| Hearing | Windows' offline speech recognition listens for his name. What you say next goes to Gemini. | `Ears.cs`, `Mic.cs` |
| Thinking | Races several Gemini models and takes the first good answer. A stronger model checks hard questions afterwards. | `Brain.cs` |
| Studying | Reads Word and PowerPoint files without any library, and keeps track of what you missed. | `Notes.cs`, `Study.cs` |
| Finding | Searches your apps and files by name. | `Find.cs` |
| Watching | Which windows are open and whether music or video is playing. | `Win.cs`, `Sound.cs`, `Eyes.cs` |
| Life | Focus timer, games, XP and hats. | `Life.cs`, `Games.cs` |

**Problems that were fun to solve**

- **Speed.** Free AI models are sometimes slow or full. Curry asks a small model first, starts a second one after a second, and uses whoever speaks first.
- **Mishearing.** The offline recognizer only knows a fixed list of phrases, so "give me a hint" once came out as "open Outlook". Now it is only trusted when it is nearly certain, and everything else goes to a model that understands whole sentences.
- **Scrolling on a wallpaper.** Windows does not send scrolling to the desktop, so he reads the raw finger positions from the touchpad.

## Privacy

- He only sends sound after he hears his name or you click him. Listening for the name happens on your computer.
- Your questions, the recording of them, the title of the window you're in, the title of a video he comments on, files you feed him and text you highlight go to Google's Gemini API. He sends a screenshot when you ask about something on your screen, and on his own only if you turn that on in his menu.
- On Google's free plan, what you send may be reviewed by people and used to improve their products. Don't feed him anything private.
- He stays out of windows that look private, such as banking, email and password managers. Add your own words under `PrivateWords` in `curry-settings.json`.
- Your API key is encrypted with your Windows account. Settings, notes and the log stay in his folder and are ignored by git.

## Good to know

- Speech needs an English speech pack in Windows.
- Some features talk to a companion wallpaper that isn't public yet. Without it, they stay quiet.
- AI answers and quiz questions can be wrong. Double-check anything important.

## Credits

Idea, design direction, testing and written code by [Abhav Singh](https://github.com/AbhavSingh-Shailesh). 

[MIT License](LICENSE)
