<div align="center">

# Yok-AI: the private AI copilot for client and sales calls

**Live transcription, instant AI answers and screenshot Q&A, in a window screen shares can't see.**

A free, open-source Windows app that sits on top of your meeting, writes down what people say,
and tells you the key points and what to ask next. Your notes stay out of screen shares in Zoom, Teams and Meet, and no bot joins the call.
No server, no account: bring your own AI (your own Claude Code, an API key, or a free local model).

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6)
![.NET Framework 4.7.2](https://img.shields.io/badge/.NET%20Framework-4.7.2-512BD4)
[![PRs welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](CONTRIBUTING.md)

<br/>

[![Download for Windows](https://img.shields.io/badge/Download%20for%20Windows-Yok--AI%20v1.0.0%20%28zip%2C%209.5%20MB%29-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/mamoonmustafa/yok-ai-windows/releases/latest/download/Yok-AI-v1.0.0-windows.zip)

**No coding needed:** download the zip → unzip it → double-click `YokAI.exe`.<br/>
If Windows shows "Windows protected your PC", click **More info** → **Run anyway** (the app isn't code-signed yet).<br/>
[All releases](https://github.com/mamoonmustafa/yok-ai-windows/releases) · **New to this? Follow the [step-by-step setup guide](docs/SETUP-GUIDE.md).**

</div>

> **About the screenshots:** Yok-AI hides its own window from screen capture, so a normal screenshot or recording shows only what is behind it. The pictures below were taken with the app started as `YokAI.exe --screenshot-mode`, which turns the hiding off for that run only. That is why the badge says **Visible**; in normal use it is a green **Hidden**. The client and proposal in them are made up.

<p align="center">
  <img src="docs/screenshots/insights.png" width="32%" alt="Live transcript of a client call with AI notes and questions to ask" />
  <img src="docs/screenshots/chat.png" width="32%" alt="Asking what to say when a client finds the quote too high" />
  <img src="docs/screenshots/screenshot-question.png" width="32%" alt="Asking which package fits a client from a screenshot of a proposal" />
</p>

## Contents

- [Who it's for](#who-its-for)
- [Features](#features)
- [Choose your AI](#choose-your-ai)
- [Download and install](#download-and-install)
- [First run](#first-run)
- [Keyboard shortcuts](#keyboard-shortcuts)
- [Screenshots](#screenshots)
- [Privacy](#privacy)
- [Build from source](#build-from-source)
- [Contributing](#contributing)
- [Use it responsibly](#use-it-responsibly)
- [License](#license)

## Who it's for

Yok-AI is made for people who talk to clients for a living and need answers during the call, not after it.

| You are | How Yok-AI helps |
|---|---|
| **An agency, freelancer or consultant** | Catch every requirement in a discovery call, and get suggested questions and next steps while the client is still talking. |
| **In sales** | Answer product questions and objections quickly, with your own product and pricing notes as context. |
| **In support or technical calls** | Take a screenshot of an error, slide or document and ask about it. |
| **Working with sensitive information** | Keep notes out of your screen share, and run speech and AI on your own PC with Windows speech and Ollama. |

**What makes it different**
- **Your own AI:** use the Claude plan, API key or local model you already have.
- **No Yok-AI server or account:** what you share goes only to the AI and speech provider you chose.
- **No bot in the meeting:** it listens to your computer's sound, so nothing joins the call.

## Features

Every feature, with why it exists and how to use it, is explained in the **[Features Guide](docs/FEATURES.md)**.

**Stays private on your screen**
- Hidden from screen sharing and recording (Zoom, Teams, Meet, OBS, Snipping Tool and others see through it), including its tooltips and dropdowns.
- Hidden from Alt+Tab and the taskbar; always on top, with an opacity slider to see the window behind it.
- The mouse pointer doesn't distract people watching your screen: it stays a plain arrow over Yok-AI, and click-through mode (`Ctrl+Alt+T`) passes the mouse to the window behind, so the pointer looks exactly like that window's.
- Global shortcuts work from any app, so you never need to click on it.
- Keystroke protection: what you type goes only into Yok-AI, not the app underneath.
- On-screen keyboard (**Keyboard** button): click keys with the mouse so nothing is typed on the real keyboard; no keylogger can read it, not even one that started after Yok-AI.
- Emergency exit closes it instantly and deletes your saved settings.

**AI chat**
- Works with your own Claude Code, Claude API, OpenAI, Groq, OpenRouter, Ollama or any OpenAI-compatible server.
- Send one screenshot or several at once, with thumbnails you can remove before sending. Or turn on auto-send (**Auto-send** button) to send each screenshot the moment you take it.
- Reply to a specific answer (**Reply**) or pin one (**Focus**) to focus on it.
- Chat memory on or off (**Memory** button): keep the conversation, or ask each question fresh.

**Live meeting transcription**
- Free and offline by default, using the speech recognizer built into Windows. Optional Azure Speech for higher accuracy with your own key.
- Hears the computer's audio (the other people in the call) through system loopback; no virtual cable needed.
- Live text as people speak, final lines with timestamps, word count and speaker-change detection.
- AI notes every few seconds: key points, open questions and suggested actions.
- Select any part of the transcript (or press Enter in it) to ask the AI about it.
- Records the meeting audio to a local WAV file, and exports the session.
- Show or hide the transcript block (**Transcript** button) to give the chat more room; transcription keeps running while hidden.

**Meeting context**
- Set default instructions (**Prompts** button) for transcript lines, screenshots and selected text, so every answer fits your meeting.

## Choose your AI

| Option | What you need | Cost |
|---|---|---|
| **Claude Code** (picked automatically if installed) | [Claude Code](https://claude.com/claude-code) installed and signed in on your PC | Your own Claude plan |
| Claude API | An Anthropic API key (`sk-ant-...`) | Pay as you go |
| OpenAI | An OpenAI API key | Pay as you go |
| Groq | A Groq API key | Free tier available |
| OpenRouter | An OpenRouter key | Many models, some free |
| Ollama | [Ollama](https://ollama.com) running on your PC | Free, offline |
| Custom | Any OpenAI-compatible server (LM Studio, vLLM, ...) | Your choice |

Transcription needs no key. For better accuracy you can add your own [Azure Speech](https://azure.microsoft.com/products/ai-services/ai-speech) key (Azure's free tier includes 5 audio hours a month).

## Download and install

1. Download [`Yok-AI-v1.0.0-windows.zip`](https://github.com/mamoonmustafa/yok-ai-windows/releases/latest/download/Yok-AI-v1.0.0-windows.zip) (or pick a version on the [Releases](../../releases) page) and unzip it anywhere (for example your Desktop). Nothing to install.
   Then double-click `YokAI.exe` inside the `Yok-AI` folder. Keep the other files next to it: they are needed for Azure transcription.
2. Run it. Windows SmartScreen may warn about an unsigned app: click **More info > Run anyway**.

**Requirements**
- Windows 10 version 2004 or later, or Windows 11 (needed for hiding from screen capture).
- .NET Framework 4.7.2 or later (already on almost every Windows 10/11 PC).
- For free transcription: an English Windows speech pack. If Yok-AI says none is installed, open **Settings > Time & language > Speech** and add one.

## First run

<img src="docs/screenshots/settings.png" width="380" align="right" alt="Settings screen" />

1. The Settings screen opens.
2. Leave **AI provider** on *Automatic* if you have Claude Code. Otherwise pick a provider and paste your key.
3. Optional: add an Azure Speech key and region. Leave them empty to use free Windows speech.
4. Click **Save**.

Click the AI name at the bottom of the window to open Settings again at any time.

**Using your own Claude Code**
1. Install Claude Code: https://claude.com/claude-code
2. Start Yok-AI. It finds `claude` on your PC and sends questions through it. No key is stored in Yok-AI.
3. If Claude Code isn't signed in (or its sign-in expired), Yok-AI says so and shows a **Sign in to Claude** button, in the chat and in Settings. It opens your browser; sign in there and Yok-AI notices when you're done. You can also run `claude` in a terminal once instead.

<br clear="right" />

## Keyboard shortcuts

| Keys | Action |
|---|---|
| `Ctrl+Alt+Y` | Show / hide the window |
| `Ctrl+Alt+C` | Take a screenshot and attach it |
| `Ctrl+Alt+K` | Keystroke protection on / off (`Ctrl+Alt+H` does the same) |
| `Ctrl+Alt+T` | Click-through on / off: the mouse goes to the window behind Yok-AI |
| `Ctrl+Alt+X` | Emergency exit (closes and deletes saved settings) |

If another app already uses one of these, Yok-AI shows a one-line warning at start and the rest keep working.

## Screenshots

| Main window | Keyboard shortcuts (?) |
|---|---|
| <img src="docs/screenshots/main-window.png" alt="Main window" /> | <img src="docs/screenshots/shortcuts.png" alt="Shortcuts panel" /> |
| **Live transcription** | **Meeting context (Prompts)** |
| <img src="docs/screenshots/transcription.png" alt="Live transcription" /> | <img src="docs/screenshots/context.png" alt="Default prompts panel" /> |

## Privacy

- **No Yok-AI server, account, analytics or telemetry.** The app talks only to the AI provider you chose.
- Your keys are saved only on your PC in `%LOCALAPPDATA%\YokAI\settings.dat`, encrypted with Windows DPAPI so only your Windows account can read them.
- Free Windows transcription runs fully on your PC. Audio goes to Azure only if you add your own Azure key.
- Your meeting-context prompts are saved in the same encrypted `settings.dat`. Meeting recordings (`Recordings\*.wav`) and an error log stay in `%LOCALAPPDATA%\YokAI`.
- In Claude Code mode, screenshots are written to a temporary folder for the request and deleted right after.

## Build from source

1. Install [Visual Studio 2022 or later](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload.
2. Open `StealthAssistWPF.sln`. NuGet packages restore on first build.
3. Build **Release**. The output is `StealthAssistWPF\bin\Release\YokAI.exe` (managed libraries are bundled by Costura.Fody; the Azure Speech native DLLs and the `x86` folder must stay next to it).

From a Developer PowerShell:

```powershell
msbuild StealthAssistWPF.sln -t:Restore -p:RestorePackagesConfig=true
msbuild StealthAssistWPF.sln -p:Configuration=Release
```

Run `YokAI.exe --screenshot-mode` to see the window in your own screenshots while testing.

**Code map**

| Path | What it does |
|---|---|
| `StealthAssistWPF/MainWindow.xaml(.cs)` | The UI, shortcuts, screenshots, transcription and AI notes |
| `StealthAssistWPF/Services/AiClient.cs` | All AI providers (Claude Code, Claude API, OpenAI-compatible) |
| `StealthAssistWPF/Services/AiSettings.cs` | Settings and encrypted local storage |
| `StealthAssistWPF/Services/WindowsSpeech.cs` | Free offline speech to text (Windows recognizer) |
| `StealthAssistWPF/Utilities/NativeMethods.cs` | Windows APIs: capture hiding, hotkeys |

## Contributing

Bug reports, ideas and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) for what you need and how to send a change, and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Report security problems privately as described in [SECURITY.md](SECURITY.md).

## Use it responsibly

Yok-AI keeps your own notes private; it is not a way around the rules of a meeting or workplace. Respect those rules and the people you talk to, and get consent where the law requires it before you record or transcribe a call. You are responsible for how you use this software.

## License

[MIT](LICENSE): free to use, change and share, including commercially, as long as the copyright notice stays. The software comes with no warranty.
