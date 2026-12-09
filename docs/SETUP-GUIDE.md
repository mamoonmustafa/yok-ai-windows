# Yok-AI Setup Guide (A to Z)

This guide takes you from nothing to a working Yok-AI connected to **Claude Code**, step by step.
You do **not** need to know programming. Follow the parts in order and tick each step as you go.

Once it's running, the **[Features Guide](FEATURES.md)** explains every feature: why it exists, what it does and how to use it.

**Contents**

- [Part 0: What you are setting up](#part-0-what-you-are-setting-up)
- [Part 1: Check your computer](#part-1-check-your-computer)
- [Part 2: Install Claude Code and sign in](#part-2-install-claude-code-and-sign-in)
- [Part 3: Download and open Yok-AI](#part-3-download-and-open-yok-ai)
- [Part 4: Connect Yok-AI to Claude Code](#part-4-connect-yok-ai-to-claude-code)
- [Part 5: Use it](#part-5-use-it)
- [Part 6: Turn on live transcription](#part-6-turn-on-live-transcription-optional)
- [Part 7: Show the window during screen sharing](#part-7-show-the-window-during-screen-sharing)
- [Part 8: Problems and fixes](#part-8-problems-and-fixes)
- [Part 9: No Claude plan? Other AI options](#part-9-no-claude-plan-other-ai-options)
- [Part 10: Build your own YokAI.exe from the source code](#part-10-build-your-own-yokaiexe-from-the-source-code)
- [Quick checklist](#quick-checklist)

---

## Part 0: What you are setting up

There are two programs:

| Program | What it does |
|---|---|
| **Claude Code** | Anthropic's AI assistant. It runs on your PC and is signed in to *your* Claude account. |
| **Yok-AI** | The small see-through window that sits on top of your meeting. When you ask it something, it quietly passes the question to Claude Code and shows you the answer. |

So the order is simple: **first install and sign in to Claude Code, then start Yok-AI.** Yok-AI finds Claude Code by itself. You do not paste any key into Yok-AI.

**What it costs:** Yok-AI is free. Claude Code uses your own Claude subscription (Pro or Max) or an Anthropic Console account with credit. If you have neither, see [Part 9](#part-9-no-claude-plan-other-ai-options) for free options.

---

## Part 1: Check your computer

You need:

- [ ] **Windows 10 (version 2004 or newer) or Windows 11.**
  To check: press the **Windows key + R**, type `winver`, press **Enter**. A box shows your version. Windows 11, or Windows 10 "Version 2004" or a higher number (20H2, 21H2, 22H2), is fine.
- [ ] **An internet connection** (for Claude to answer).
- [ ] **A Claude account** with a Pro/Max plan, or an Anthropic Console account. Make one at <https://claude.ai> if you don't have it.

.NET Framework 4.7.2, which Yok-AI needs, is already built into almost every Windows 10/11 PC. You don't have to install it.

---

## Part 2: Install Claude Code and sign in

### Step 2.1: Open PowerShell

1. Click the **Start** button (Windows logo, bottom left).
2. Type **PowerShell**.
3. Click **Windows PowerShell**. A blue or black window with a blinking cursor opens. This is where you type commands.

> Tip: to paste into PowerShell, **right-click** inside the window or press **Ctrl+V**. Press **Enter** to run what you pasted.

### Step 2.2: Install Claude Code

Copy this line, paste it into PowerShell, and press **Enter**:

```powershell
irm https://claude.ai/install.ps1 | iex
```

Wait until it finishes (it can take a minute or two). You'll see a message that Claude Code was installed.

> If Claude Code says it needs **Git for Windows**, download it from <https://git-scm.com/downloads/win>, install it by clicking **Next** on every screen, then go back to Step 2.1 and repeat Step 2.2.

### Step 2.3: Close and reopen PowerShell

Close the PowerShell window and open a new one (Step 2.1 again). Windows only picks up newly installed programs in new windows.

### Step 2.4: Check that it works

Type this and press **Enter**:

```powershell
claude --version
```

You should see a version number, for example `2.x.x (Claude Code)`.
If you see *"claude is not recognized..."*, see [Problems and fixes](#claude-is-not-recognized).

### Step 2.5: Sign in (only once)

**Easiest:** skip this step. When Yok-AI starts and Claude Code isn't signed in, it shows a **Sign in to Claude** button (also in Settings). Click it, sign in in the browser window that opens, and Yok-AI notices when you're done.

To sign in from PowerShell instead, type this and press **Enter**:

```powershell
claude
```

1. It may ask you to pick a color theme. Use the arrow keys and press **Enter**.
2. It asks how to sign in. Choose **your Claude account (Pro/Max)** or **Anthropic Console**, depending on what you have.
3. Your web browser opens. Sign in and click **Authorize/Allow**.
4. Go back to PowerShell. It may ask whether you trust the current folder. Press **Enter** to say yes.
5. When you see a box where you can type, Claude Code is ready. Type `hello` and press **Enter**. If it answers, everything works.
6. Type `/exit` and press **Enter** to close Claude Code. You can close PowerShell now.

**You only do this once.** Claude Code remembers your sign-in, and Yok-AI uses it from now on.

---

## Part 3: Download and open Yok-AI

### Step 3.1: Download

Click this link to download the app:
**<https://github.com/mamoonmustafa/yok-ai-windows/releases/latest/download/Yok-AI-v1.0.0-windows.zip>**

(Or open the [Releases page](https://github.com/mamoonmustafa/yok-ai-windows/releases) and download the newest `.zip` file.)

### Step 3.2: Unzip

1. Open your **Downloads** folder.
2. **Right-click** the zip file and choose **Extract All...**.
3. Choose a place you'll remember, for example your **Desktop**, and click **Extract**.
4. You now have a **Yok-AI** folder.

> Important: always run the app from the **extracted** folder, not from inside the zip. Keep all the files in that folder together. The extra files are needed for transcription.

### Step 3.3: Start it

1. Open the **Yok-AI** folder.
2. Double-click **`YokAI.exe`**.
3. If a blue box says **"Windows protected your PC"**: click **More info**, then **Run anyway**. This appears only because the app isn't code-signed yet.

Tip: to start it easily next time, right-click `YokAI.exe` → **Show more options** → **Send to** → **Desktop (create shortcut)**.

---

## Part 4: Connect Yok-AI to Claude Code

The first time it starts, Yok-AI shows the **Settings** screen.

1. **AI provider:** leave it on **Automatic (Claude Code if installed)**.
   You can also pick **Claude Code (your own, no key)** to be explicit. Both work the same if Claude Code is installed.
2. **API key:** leave it **empty**. Claude Code doesn't need one.
3. **Model:** leave it **empty** to use Claude Code's default model.
4. **Azure Speech key and region:** leave them **empty**. Transcription then uses the free speech recognizer built into Windows.
5. Click **Save and start**.

You should see a message like *"Settings saved. Using Claude Code (your own, no key)."*
The AI's name also appears at the bottom of the window. **Click it at any time to open Settings again.**

**How the connection works:** when you ask a question, Yok-AI starts Claude Code in the background (you won't see a window), gives it your question and any screenshots, and shows the answer. Screenshots go into a temporary folder that is deleted right after.

---

## Part 5: Use it

### Ask a question

Type in the box at the bottom and press **Enter** (or click the send button).

### Ask about something on your screen

- Press **Ctrl+Alt+C**. Yok-AI takes a screenshot and attaches it.
- Type your question, for example *"What is the answer to this?"*, and press **Enter**.

To send several screenshots together: press **Ctrl+Alt+C** once for each screenshot (up to 3), type your question, then press **Enter** to send them all.

### Keyboard shortcuts (these work even when another app is in front)

| Keys | What it does |
|---|---|
| `Ctrl+Alt+Y` | Show / hide the Yok-AI window |
| `Ctrl+Alt+C` | Take a screenshot and attach it |
| `Ctrl+Alt+K` (or `Ctrl+Alt+H`) | Keystroke protection on/off: what you type goes only into Yok-AI |
| `Ctrl+Alt+T` | Click-through on/off: the mouse goes to the window behind Yok-AI |
| `Ctrl+Alt+X` | **Emergency exit:** closes the app at once and deletes your saved settings |

Click the **?** button in the app to see this list.

### Buttons at the top

- **Click-through:** the mouse goes through Yok-AI to the window behind it. You still see Yok-AI, but you can click, scroll and select in the app underneath. Press **Ctrl+Alt+T** to type or click in Yok-AI again: click-through turns off and the cursor goes into the message box (the button can't be clicked while click-through is on).
- **Keyboard (on-screen keyboard):** opens a keyboard you click with the mouse. Nothing is typed on the real keyboard, so no keylogger can read it — use it for passwords and other secrets. Click a key to type it; **Shift** works for one key; **Enter** sends. Click **Keyboard** again to hide it.
- **Transcript:** shows or hides the Live Meeting Transcription block. Hide it when you only need the chat; a running transcription keeps going in the background. Yok-AI remembers your choice next time.
- **Prompts (meeting context):** set default instructions so every answer fits your meeting (for example "I am in a sales call for product X").
- **Memory (chat memory):** on = the AI remembers the conversation. Off = each question is answered fresh.
- On an answer: **Reply** answers a follow-up about that answer, **Focus** pins it.

### See through the window (opacity)

At the bottom left there's an **Opacity** slider. Drag it left to make Yok-AI more see-through (down to 20%), right to make it solid (100%). Yok-AI remembers the setting.

### Mouse pointer during screen sharing

Yok-AI is invisible in screen shares, but your **mouse pointer is not**. If the pointer changed shape over Yok-AI (for example to a hand or a text cursor), people watching would see it change over an empty-looking spot. So:

- Over Yok-AI the pointer always stays the plain **arrow**.
- For the best result, turn on **click-through** (`Ctrl+Alt+T`) while you're only reading. The mouse then goes to the window behind, and the pointer looks exactly like that window's. Press `Ctrl+Alt+T` again when you want to click in Yok-AI.

> **About screenshots of Yok-AI itself:** the window is hidden from screen sharing and recording, so if you take a normal screenshot you won't see it. That's on purpose. To show it to someone in a screenshot, start it with `--screenshot-mode` (see [Part 7](#part-7-show-the-window-during-screen-sharing)).

---

## Part 6: Turn on live transcription (optional)

Yok-AI can write down what the other people in your call say. It listens to your **computer's sound** (speakers or headphones), so no extra cable or setup is needed.

1. Make sure Windows has an **English speech pack**:
   **Start → Settings → Time & language → Speech**. Under *Manage voices* / *Speech language*, add **English (United States)** if it isn't there.
2. In Yok-AI, find **Live Meeting Transcription** and click the **toggle** to turn it on.
3. Play a video or join your call. Text appears as people speak.
4. Every few seconds the AI adds **notes**: key points, open questions and suggested actions.
5. **Select** any part of the transcript (or press **Enter** in it) to ask the AI about it.

Recordings are saved as WAV files in `%LOCALAPPDATA%\YokAI\Recordings`. To open that folder, press **Windows key + R**, paste `%LOCALAPPDATA%\YokAI\Recordings` and press **Enter**.

**More accurate transcription (optional):** add your own Azure Speech key and region in Settings. Azure's free tier includes 5 audio hours a month.

> Before recording or transcribing a call, get the other people's consent where the law requires it.

---

## Part 7: Show the window during screen sharing

Normally Yok-AI is **invisible** to screen sharing (Zoom, Teams, Meet), screen recorders and screenshots. Sometimes you *want* others to see it, for example to demo it, record a tutorial, or take a screenshot for a bug report.

For that, Yok-AI has **screenshot mode**: you start the app with the extra option `--screenshot-mode`.

| | Normal start | Start with `--screenshot-mode` |
|---|---|---|
| Visible in screen share, recordings and screenshots | No | **Yes** |
| Visible in the taskbar and Alt+Tab | No | No (unchanged) |
| Shortcuts, chat, transcription | Work | Work (unchanged) |

**Good to know**

- Screenshot mode is chosen **when the app starts**. It can't be switched on or off while Yok-AI is running.
- It lasts **for that run only**. Close Yok-AI and start it normally, and it is hidden again.
- **Close Yok-AI first** before starting it in the other mode. Two copies running at once fight over the keyboard shortcuts.

### Method A: A desktop shortcut (easiest, set up once)

You make a second shortcut that always starts Yok-AI in screenshot mode. After that, you just pick the shortcut you need.

1. Open the **Yok-AI** folder.
2. Right-click **`YokAI.exe`** → **Show more options** → **Send to** → **Desktop (create shortcut)**.
   *Purpose:* puts a shortcut to the app on your desktop.
3. On the desktop, right-click the new shortcut → **Rename**, and call it **Yok-AI (visible)**.
   *Purpose:* so you can tell it apart from the normal one.
4. Right-click it again → **Properties**.
5. In the **Target** box, click at the very **end** of the text, type **one space**, then type `--screenshot-mode`.
   It should look like this (your folder may be different):
   `"C:\Users\YourName\Desktop\Yok-AI\YokAI.exe" --screenshot-mode`
   *Purpose:* this extra option tells Yok-AI to stay visible to screen capture.
6. Click **OK**.

Now you have:

- **YokAI.exe** (or your normal shortcut): hidden from screen sharing.
- **Yok-AI (visible)**: visible in screen sharing.

### Method B: Start it from PowerShell

1. Open the **Yok-AI** folder.
2. Click the **address bar** at the top of the folder window (where the folder path is shown), type `powershell` and press **Enter**.
   *Purpose:* opens PowerShell already "inside" the Yok-AI folder, so you don't have to type the full path.
3. Run:

```powershell
.\YokAI.exe --screenshot-mode
```

What each part means:

| Part | Purpose |
|---|---|
| `.\` | "In this folder", so PowerShell looks for the program right here |
| `YokAI.exe` | The Yok-AI program |
| `--screenshot-mode` | The option that keeps the window visible to screen sharing and screenshots |

You can also run it from any PowerShell window by giving the full path (change it to where your Yok-AI folder is):

```powershell
& "C:\Users\YourName\Desktop\Yok-AI\YokAI.exe" --screenshot-mode
```

Here `&` means "run this program", and the quotes are needed because the path may contain spaces.

### Check that it worked

- Press **Windows key + Shift + S** (Snipping Tool) and look: the Yok-AI window should appear in the snip.
- Or start sharing your screen in Zoom/Teams/Meet and look at the preview.

### Go back to hidden

Close Yok-AI and start it normally (double-click `YokAI.exe`, or your normal shortcut).

---

## Part 8: Problems and fixes

### "claude is not recognized..."

- Close **all** PowerShell windows, open a new one, and try `claude --version` again.
- Still not working? Restart your PC and try again.
- Still not working? Repeat [Step 2.2](#step-22-install-claude-code). As another option, if you have Node.js installed, run `npm install -g @anthropic-ai/claude-code`.

### Yok-AI says "Claude Code was not found"

Yok-AI looks for Claude Code in the usual install places. Check that `claude --version` works in a **new** PowerShell window, then **close Yok-AI completely and start it again**.

### Yok-AI says "Your Claude sign-in has expired or is missing"

Click **Sign in to Claude** under that message (or in Settings), sign in in your browser, then send your question again. If the button doesn't help, open PowerShell, run `claude`, sign in again (Step 2.5), type `/exit`, then try again in Yok-AI.

### "Claude Code took too long to answer"

Yok-AI waits up to 3 minutes. Check your internet connection and ask again. A shorter question, or fewer screenshots, answers faster.

### "Windows has no speech recognizer installed"

Add an English speech pack (Part 6, step 1), then turn transcription off and on again.

### No transcript text appears

- Make sure sound is actually playing through your PC (you can hear it).
- Check the Windows volume isn't muted.
- Turn the transcription toggle off and on again.

### A shortcut doesn't work

Another app is already using those keys. Yok-AI shows a one-line warning at start naming the shortcut that failed. The rest still work. Close the other app, or use the buttons instead.

### My keyboard stopped typing anywhere

This happened in older builds when Yok-AI kept the keyboard while hidden, or when two copies were open. Newer builds fix it. If it still happens:

1. Click once on the app you want to type in (this gives it the keyboard back).
2. Still stuck? Press `Ctrl+Shift+Esc` to open Task Manager, find **YokAI** under *Processes*, and click **End task**.

### I can't find the window

Press **Ctrl+Alt+Y** to show it. It isn't in the taskbar or Alt+Tab on purpose.

### How do I close Yok-AI?

Use the close button on the window. `Ctrl+Alt+X` also closes it, but **deletes your saved settings** too.

### I want to see the window in my own screenshot or screen share

See [Part 7](#part-7-show-the-window-during-screen-sharing).

### Something else went wrong

Yok-AI keeps an error log at `%LOCALAPPDATA%\YokAI\error.log`. Open it with **Windows key + R** → paste the path → **Enter**. Include its content (with any personal text removed) when you [report a bug](https://github.com/mamoonmustafa/yok-ai-windows/issues).

---

## Part 9: No Claude plan? Other AI options

Open Settings (click the AI name at the bottom) and pick another **AI provider**:

| Provider | What you do | Cost |
|---|---|---|
| **Ollama** | Install [Ollama](https://ollama.com), open PowerShell and run `ollama pull llama3.2`. Pick *Ollama* in Settings. | Free, offline |
| **Groq** | Make a key at <https://console.groq.com>, paste it in *API key* | Free tier |
| **OpenRouter** | Make a key at <https://openrouter.ai>, paste it | Some models free |
| **Claude API** | Make a key (`sk-ant-...`) at <https://console.anthropic.com>, paste it | Pay as you go |
| **OpenAI** | Make a key at <https://platform.openai.com>, paste it | Pay as you go |
| **Custom** | Any OpenAI-compatible server (LM Studio, vLLM). Fill in *Server address (Base URL)* | Your choice |

Note: for screenshot questions, the model must support images ("vision"). Claude models do.

Your keys are stored only on your PC, encrypted so only your Windows account can read them.

---

## Part 10: Build your own YokAI.exe from the source code

Skip this part if you only want to *use* the app: the downloaded zip already has a ready `YokAI.exe`.
You need this part when you change the code (for example a keyboard shortcut) and want a new `YokAI.exe`.

**What "building" means:** the project is source code, text files written in C#. *Building* turns that text into the program `YokAI.exe` that Windows can run. The tool that does it is called **MSBuild**, and it comes with Visual Studio.

**How long it takes:** installing the tools once takes 15–40 minutes (a big download). After that, each build takes under a minute.

All commands below are typed into **PowerShell** (see [Step 2.1](#step-21-open-powershell)). Run them **one at a time**: paste one, press **Enter**, wait for it to finish, then do the next.

### Step 10.1: Install Git (once)

Git downloads the project's code from GitHub.

```powershell
winget install --id Git.Git -e
```

| Part | Purpose |
|---|---|
| `winget install` | Windows' built-in app installer: download and install a program |
| `--id Git.Git` | Which program: Git for Windows |
| `-e` | "Exact": install exactly this ID and nothing with a similar name |

Then **close PowerShell and open a new one**, so Windows finds `git`.

You can also download it by hand from <https://git-scm.com/downloads/win> and click **Next** on every screen.

### Step 10.2: Install the build tools (once)

You need MSBuild plus the .NET Framework 4.7.2 files. Pick **one** of the two options.

**Option A, with a command (smaller download, no editor):**

```powershell
winget install --id Microsoft.VisualStudio.2022.BuildTools -e --accept-package-agreements --accept-source-agreements --override "--quiet --wait --norestart --add Microsoft.VisualStudio.Workload.ManagedDesktopBuildTools --add Microsoft.Net.Component.4.7.2.TargetingPack --includeRecommended"
```

| Part | Purpose |
|---|---|
| `--id Microsoft.VisualStudio.2022.BuildTools` | Installs Visual Studio **Build Tools**: MSBuild without the full editor |
| `-e` | Install exactly this ID |
| `--accept-package-agreements --accept-source-agreements` | Accepts the license terms up front so the install doesn't stop to ask |
| `--override "..."` | Passes the options inside the quotes straight to the Visual Studio installer |
| `--quiet --wait --norestart` | Install without windows, wait until it's done, don't restart the PC |
| `--add ...ManagedDesktopBuildTools` | The ".NET desktop build tools" part, needed for WPF apps like Yok-AI |
| `--add ...4.7.2.TargetingPack` | The .NET Framework 4.7.2 files the project is built against |
| `--includeRecommended` | Also install the recommended extras for that workload |

Windows will show **"Do you want to allow this app to make changes?"**. Click **Yes**. Then wait: it downloads several GB and can take 10–30 minutes. It's done when PowerShell prints **Successfully installed**.

**Option B, with the installer window (includes the Visual Studio editor):**
Download **Visual Studio Community** (free) from <https://visualstudio.microsoft.com/>, run it, tick **.NET desktop development**, and click **Install**.

### Step 10.3: Download the code (once)

```powershell
cd $HOME\Desktop
```

*Purpose:* `cd` means "change directory". This moves PowerShell to your Desktop, so the code is downloaded there.

```powershell
git clone https://github.com/mamoonmustafa/yok-ai-windows.git
```

*Purpose:* downloads ("clones") the whole project from GitHub into a new folder called `yok-ai-windows`.

```powershell
cd yok-ai-windows
```

*Purpose:* moves PowerShell into the project folder. **All the next commands must be run from this folder.** If you open a new PowerShell later, run `cd $HOME\Desktop\yok-ai-windows` first.

> Already have the code (for example you changed it)? Skip this step and just `cd` into your project folder.

### Step 10.4: Tell PowerShell where MSBuild is (every new PowerShell window)

Normal PowerShell doesn't know where MSBuild was installed. This command finds it and remembers it as `$msb`:

```powershell
$msb = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
```

| Part | Purpose |
|---|---|
| `$msb = ...` | Saves the result in a variable named `$msb`, so later commands can use it |
| `vswhere.exe` | A small tool that comes with Visual Studio and knows where it is installed |
| `-latest -products *` | Look at the newest install, whether it's Build Tools, Community or another edition |
| `-requires Microsoft.Component.MSBuild` | Only installs that include MSBuild |
| `-find "MSBuild\**\Bin\MSBuild.exe"` | Return the full path of `MSBuild.exe` |
| `Select-Object -First 1` | Keep just one result if there are several |

Check it worked:

```powershell
$msb
```

*Purpose:* prints the saved path. You should see something like
`C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe`.
If nothing is printed, Step 10.2 didn't finish. Run it again.

> The variable is forgotten when you close PowerShell. In a new window, run Step 10.4 again.
> Alternative: open **Developer PowerShell for VS 2022** from the Start menu. There you can type `msbuild` directly instead of `& $msb`.

### Step 10.5: Download the libraries the project uses (first build, or after they change)

```powershell
& $msb StealthAssistWPF.sln -t:Restore -p:RestorePackagesConfig=true
```

| Part | Purpose |
|---|---|
| `& $msb` | Run MSBuild (the `&` means "run the program at this path") |
| `StealthAssistWPF.sln` | The "solution" file: the list of what to build. (`StealthAssistWPF` is the project's original name.) |
| `-t:Restore` | The task to do: *restore*, meaning download the NuGet packages (ready-made libraries for audio, Azure speech, JSON and so on) into a `packages` folder |
| `-p:RestorePackagesConfig=true` | This project lists its libraries in an older format (`packages.config`). This switch tells MSBuild to read that format. |

It's finished when the prompt comes back without red error text.

### Step 10.6: Build the app

**Release build** (the version you run day to day or give to others):

```powershell
& $msb StealthAssistWPF.sln -p:Configuration=Release
```

| Part | Purpose |
|---|---|
| `-p:Configuration=Release` | Build the optimized, final version |

Success looks like this line near the end:
`StealthAssistWPF -> ...\StealthAssistWPF\bin\Release\YokAI.exe`

Yellow **warning** lines are normal. Only red **error** lines mean the build failed.

**Debug build** (for developers looking for bugs; slower, has extra debugging info):

```powershell
& $msb StealthAssistWPF.sln -p:Configuration=Debug
```

The result goes to `StealthAssistWPF\bin\Debug\YokAI.exe` instead.

**Clean rebuild** (throws away old build files and builds everything fresh; use it if something seems stuck or out of date):

```powershell
& $msb StealthAssistWPF.sln -t:Rebuild -p:Configuration=Release
```

| Part | Purpose |
|---|---|
| `-t:Rebuild` | Delete the previous build output, then build from scratch |

> **Close Yok-AI before building.** If `YokAI.exe` is running, Windows locks the file and the build fails with "file is being used by another process".

### Step 10.7: Run and test your build

```powershell
.\StealthAssistWPF\bin\Release\YokAI.exe
```

*Purpose:* starts the exe you just built (`.\` means "starting from this folder").

To test with the window visible in screenshots and screen shares (see [Part 7](#part-7-show-the-window-during-screen-sharing)):

```powershell
.\StealthAssistWPF\bin\Release\YokAI.exe --screenshot-mode
```

Things worth checking after a change: a chat answer, a screenshot question (`Ctrl+Alt+C`), transcription on and off, show/hide (`Ctrl+Alt+Y`), and that the window is hidden from screen sharing when started **without** `--screenshot-mode`.

### Step 10.8: Make a zip you can share (optional)

The `bin\Release` folder has many extra files (`.xml`, `.pdb`) that users don't need. These commands copy only the needed files into a clean folder and zip it. Run them one by one from the project folder.

```powershell
New-Item -ItemType Directory -Force dist\Yok-AI
```

*Purpose:* creates the folder `dist\Yok-AI` (`-Force` = no error if it already exists).

```powershell
Copy-Item StealthAssistWPF\bin\Release\YokAI.exe, StealthAssistWPF\bin\Release\YokAI.exe.config dist\Yok-AI
```

*Purpose:* copies the program and its settings file. All other libraries are already packed inside `YokAI.exe`.

```powershell
Copy-Item StealthAssistWPF\bin\Release\Microsoft.CognitiveServices.Speech.*.dll dist\Yok-AI
```

*Purpose:* copies the Azure Speech files. They can't be packed inside the exe, so they must sit next to it. (`*` means "every file whose name matches".)

```powershell
Copy-Item -Recurse -Force StealthAssistWPF\bin\Release\x86 dist\Yok-AI
```

*Purpose:* copies the `x86` folder (32-bit Azure Speech files). `-Recurse` = include everything inside the folder.

```powershell
Compress-Archive -Path dist\Yok-AI -DestinationPath dist\Yok-AI-windows.zip -Force
```

*Purpose:* zips the `Yok-AI` folder into `dist\Yok-AI-windows.zip`. `-Force` overwrites an older zip with the same name.

```powershell
explorer dist
```

*Purpose:* opens the `dist` folder in File Explorer, so you can see the zip and the ready `Yok-AI` folder.

The `dist` folder is ignored by Git, so these files are never uploaded by accident.

### Step 10.9: Build problems and fixes

| Message | What it means | Fix |
|---|---|---|
| `'msbuild' is not recognized` or `$msb` is empty | PowerShell doesn't know where MSBuild is | Run [Step 10.4](#step-104-tell-powershell-where-msbuild-is-every-new-powershell-window) again, or use *Developer PowerShell for VS 2022* |
| `This project references NuGet package(s) that are missing` | The libraries weren't downloaded | Run [Step 10.5](#step-105-download-the-libraries-the-project-uses-first-build-or-after-they-change) |
| `The reference assemblies for .NETFramework,Version=v4.7.2 were not found` | The .NET 4.7.2 files are missing | Run Step 10.2 again (it includes the 4.7.2 targeting pack) |
| `The process cannot access the file ... because it is being used by another process` | `YokAI.exe` is still running | Close Yok-AI, then build again |
| `Cannot find path ... StealthAssistWPF.sln` | PowerShell is in the wrong folder | `cd` into the project folder (Step 10.3) |
| Red `error CS....` lines | The C# code has a mistake | Read the file name and line number in the message and fix the code there |

### Build with the Visual Studio editor instead (Option B users)

1. Double-click `StealthAssistWPF.sln`. Visual Studio opens.
2. At the top, change **Debug** to **Release** if you want the final version.
3. Optional: **Project → Properties → Debug**, and in *Command line arguments* type `--screenshot-mode` to see the window while testing.
4. Press **F5** (build and run) or **Ctrl+Shift+B** (build only). Libraries download automatically on the first build.

### Use Claude Code to work on the code

Claude Code can also help you change this project:

1. Open PowerShell in the project folder (`cd yok-ai-windows`).
2. Run `claude`.
3. Ask in plain words, for example *"Explain how transcription works"*, *"Change the screenshot shortcut to Ctrl+Alt+S"*, or *"Build a new Release exe and zip it"*.

The repository includes a [`CLAUDE.md`](../CLAUDE.md) file. It tells Claude Code how the project is built and organized, so it gives better answers from the start. Before sending a change, read [CONTRIBUTING.md](../CONTRIBUTING.md).

---

## Quick checklist

- [ ] Windows 10 (2004+) or 11
- [ ] Claude Code installed: `claude --version` shows a number
- [ ] Signed in once with `claude`
- [ ] Yok-AI zip downloaded and **extracted**
- [ ] `YokAI.exe` started (More info → Run anyway, if asked)
- [ ] Settings: provider **Automatic**, API key empty → **Save and start**
- [ ] Asked a test question and got an answer
- [ ] (Optional) English speech pack added, transcription toggle on

Done. Use it responsibly: respect the rules of your meetings, exams and interviews, and the people you talk to.
