# Yok-AI Features Guide

Yok-AI is a private AI assistant for client and sales calls, made for agencies, freelancers, consultants and sales teams. This guide covers every feature in Yok-AI for Windows, explained in plain words: **why it exists**, **what it does**, and **how to use it**.

New to Yok-AI? Set it up first with the [Setup Guide](SETUP-GUIDE.md), then come back here.

---

## Contents

- [Quick overview](#quick-overview)
- [All keyboard shortcuts](#all-keyboard-shortcuts)
- **Part A: Staying private on screen**
  - [1. Hidden from screen sharing and recording](#1-hidden-from-screen-sharing-and-recording)
  - [2. Hidden from Alt+Tab and the taskbar, always on top](#2-hidden-from-alttab-and-the-taskbar-always-on-top)
  - [3. Show / hide the window (Ctrl+Alt+Y)](#3-show--hide-the-window-ctrlalty)
  - [4. Opacity slider](#4-opacity-slider)
  - [5. A mouse pointer that stays the same](#5-a-mouse-pointer-that-stays-the-same)
  - [6. Click-through mode (Ctrl+Alt+T)](#6-click-through-mode-ctrlaltt)
  - [7. Keystroke protection (Ctrl+Alt+K)](#7-keystroke-protection-ctrlaltk)
  - [8. On-screen keyboard](#8-on-screen-keyboard)
  - [9. Emergency exit (Ctrl+Alt+X)](#9-emergency-exit-ctrlaltx)
  - [10. Only one copy at a time](#10-only-one-copy-at-a-time)
  - [11. Screenshot mode (--screenshot-mode)](#11-screenshot-mode---screenshot-mode)
- **Part B: AI chat**
  - [12. Bring your own AI](#12-bring-your-own-ai)
  - [13. Chat with formatted answers](#13-chat-with-formatted-answers)
  - [14. Screenshot questions (Ctrl+Alt+C)](#14-screenshot-questions-ctrlaltc)
  - [15. Reply to a specific answer](#15-reply-to-a-specific-answer)
  - [16. Pin an answer / focus mode](#16-pin-an-answer--focus-mode)
  - [17. Chat memory](#17-chat-memory)
- **Part C: Live meeting transcription**
  - [18. Live transcription](#18-live-transcription)
  - [19. AI notes](#19-ai-notes)
  - [20. Ask the AI about any part of the transcript](#20-ask-the-ai-about-any-part-of-the-transcript)
  - [21. Meeting recording](#21-meeting-recording)
  - [22. Export the session](#22-export-the-session)
  - [23. Show / hide the transcript block](#23-show--hide-the-transcript-block)
- **Part D: Meeting context**
  - [24. Default prompts](#24-default-prompts)
- **Part E: Settings and privacy**
  - [25. Settings screen](#25-settings-screen)
  - [26. Your data stays on your PC](#26-your-data-stays-on-your-pc)
- [Use it responsibly](#use-it-responsibly)

---

## Quick overview

| Area | What you get |
|---|---|
| **Privacy on screen** | Invisible to screen sharing and recording, hidden from Alt+Tab and the taskbar, adjustable opacity, a pointer that stays the same, click-through, keystroke protection, an on-screen keyboard and an emergency exit. |
| **AI chat** | Use your own AI (Claude Code, Claude API, OpenAI, Groq, OpenRouter, Ollama or your own server), ask about screenshots, reply to or pin answers, keep or forget the conversation. |
| **Transcription** | Live text of what people in your call say, AI notes every few seconds, ask about any part, recording and export. |
| **Meeting context** | Default instructions so every answer fits the meeting you're in. |

### The buttons at the top of the window

<img src="screenshots/main-window.png" width="380" alt="The Yok-AI main window" />

In the title bar:

| Button | What it does | Section |
|---|---|---|
| Keyboard icon | List of keyboard shortcuts | [Shortcuts](#all-keyboard-shortcuts) |
| Gear | Settings: AI provider, keys, speech | [25](#25-settings-screen) |
| − / × | Hide (`Ctrl+Alt+Y` brings it back) / close | |

Under the title bar, a row of labelled buttons. Each one turns purple while its feature is on:

| Button | What it does | Section |
|---|---|---|
| **Transcript** | Show / hide the transcript block | [23](#23-show--hide-the-transcript-block) |
| **Prompts** | Meeting context (default prompts) | [24](#24-default-prompts) |
| **Memory** | Chat memory on / off | [17](#17-chat-memory) |
| **Auto-send** | Auto-send screenshots on / off | [14](#14-screenshot-questions-ctrlaltc) |
| **Keyboard** | Show / hide the on-screen keyboard | [8](#8-on-screen-keyboard) |
| **Click-through** | Turn click-through on | [6](#6-click-through-mode-ctrlaltt) |

The green **Hidden** badge next to the name means Yok-AI is hidden from screen sharing and recordings. It says **Visible** (amber) when started with `--screenshot-mode`, **Black box** (amber) on Windows 10 before version 2004, where screen shares show a black rectangle where Yok-AI is, and **Not hidden** (red) if Windows refused to hide it: then Yok-AI shows up in screen shares.

At the bottom: the **Opacity** slider on the left ([4](#4-opacity-slider)) and the AI name on the right (click it to open Settings, [25](#25-settings-screen)).

---

## All keyboard shortcuts

These work from **any app**, even when Yok-AI isn't in front.

| Keys | What it does | Section |
|---|---|---|
| `Ctrl+Alt+Y` | Show / hide the window | [3](#3-show--hide-the-window-ctrlalty) |
| `Ctrl+Alt+C` | Take a screenshot and attach it | [14](#14-screenshot-questions-ctrlaltc) |
| `Ctrl+Alt+T` | Click-through on / off | [6](#6-click-through-mode-ctrlaltt) |
| `Ctrl+Alt+K` (or `Ctrl+Alt+H`) | Keystroke protection on / off | [7](#7-keystroke-protection-ctrlaltk) |
| `Ctrl+Alt+X` | Emergency exit (or clear attached screenshots first) | [9](#9-emergency-exit-ctrlaltx) |

Inside Yok-AI: **Enter** sends a message, **Ctrl+Enter** adds a new line, **Esc** leaves focus mode.

If another app already uses one of these shortcuts, Yok-AI shows a one-line warning when it starts, naming the shortcut that didn't work. All the others still work.

---

# Part A: Staying private on screen

## 1. Hidden from screen sharing and recording

**Why it was needed**
During a client call you often share your screen, for example to show a proposal or a demo. A normal assistant window would show up for everyone, and so would any notes or answers on it. Yok-AI is meant to be your private helper, so other people must not see it.

**What it does**
Yok-AI asks Windows to leave its window out of every screen capture (the `WDA_EXCLUDEFROMCAPTURE` setting). Zoom, Teams, Meet, OBS, the Snipping Tool and screen recorders see straight through it, as if it weren't there, while **you** see it normally on your monitor.
Tooltips, dropdown lists and menus are separate little windows in Windows. Yok-AI hides them too, the moment they're created.

**How to use it**
Nothing to do: it's always on.
To check: start sharing your screen and look at the preview, or press `Win+Shift+S` (Snipping Tool). Yok-AI shouldn't appear.

**Good to know**
- Needs Windows 10 version 2004 or newer, or Windows 11.
- Your **mouse pointer is not hidden** (Windows always draws it). See [5](#5-a-mouse-pointer-that-stays-the-same) and [6](#6-click-through-mode-ctrlaltt) for how Yok-AI deals with that.
- A phone camera pointed at your screen can of course still see it.

## 2. Hidden from Alt+Tab and the taskbar, always on top

**Why it was needed**
While you share your screen, an extra "Yok-AI" button in the taskbar or Alt+Tab distracts from what you're presenting. And during a call you need it to stay above the meeting window without clicking it back into view.

**What it does**
- Yok-AI runs as a "tool window": it has **no taskbar button** and doesn't appear in **Alt+Tab**.
- It's **always on top** of other windows.

**How to use it**
Nothing to do. To bring it back when you can't find it, press `Ctrl+Alt+Y`.

## 3. Show / hide the window (Ctrl+Alt+Y)

**Why it was needed**
Sometimes you want the screen clear, for example to read a document behind it, or because someone is standing next to you. Clicking around to minimize and restore is slow and visible.

**What it does**
`Ctrl+Alt+Y` shrinks Yok-AI to a tiny, almost invisible dot; pressing it again brings it back at full size. When it hides, it **hands the keyboard back** to the app you were using just before, so your typing never disappears into an invisible window.

**How to use it**
Press `Ctrl+Alt+Y` from anywhere. Press it again to show the window.

**Good to know**
This shortcut used to be `Ctrl+Alt+Space`. It was changed because the Claude desktop app uses `Ctrl+Alt+Space` too.

## 4. Opacity slider

**Why it was needed**
Yok-AI sits on top of your meeting or document. Sometimes you need to see what's behind it without moving it out of the way.

**What it does**
Makes the whole Yok-AI window more or less see-through, from 20% (very faint) to 100% (solid). Yok-AI remembers your setting for next time.

**How to use it**
1. Find **Opacity** at the bottom left of the window.
2. Drag the slider left to make Yok-AI more see-through, right to make it solid. The number next to it shows the current value.

**Good to know**
Opacity only changes what *you* see. Others in a screen share never see Yok-AI at any opacity.

## 5. A mouse pointer that stays the same

**Why it was needed**
Yok-AI is invisible in a screen share, but the mouse pointer isn't. Normally the pointer changes shape: a hand over buttons, a text cursor (I-beam) over a text box, arrows on window edges. To people watching your share, a pointer that turns into a hand over what looks like an empty area is confusing and distracts from what you're showing.

**What it does**
Over Yok-AI the pointer always stays the **plain arrow**: on buttons, on the message box, on the window edges, everywhere.

**How to use it**
Nothing to do: it's always on.

**Good to know**
A plain arrow over a spot where the app behind would show a text cursor can still look a little odd. For a perfect match, use [click-through mode](#6-click-through-mode-ctrlaltt).

## 6. Click-through mode (Ctrl+Alt+T)

**Why it was needed**
Even with the plain arrow, the pointer over Yok-AI doesn't behave like the app underneath: it doesn't turn into a text cursor over text or a hand over links, and clicks go to Yok-AI instead of to the app. In a screen share that difference can distract people. And when you only want to *read* Yok-AI, it shouldn't get in the way of working in the app behind.

**What it does**
The mouse goes **straight through** Yok-AI to the window behind it:
- The pointer is exactly what that window would show (text cursor, hand, resize arrows...), so a screen share sees nothing unusual.
- Clicks, scrolling and selecting all happen in the app behind.
- You still see Yok-AI and can read it.
- A yellow badge **"Click-through · Ctrl+Alt+T to use"** appears at the top.

**How to use it**
1. Turn it on with `Ctrl+Alt+T`, or click **Click-through** at the top.
2. Work in the app behind as normal.
3. When you want to type or click in Yok-AI, press `Ctrl+Alt+T` again. Click-through turns off, Yok-AI comes to the front and the cursor is already in the message box.

**Good to know**
- While click-through is on you **can't click** Yok-AI's buttons, including the Click-through button itself, and you can't put the cursor in its message box. Use `Ctrl+Alt+T` to turn it off.
- `Ctrl+Alt+T` always works to turn click-through off, even if another app already uses that shortcut.
- Yok-AI always starts with click-through off, so you never get stuck.
- Tip for screen shares: keep click-through on while you're reading answers; turn it off only to click.

## 7. Keystroke protection (Ctrl+Alt+K)

**Why it was needed**
Some programs watch everything you type on the keyboard, in every app: keyloggers, some monitoring tools, automation tools. When you type a question into Yok-AI, those programs could read it.

**What it does**
Windows passes every key press along a line of programs that are "listening" to the keyboard, and only then to the app you're typing in. When protection is on and you're typing into Yok-AI's message box, Yok-AI catches each key, types it into its own box itself, and **stops the key from going further**. Listening programs that started *before* Yok-AI never get it.
- It uses your own keyboard layout: Caps Lock, every symbol and other languages (for example Urdu) come out exactly as normal.
- It only acts while Yok-AI's visible message box really has focus. In other apps, or while Yok-AI is hidden, your keyboard works completely normally.
- Shortcuts (Ctrl / Alt / Win combinations), Alt+Tab, Esc, Tab and the F-keys always pass through.

**How to use it**
1. Press `Ctrl+Alt+K` (or `Ctrl+Alt+H`).
2. The message box turns a darker color, and the chat shows *"Enhanced keyboard protection activated"*.
3. Type in Yok-AI as usual. **Enter** sends.
4. Press `Ctrl+Alt+K` again to turn it off.

**Good to know: what it can't stop**
- A program that started **after** Yok-AI. Windows gives each key to the newest listener first, so that program sees the key before Yok-AI can stop it.
- Tools that read the keyboard directly (not by listening in the line), or that run as drivers.
- The Settings screen's API key box isn't covered.

For real protection of passwords and secrets, use the [on-screen keyboard](#8-on-screen-keyboard) instead.

## 8. On-screen keyboard

**Why it was needed**
[Keystroke protection](#7-keystroke-protection-ctrlaltk) can't stop every keylogger. Any program that reads the keyboard, no matter when it started or how it works, sees a key the moment you press it. The only way to be completely safe is to **not press real keys at all** for sensitive text.

**What it does**
Shows a keyboard inside Yok-AI that you click with the **mouse**. Each click puts the character straight into the message box. No real key is pressed, so there is nothing for any keylogger to record, whether it started before or after Yok-AI, or reads the keyboard directly.

**How to use it**
1. Click **Keyboard** at the top. The keyboard opens under the message box and the button turns purple.
2. Click keys to type.
3. **Shift** works for the next key only (for a capital letter or a symbol like `@`), then turns itself off. While Shift is on, every key shows what it will type (`2` becomes `@`).
4. **Space**, **Back** (delete the last character) and **Enter** (send) are on the bottom row.
5. Click **Keyboard** again to hide it. Yok-AI remembers whether it was open.

**Good to know**
- Use it for **passwords, keys and anything secret**. Text typed on the real keyboard can still be seen by keyloggers.
- You can mix: type ordinary words on the real keyboard and the secret part with the mouse.
- It types English (US) characters.

## 9. Emergency exit (Ctrl+Alt+X)

**Why it was needed**
If you suddenly need Yok-AI gone, closed, with no trace of your keys and settings, there's no time to find the close button.

**What it does**
Closes Yok-AI at once and **deletes your saved settings and API keys** (`settings.dat`), even while live transcription is running.

**How to use it**
- Press `Ctrl+Alt+X`.
- If you have screenshots attached and waiting to be sent, the first press **clears those screenshots**; press `Ctrl+Alt+X` again to exit.

**Good to know**
- Next time you start Yok-AI, the Settings screen opens again and you'll need to re-enter your provider and keys. (Claude Code users don't need a key.)
- To close Yok-AI normally, **without** losing your settings, use the **×** button.

## 10. Only one copy at a time

**Why it was needed**
If Yok-AI was started twice, both copies listened to the keyboard and fought over the same shortcuts. This could make the keyboard seem stuck and stop typing anywhere.

**What it does**
If Yok-AI is already running and you start it again, the second copy shows *"Yok-AI is already running. Press Ctrl+Alt+Y to show it..."* and closes itself.

**How to use it**
Nothing to do. If you see that message, press `Ctrl+Alt+Y` to find the copy that's already open.

## 11. Screenshot mode (--screenshot-mode)

**Why it was needed**
Because Yok-AI hides from screen capture, you can't take a screenshot of it, record a demo, or show it to someone in a screen share, even when you want to.

**What it does**
Starting Yok-AI with `--screenshot-mode` turns the hiding off **for that run only**. The window (and its tooltips) then appear in screenshots, recordings and screen shares. Everything else works the same.

**How to use it**
Make a second desktop shortcut whose **Target** ends with ` --screenshot-mode`, or run:

```powershell
.\YokAI.exe --screenshot-mode
```

Step-by-step instructions are in the [Setup Guide, Part 7](SETUP-GUIDE.md#part-7-show-the-window-during-screen-sharing).

**Good to know**
Close Yok-AI and start it normally to be hidden again. It can't be switched while running.

---

# Part B: AI chat

## 12. Bring your own AI

**Why it was needed**
Yok-AI has no server and no account of its own. Instead of paying for or trusting a Yok-AI service, you use an AI you already have, or a free one on your own PC.

**What it does**
Sends your questions (and screenshots) to the AI you choose, and shows its answer:

| Provider | What you need |
|---|---|
| **Automatic** (default) | Uses Claude Code if it's installed; otherwise uses your API key |
| **Claude Code** | Claude Code installed and signed in on your PC. No key in Yok-AI. |
| **Claude API** | An Anthropic API key (`sk-ant-...`) |
| **OpenAI** | An OpenAI API key |
| **Groq** | A Groq API key (free tier available) |
| **OpenRouter** | An OpenRouter key (some models free) |
| **Ollama** | Ollama running on your PC (free, offline) |
| **Custom** | Any OpenAI-compatible server (LM Studio, vLLM...) and its address |

**How to use it**
Open Settings (the gear at the top, or the AI name at the bottom right), pick a provider, add a key if needed, and click **Save and start**. Full steps: [Setup Guide, Part 4](SETUP-GUIDE.md#part-4-connect-yok-ai-to-claude-code).

**Good to know**
- With Claude Code, screenshots are written to a temporary folder for the request and deleted right after.
- Settings shows whether Claude Code is signed in. If it isn't, or the sign-in expired, a **Sign in to Claude** button (in Settings, and in the chat when a question fails) opens your browser to sign in; Yok-AI notices when you're done. Your browser is visible in screen shares, so sign in before the meeting.
- For screenshot questions the model must understand images. Claude models do; some free text-only models don't.

## 13. Chat with formatted answers

<img src="screenshots/chat.png" width="380" alt="A sales question and a formatted answer in the chat" />

**Why it was needed**
During a call you need answers you can read at a glance, not walls of text.

**What it does**
- You type a question; the AI answers in the chat.
- Yok-AI tells the AI to lead with the answer and keep it short.
- Headings, bullet lists, **bold text** and code blocks are shown formatted.

**How to use it**
Type in the message box at the bottom and press **Enter** (or click ➤). **Ctrl+Enter** adds a new line.

## 14. Screenshot questions (Ctrl+Alt+C)

<img src="screenshots/screenshot-question.png" width="380" alt="An answer about a screenshot of a proposal" />

**Why it was needed**
Often the question is *on your screen*: a slide, a code snippet, an error, a form. Retyping it is slow.

**What it does**
Takes a picture of your screen (Yok-AI hides itself for that moment, so it isn't in the picture) and attaches it to your next question. You can attach **up to 3 screenshots** and send them together. Small thumbnails show what's attached.

**How to use it**
1. Press `Ctrl+Alt+C` (or click the camera button next to the message box).
2. Press it again for a second or third screenshot if you need them.
3. Type your question, for example *"What does this error mean?"*, and press **Enter**.
4. To remove a screenshot before sending, use the × on its thumbnail, or the large × to clear all.

**Auto-send**
Click **Auto-send** at the top to turn it on (it turns purple). Then every screenshot goes to the AI as soon as you take it, no Send needed. Anything you typed in the message box beforehand is sent with it, so you can type *"Summarize this slide"* first and then press `Ctrl+Alt+C`. With nothing typed, your saved screenshot prompt (**Prompts**) is used, or a built-in "answer what's on the screen" instruction. Auto-send is **off by default** and your choice is remembered between runs.

**Good to know**
After 3 screenshots, Yok-AI asks you to send or clear them before taking more.

## 15. Reply to a specific answer

**Why it was needed**
In a long chat, a follow-up like "explain more" is ambiguous: more about *which* answer?

**What it does**
Ties your next question to one particular answer, so the AI knows exactly what you're following up on. A bar above the message box shows *"Replying to: ..."*.

**How to use it**
1. Click **Reply** under an answer.
2. Type your follow-up and send. The AI gets the whole answer you're replying to, even when Memory is off.
3. To cancel, click × on the "Replying to" bar.

## 16. Pin an answer / focus mode

**Why it was needed**
When one answer matters (for example the plan for the rest of the meeting), you don't want it to scroll away as new messages arrive.

**What it does**
Focus mode shows just that answer and its follow-ups, hiding the rest of the chat.

**How to use it**
1. Click **Focus** under an answer.
2. Click **Focus** again, or press **Esc**, to see the full chat again.

## 17. Chat memory

**Why it was needed**
Sometimes you want a conversation ("now make it shorter"), and sometimes every question should start fresh so earlier topics don't confuse the answer.

**What it does**
- **On** (**Memory** is purple): the AI gets the earlier conversation with each question, so it remembers context. To keep answers fast, it gets the last 20 messages at most (about 12,000 characters), and not the automatic [AI notes](#19-ai-notes) from the transcript.
- **Off** (default): each question is answered on its own.

**How to use it**
Click **Memory** at the top to switch. Hover over it to see whether it's on or off.

---

# Part C: Live meeting transcription

## 18. Live transcription

<img src="screenshots/transcription.png" width="380" alt="Live transcript of a client call" />

**Why it was needed**
In a fast meeting it's easy to miss what someone said, and impossible to take notes while talking. A written transcript lets you look back, and lets the AI help with what's being said.

**What it does**
- Listens to your **computer's sound**, the same audio you hear from the other people in the call, and writes it down as they speak. No virtual cable or extra software is needed.
- Grey text updates while someone is speaking; when they finish a sentence it becomes a final line with a time stamp. This also happens when the call goes completely quiet afterwards.
- It notices when someone starts or stops speaking, adjusts to background noise, and starts a new line when the speaker seems to change.
- A word count shows how much has been transcribed.

**Two speech engines:**

| Engine | Cost | Notes |
|---|---|---|
| **Windows speech** (default) | Free | Offline: the audio never leaves your PC. Needs an English speech pack in Windows. |
| **Azure Speech** | Your own Azure key (free tier: 5 audio hours a month) | More accurate. Audio goes to your Azure account. |

**How to use it**
1. Make sure Windows has an English speech pack (**Settings → Time & language → Speech**), or add an Azure key in Yok-AI's Settings.
2. In the **Live Meeting Transcription** block, click the **🎤 toggle**.
3. Join your call or play a video. Text appears as people speak.
4. Click the toggle again to stop.

**Good to know**
It hears what comes out of your speakers or headphones, that is, the *other* people. Get consent where the law requires it before you transcribe a call.

## 19. AI notes

<img src="screenshots/insights.png" width="380" alt="AI notes with action items and questions to ask the client" />

**Why it was needed**
Reading a full transcript during a call is too slow. You need the important parts pulled out for you.

**What it does**
About every 3 seconds, when there are new sentences, Yok-AI sends them to your AI and shows short notes in the chat: **key points**, **open questions** and **suggested actions**. Windows speech writes no punctuation, so with it each spoken phrase (ended by a pause) counts as a sentence.

**How to use it**
It runs automatically while transcription is on. Use [Meeting context](#24-default-prompts) to tell the AI what kind of notes you want.

## 20. Ask the AI about any part of the transcript

**Why it was needed**
Sometimes one sentence matters: a question you were asked, a number, a requirement. You want help with *that*, right now.

**What it does**
Sends the part of the transcript you choose to the AI, using your "selected text" instruction from [Meeting context](#24-default-prompts).

**How to use it**
- **Select** some text in the transcript with the mouse; after a short pause Yok-AI puts it, with your instruction, in the message box. Edit it if you like, then send.
- Or select the text and press **Enter** in the transcript to send it right away. (Other keys, such as Ctrl+C to copy, work normally there.)

## 21. Meeting recording

**Why it was needed**
Transcripts aren't perfect. Having the audio means you can listen again to anything that matters.

**What it does**
While transcription is on, Yok-AI also saves the meeting audio as a WAV file on your PC.

**How to use it**
It happens automatically. To find the files, press **Win+R**, paste `%LOCALAPPDATA%\YokAI\Recordings` and press **Enter**.

## 22. Export the session

**Why it was needed**
After the meeting you may want to keep the transcript and the AI's answers, to write a summary, send notes or look back later.

**What it does**
Saves the session (transcript, chat and statistics) to a text file wherever you choose.

**How to use it**
Click the download button (↓) in the transcript block, choose a folder and a name, and click **Save**.

## 23. Show / hide the transcript block

**Why it was needed**
The transcript block takes up a lot of the window. When you only need the chat, it's in the way.

**What it does**
Hides or shows the whole Live Meeting Transcription block, giving the chat more room. If transcription is running, it **keeps running** in the background while hidden, including recording and AI notes. Yok-AI remembers your choice.

**How to use it**
Click **Transcript** at the top. It's purple while the block is shown, grey while hidden.

---

# Part D: Meeting context

## 24. Default prompts

<img src="screenshots/context.png" width="380" alt="The Prompts panel filled in for a sales call" />

**Why it was needed**
The same question needs different answers in different meetings. "What should I say?" means something else in a first sales call than in a project update with a long-time client. Without context the AI has to guess.

**What it does**
Lets you set three standing instructions that are added automatically:

| Instruction | Used for |
|---|---|
| **Transcribed messages** | The AI notes on what people say ([19](#19-ai-notes)) |
| **Screenshots** | Pre-filled into the message box when you take a screenshot ([14](#14-screenshot-questions-ctrlaltc)) |
| **Selected text** | Questions about transcript text you select ([20](#20-ask-the-ai-about-any-part-of-the-transcript)) |

Example: *"I run a web design agency and this is a discovery call with a new client. Point out their requirements, budget and deadline, and suggest short follow-up questions I can ask."*

**How to use it**
1. Click **Prompts** at the top.
2. Fill in the instructions you want.
3. Click **Save prompts**. A **"Custom prompts"** badge appears at the top.

**Good to know**
- Yok-AI **remembers** your instructions: they're saved (encrypted, on your PC only) and used every time it starts, and the **"Custom prompts"** badge shows when your own instructions are in use.
- To change them for a different kind of meeting, open **Prompts** again, edit, and click **Save prompts**.
- If you leave the transcript or selected-text instruction empty, Yok-AI uses its built-in instruction, so the AI always knows what to do.
- Emergency exit (`Ctrl+Alt+X`) deletes them along with your other settings.

---

# Part E: Settings and privacy

## 25. Settings screen

<img src="screenshots/settings.png" width="380" alt="The Settings screen" />

**Why it was needed**
Everyone uses a different AI and has different keys, so Yok-AI needs one place to set them up.

**What it does**
Lets you choose:
- **AI provider**, with a hint for each one about what you need and where to get it.
- **API key** (when the provider needs one).
- **Model** (leave empty for the default).
- **Server address** (for Custom and Ollama).
- **Azure Speech key and region** (optional; empty means free Windows speech).

**How to use it**
It opens by itself on first start. Later, click the gear at the top, or the **AI name** at the bottom right of the window. Change what you need and click **Save and start**.

## 26. Your data stays on your PC

**Why it was needed**
An assistant that sits in your meetings sees sensitive things. You should know exactly where your data goes.

**What it does**
- **No Yok-AI server, account, analytics or telemetry.** Yok-AI talks only to the AI (and, if you added a key, the Azure Speech service) that *you* chose.
- Your keys, settings and meeting-context prompts are stored in `%LOCALAPPDATA%\YokAI\settings.dat`, **encrypted with Windows DPAPI**: only your Windows account on this PC can read them.
- Recordings and the error log stay in `%LOCALAPPDATA%\YokAI`.
- Free Windows transcription runs entirely on your PC.

**How to use it**
Nothing to do. To wipe your settings and keys, use [Emergency exit](#9-emergency-exit-ctrlaltx).

---

## Use it responsibly

Yok-AI keeps your own notes private; it is not a way around the rules of a meeting or workplace. Respect those rules and the people you talk to, and get consent where the law requires it before you record or transcribe a call. You are responsible for how you use Yok-AI.
