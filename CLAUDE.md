# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Yok-AI is a single-window WPF desktop app (.NET Framework 4.7.2, C# 7.3) that sits over a meeting, transcribes system audio, and answers questions with an AI the user brings themselves (their own Claude Code install, an API key, or a local model). It hides itself from screen capture, Alt+Tab and the taskbar. Windows only.

## Build and run

There is no test project and no linter; verification means building and running the app. Use a Developer PowerShell (where `msbuild` is on PATH):

```powershell
msbuild StealthAssistWPF.sln -t:Restore -p:RestorePackagesConfig=true
msbuild StealthAssistWPF.sln -p:Configuration=Debug
.\StealthAssistWPF\bin\Debug\YokAI.exe --screenshot-mode
```

- Release: `-p:Configuration=Release`, output `StealthAssistWPF\bin\Release\YokAI.exe`.
- `--screenshot-mode` turns capture hiding off for that run, so the window shows up in your own screenshots and recordings. Use it when testing.
- Manual checks expected before a PR (from the PR template): chat answers with at least one provider, a screenshot question, transcription on/off, and the window still hidden from capture when run *without* `--screenshot-mode`.

## Project layout quirks

- **Old-style (non-SDK) `.csproj` with `packages.config`.** New `.cs` files must be added to `StealthAssistWPF.csproj` by hand as `<Compile Include="..."/>`, and NuGet references are `HintPath`s into `..\packages\`.
- Folder/solution/namespace are still `StealthAssistWPF` (the original name), while the assembly and `RootNamespace` are `YokAI`. Keep code in the `StealthAssistWPF` / `StealthAssistWPF.Services` namespaces.
- **Costura.Fody** embeds all managed dependencies into `YokAI.exe` (see `FodyWeavers.xml`). Any new library must work when bundled this way. The Azure Speech native DLLs and the `x86` folder are not embeddable and must ship next to the exe; the release is a zip for that reason.
- C# language version is 7.3 in the x64 configurations: no nullable reference types, records, switch expressions, or `using` declarations.

## Architecture

Almost all behavior lives in `MainWindow.xaml.cs` (~5000 lines), organized by `#region`: Anti-Detection, Real-time Transcription, Stealth Features, Keystroke & Cursor Hiding, Screen Capture, Voice Capture, Context Management, Message Display. The settings/login screen, shortcuts panel and default-prompts panel are overlays inside `MainWindow.xaml`, not separate windows. Shared styles are in `App.xaml`. `App.xaml.cs` only wires global exception handlers that append to `%LOCALAPPDATA%\YokAI\error.log`.

**AI requests** (`Services/AiClient.cs`): one entry point, `AskAsync(message, imagesBase64)`, which dispatches on `EffectiveProvider`:
- `auto` resolves to Claude Code if `FindClaudeCode()` finds a `claude` binary (native installer path, npm global, or PATH); otherwise infers Anthropic vs OpenAI from the key prefix.
- Claude Code mode shells out to the user's `claude` CLI, writing screenshots as PNG files into a per-request temp folder that is deleted afterwards.
- Anthropic uses the Messages API; everything else (OpenAI, Groq, OpenRouter, Ollama, custom) goes through one OpenAI-compatible path.
- `ReadyProblem()` returns a user-facing string explaining what is missing; the UI calls it to decide whether to show the settings screen.
- Provider IDs, display names and default models are in `AiProviders` in `Services/AiSettings.cs`. Adding a provider means touching `AiProviders` (constants, `All`, `DisplayName`, `DefaultModel`, `NeedsKey`) and the dispatch in `AiClient`.

**Settings** (`Services/AiSettings.cs`): a POCO serialized to JSON and encrypted with DPAPI (CurrentUser) at `%LOCALAPPDATA%\YokAI\settings.dat`. Emergency exit (`Ctrl+Alt+X`) calls `AiSettings.Delete()`.

**Transcription pipeline** (in MainWindow): NAudio `WasapiLoopbackCapture` grabs system audio (the other people in the call) → resampled to 16 kHz mono PCM → fed either to Azure `SpeechRecognizer` (when an Azure key and region are set, `UseAzureSpeech`) or to `Services/WindowsSpeech.cs` (offline System.Speech/SAPI, fed through an internal blocking stream). Partial/final results update the transcript; final lines are periodically batched to the AI for "insights" (key points, questions, actions). Audio is also written to `%LOCALAPPDATA%\YokAI\Recordings\meeting_*.wav`.

**Transparency:** the window uses `AllowsTransparency="True"`, so WPF itself keeps it a layered window. Opacity is set with `Window.Opacity` (`ApplyWindowAlpha`). Never call `SetLayeredWindowAttributes` on it: that breaks WPF's layered rendering, and with `AllowsTransparency="False"` WPF strips `WS_EX_LAYERED` so neither opacity nor click-through (`WS_EX_TRANSPARENT`, `Ctrl+Alt+T`) works.

**Stealth** (`Utilities/NativeMethods.cs` + MainWindow): `WS_EX_TOOLWINDOW | WS_EX_LAYERED` for Alt+Tab hiding and transparency, `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` for capture hiding, `RegisterHotKey` for global shortcuts handled in `WndProc` (`WM_HOTKEY`), and a low-level keyboard hook (`WH_KEYBOARD_LL`) for keystroke protection. The affinity is re-applied in several places (source-initialized, loaded, after visibility/state changes); if you add code that recreates or re-shows the window, re-apply it too. Always go through the `NativeMethods.SetWindowDisplayAffinity` wrapper: it is what makes `--screenshot-mode` work, by substituting `WDA_NONE`.

## Project rules (from CONTRIBUTING.md)

- No servers, analytics or telemetry. The app may only talk to the AI/speech provider the user configured; changes that send data anywhere else are rejected.
- Keep it a single bundled exe (Costura-compatible dependencies only).
- Keep capture hiding, Alt+Tab hiding and `--screenshot-mode` working.
- User-facing text is plain: say what happened and what to do next (see the `ReadyProblem()` messages for the tone).
- Update README / `docs/FEATURES.md` / `CHANGELOG.md` when behavior changes.
