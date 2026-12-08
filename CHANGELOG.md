# Changelog

## 1.0.0 (first public release, not yet published)

- Bring your own AI: your own Claude Code (found automatically), Claude API, OpenAI, Groq, OpenRouter, Ollama or any OpenAI-compatible server.
- Sign in to Claude from inside Yok-AI: when Claude Code isn't signed in or its sign-in expired, a **Sign in to Claude** button (in the chat and in Settings) opens your browser, and Yok-AI notices when you're done. No terminal needed. Settings also shows whether Claude Code is signed in.
- Free, offline live transcription with the Windows speech recognizer; Azure Speech optional with your own key.
- Keys stored only on your PC, encrypted with Windows DPAPI. No server, account or telemetry.
- `--screenshot-mode` start option for documentation and testing.
- Show / hide shortcut is now `Ctrl+Alt+Y` (was `Ctrl+Alt+Space`, which the Claude desktop app also uses).
- Removed the `Ctrl+Alt+M` and `Ctrl+Alt+F` shortcuts: they did nothing and blocked other apps from using those keys. For several screenshots, press `Ctrl+Alt+C` up to 3 times, then Enter.
- New opacity slider in the bottom bar (20-100%, remembered) to see the window behind Yok-AI.
- The pointer no longer gives Yok-AI away in screen shares: it stays a plain arrow over the window, and the new click-through mode (`Ctrl+Alt+T` or 🖱) passes the mouse to the window behind so the pointer matches it exactly.
- New ⌨ on-screen keyboard: click keys with the mouse to type into the message box. Because no real key is pressed, no keylogger can read it — even one that started after Yok-AI, or one that reads the keyboard directly. Use it for passwords and other secrets. Toggle with the ⌨ button (remembered between runs).
- New 📝 button at the top to show or hide the Live Meeting Transcription block (remembered between runs).
- Fixed: tooltips, dropdowns and menus showed up in screen shares and screenshots; they are now hidden like the main window.
- Fixed: the keyboard could stop typing everywhere. Keystroke protection now only captures plain typing while Yok-AI's visible message box really has focus; shortcuts, Alt+Tab, Win and Esc always pass through. Hiding with `Ctrl+Alt+Y` hands the keyboard back to the app underneath.
- Keystroke protection now types with your own keyboard layout: Caps Lock, every symbol, and other languages (for example Urdu) come out exactly as without protection.
- Fixed: with keystroke protection on, or using the on-screen keyboard, Backspace/Delete removed only one character even when text was selected. Selected text is now deleted (or replaced when you type over it), and Shift+arrow selection works.
- Fixed: if another app owns `Ctrl+Alt+T`, click-through could be turned on with 🖱 but never off. Yok-AI now catches `Ctrl+Alt+T` itself while click-through is on.
- Fixed: with keystroke protection on, accents from dead keys (US-International, French, German...) were lost; they now combine like normal (' then e gives é).
- Fixed: a delayed opacity save could write the settings back after an emergency exit had deleted them.
- Fixed: emergency exit (`Ctrl+Alt+X`) didn't delete the settings while live transcription was running.
- Hiding with `Ctrl+Alt+Y` now gives the keyboard back to the app you were using just before, not just the next window in line (which could be a picture-in-picture video).
- Turning click-through off with `Ctrl+Alt+T` now brings Yok-AI to the front with the cursor in the message box, so you can type right away.
- On-screen keyboard: with Shift on, number and symbol keys show what they'll type too (`2` becomes `@`).
- Meeting-context prompts (📋) are now saved (encrypted with the other settings) and used every time Yok-AI starts. Empty transcript/selection prompts fall back to the built-in ones.
- Fixed: opening 📋 left the transcript prompt box empty, so saving it (even after changing only another prompt) blanked the instruction used for AI notes.
- New ⚡ auto-send toggle at the top: when on, a screenshot (📷 or `Ctrl+Alt+C`) is sent to the AI right away, together with anything typed in the message box. Off by default, remembered between runs.
- Faster answers with Claude Code: Yok-AI no longer starts your Claude Code MCP servers (Slack, Jira...) for every question, and asks for quick (low-effort) answers. In testing this cut a simple reply from about 16s to under 8s.
- Fixed: "Thinking..." stayed on screen forever when the AI sent back an empty answer to a screenshot. Yok-AI now says the answer was empty.
- Errors now say what really went wrong (for example a Claude Code sign-in problem or a timeout) instead of always "Please check your internet connection." If an older Claude Code doesn't know the new speed options, Yok-AI asks again without them. If a question fails, it goes back into the message box so you don't have to retype it.
- Fixed: with several questions running at once, an answer could remove another question's "Thinking..." bubble.
- Fixed: the saved screenshot prompt was sent to the AI twice.
- Fixed: replying to an answer (↩) didn't tell the AI which answer you meant.
- Only one copy of Yok-AI can run at a time; starting a second one shows a short message instead.
- Fixed: duplicate shortcut warning at start, Settings × closing the app, shortcut list showing the wrong keys.
