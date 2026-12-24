using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using StealthAssistWPF.Services;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using NAudio.Wave;
using Newtonsoft.Json;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Diagnostics;
using Microsoft.Win32;
using System.Windows.Media.Effects;
using System.Net;
using System.Security.Authentication;
using NAudio.MediaFoundation;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows.Media;

// Add this directive at the top:
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Orientation = System.Windows.Controls.Orientation;
using MediaColor = System.Windows.Media.Color;
using MediaFontFamily = System.Windows.Media.FontFamily;
using DrawingSize = System.Drawing.Size;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingGraphics = System.Drawing.Graphics;
using System.Linq;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;

namespace StealthAssistWPF
{
    // Add this new class outside the MainWindow class (at namespace level)
    public class ChatMessage
    {
        public DateTime Timestamp { get; set; }
        public string MessageType { get; set; } // "User", "AI"
        public string Content { get; set; }
        public List<string> Images { get; set; } = new List<string>(); // NEW: Store images
        public string RequestType { get; set; } = "text"; // NEW: Track request type

        public ChatMessage(string messageType, string content)
        {
            Timestamp = DateTime.Now;
            MessageType = messageType;
            Content = content;
        }

        // NEW: Constructor for messages with images
        public ChatMessage(string messageType, string content, List<string> images, string requestType = "text")
        {
            Timestamp = DateTime.Now;
            MessageType = messageType;
            Content = content;
            Images = images ?? new List<string>();
            RequestType = requestType;
        }
    }

    public class MarkdownContent
    {
        public List<MarkdownPart> Parts { get; set; } = new List<MarkdownPart>();
    }

    public class MarkdownPart
    {
        public string Type { get; set; } // "h1", "h2", "h3", "paragraph", "code", "list", "numbered-list"
        public string Content { get; set; }
        /// <summary>For "numbered-list": the item's own number, as written in the answer.</summary>
        public string Number { get; set; }
    }

    public class ReplyContext
    {
        public string MessageId { get; set; }
        public string OriginalContent { get; set; }
        public string SenderType { get; set; }
        public DateTime Timestamp { get; set; }

        public ReplyContext(string messageId, string content, string senderType)
        {
            MessageId = messageId;
            OriginalContent = content;
            SenderType = senderType;
            Timestamp = DateTime.Now;
        }
    }

    public partial class MainWindow : Window
    {

        #region Fields

        // Real-time transcription fields
        private SpeechRecognizer speechRecognizer;
        private AudioInputStream audioInputStream;
        private PushAudioInputStream pushStream;
        private bool isRealtimeTranscriptionActive = false;
        private DispatcherTimer transcriptionTimer;
        private DateTime transcriptionStartTime;
        private int transcriptionWordCount = 0;
        private StringBuilder fullTranscriptionText = new StringBuilder();

        private Queue<byte[]> audioBuffer = new Queue<byte[]>();
        private bool isSpeechDetected = false;
        private DateTime lastSpeechTime = DateTime.MinValue;
        private const int SILENCE_TIMEOUT_MS = 1500; // Send buffer after 1.5s of silence
        private const double SPEECH_THRESHOLD = 0.01; // Adjust based on testing
        private const int MAX_BUFFER_CHUNKS = 30; // Keep ~3 seconds of audio buffered

        // Add these fields in your MainWindow class with other fields
        private List<ChatMessage> chatHistory = new List<ChatMessage>();
        private bool isChatMemoryEnabled = false;

        // The user's own AI + speech settings (stored encrypted on this PC only)
        private AiSettings aiSettings = AiSettings.Load();

        private bool isFocusModeActive = false;
        private Border focusedMessageBubble = null;
        private List<UIElement> hiddenElements = new List<UIElement>();
        private Thickness originalMainBorderMargin;
        private double originalWindowWidth;
        private double originalWindowHeight;

        // Reply functionality fields
        private bool isInReplyMode = false;
        private ReplyContext currentReplyContext = null;
        private Border replyContextBar = null;
        private string replyMessageId = "";
        private Dictionary<string, string> messageContentMap = new Dictionary<string, string>();

        // Window state
        private bool isVisible = true;
        private IntPtr _windowHandle;
        private HwndSource _hwndSource;

        private string currentSelectedText = "";

        private bool isTranscriptionUIEnabled = false;

        // Add this field
        private int remainingCredits = 0;

        // Default Prompts
        // Built-in prompts, used until the user saves their own in Meeting context (📋)
        private const string BuiltInAudioPrompt = "Analyze this meeting participant's statement for key points, concerns, questions, or decisions. Provide brief actionable insights";
        private const string BuiltInSelectionPrompt = "Analyze this selected transcription text and provide insights";

        private string defaultScreenshotPrompt = "";
        private string defaultAudioPrompt = BuiltInAudioPrompt;
        private string defaultSelectionPrompt = BuiltInSelectionPrompt;

        // Cursor handling
        private bool isHidingCursor = false;


        // Audio capture components
        private WasapiLoopbackCapture audioCapture;

        // Multiple screenshot support
        private List<string> screenshotBuffer = new List<string>();
        private bool isCapturingMultiple = false;
        private int maxScreenshots = 3;
        private string screenshotSummaryText = "";

        private bool isInitializing = true; // Add this with your other fields

        // UI Mode Tracking
        private bool isScreenshotModeActive = false;
        private bool isMinimized = false;
        private bool isShortcutsPanelVisible = false;

        // Session timer
        private DispatcherTimer sessionTimer;

        private bool isLoggedIn = false;

        // Billed time tracking fields
        private DateTime billedTimeSessionStart = DateTime.MinValue;
        private TimeSpan totalBilledTime = TimeSpan.Zero;
        private bool isBillingActive = false;
        private readonly object billingLock = new object();

        // Stealth mode fields
        private Image customCursorImage;
        private System.Collections.Generic.HashSet<Key> allowedKeys = new System.Collections.Generic.HashSet<Key>
        {
            Key.LeftCtrl, Key.RightCtrl,
            Key.LeftAlt, Key.RightAlt,
            Key.LeftShift, Key.RightShift,
            Key.Space, Key.C, Key.X, Key.V, Key.H, Key.K, Key.S
        };

        // Hybrid recording system fields
        private WaveFileWriter localRecordingWriter;
        private string currentRecordingPath;

        // Enhanced VAD with context
        private Queue<AudioChunk> recentAudioChunks = new Queue<AudioChunk>();
        private const int PRE_SPEECH_CONTEXT_MS = 1000; // 1 second before speech
        private const int POST_SPEECH_CONTEXT_MS = 500;  // 0.5 seconds after speech
        private DateTime lastVoiceActivityTime = DateTime.MinValue;
        private bool isCurrentlyInSpeechSession = false;

        // Smart streaming control
        private Queue<AudioChunk> pendingStreamBuffer = new Queue<AudioChunk>();
        private bool isStreamingToAzure = false;
        private DateTime streamSessionStart = DateTime.MinValue;
        private const int MAX_SILENCE_GAP_MS = 2000; // 2 seconds max gap before ending session
        private const int MIN_SPEECH_DURATION_MS = 300; // Minimum 300ms speech to start streaming

        // Adaptive VAD with learning
        private MovingAverage noiseFloorTracker = new MovingAverage(50); // 50 sample moving average
        private MovingAverage speechLevelTracker = new MovingAverage(20); // 20 sample moving average
        private double adaptiveThreshold = 0.01;
        private const double ADAPTATION_RATE = 0.1;

        private Queue<AudioSegment> recentAudioSegments = new Queue<AudioSegment>();
        private bool isInSilencePeriod = false;
        private DateTime silenceStartTime = DateTime.MinValue;
        private StringBuilder currentOtherSpeakerBuffer = new StringBuilder();
        // currentOtherSpeakerBuffer and the speaker flags are written on the UI thread (recognized text)
        // and on the audio capture thread (silence detection), so both sides take this lock.
        private readonly object speakerLock = new object();
        // 1 while a meeting-insight request is running, so the 3-second timer doesn't start another one
        private int insightRequestRunning = 0;
        private const int SILENCE_THRESHOLD_MS = 2500; // 2.5 seconds indicates user is speaking
        private const double SILENCE_AUDIO_THRESHOLD = 0.005; // Very low audio level = silence
        private DateTime lastOtherSpeakerActivity = DateTime.MinValue;
        private bool isCapturingOtherSpeaker = false;
        private int consecutiveSilenceChunks = 0;
        private const int MIN_SILENCE_CHUNKS = 15; // ~1.5 seconds of consistent silence

        // Audio processing performance
        private int processedChunksCount = 0;
        private int streamedChunksCount = 0;
        private DateTime sessionStartTime = DateTime.MinValue;

        private DispatcherTimer selectionDelayTimer;
        private string lastAutoFilledText = "";
        private bool isAutoFilled = false;

        // Sentence completion with better logic
        private StringBuilder currentTranscriptBuffer = new StringBuilder();
        private List<string> recentSentences = new List<string>();
        private const int MAX_SENTENCES_FOR_ANALYSIS = 5;
        private Timer sentenceAnalysisTimer;
        private readonly object sentenceLock = new object();

        // Keyboard protection state
        private bool isEnhancedKeyProtectionActive = false;
        private IntPtr keyboardHookId = IntPtr.Zero;
        private Utilities.NativeMethods.LowLevelKeyboardProc keyboardProc;
        private System.Collections.Generic.HashSet<Key> appHotkeys = new System.Collections.Generic.HashSet<Key>
        {
            Key.Y, Key.C, Key.X, Key.V, Key.K, Key.T, // Hotkey keys
        };

        // Install paths
        private static readonly string AppDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YokAI");
        #endregion

        public MainWindow()
        {
            // Tooltips and dropdowns are their own windows: hide them from screen capture too.
            Utilities.NativeMethods.StartHidingPopupsFromCapture();

            InitializeComponent();

            // Always show the plain arrow over Yok-AI (no hand, text I-beam or resize pointers).
            // Yok-AI is invisible in screen shares, so a pointer that changes shape over "nothing"
            // would give it away. Click-through mode (Ctrl+Alt+T) goes further: see ToggleClickThrough.
            Mouse.OverrideCursor = Cursors.Arrow;
            //NAudio.MediaFoundation.MediaFoundationApi.Startup();
            MediaFoundationApi.Startup();

            // Set up event handlers for window initialization
            this.SourceInitialized += MainWindow_SourceInitialized;

            InitializeAntiDetection();

            // Set initial UI states
            ShortcutsPanel.Visibility = Visibility.Collapsed;
            NormalInputGrid.Visibility = Visibility.Visible;
            ScreenshotModeGrid.Visibility = Visibility.Collapsed;

            // Welcome message is already added in XAML as a system bubble
            // No need to add it again here

            UpdateTranscriptionToggleUI();

            // Initialize audio capture
            InitializeAudioCapture();

            InitializeTextSelectionFeature();

            isInitializing = false;
        }
        // Add these methods to your MainWindow class

        // Startup: open the app directly if an AI is ready, otherwise show Settings.
        private void CheckPreviousLogin()
        {
            if (new AiClient(aiSettings).ReadyProblem() == null)
            {
                HideLoginScreen();
                CheckClaudeSignInAtStartup();
            }
            else
            {
                ShowLoginScreen();
            }
        }

        #region Claude sign-in (through the user's own Claude Code)

        private const string SignInToolTip = "Opens your browser to sign in. Best done before your meeting.";
        private const string ClaudeCodeDownloadUrl = "https://claude.com/claude-code";
        private bool isSigningInToClaude = false;
        private int claudeStatusRequest = 0; // so a slow, older status check can't overwrite a newer one

        // Claude Code is installed but its sign-in may have expired: say so now, not after the first question fails.
        private async void CheckClaudeSignInAtStartup()
        {
            if (new AiClient(aiSettings).EffectiveProvider != AiProviders.ClaudeCode) return;

            ClaudeAuthStatus status = await AiClient.GetClaudeAuthStatusAsync();
            if (status != null && status.State == ClaudeAuthState.SignedOut && !isSigningInToClaude)
            {
                AddActionMessage("Claude Code is not signed in, so questions can't be answered yet.",
                                 "Sign in to Claude", SignInToolTip, () => StartClaudeSignInFlow(false));
            }
        }

        private void ClaudeSignInButton_Click(object sender, RoutedEventArgs e)
        {
            if (AiClient.FindClaudeCode() == null) OpenClaudeCodeDownload();
            else StartClaudeSignInFlow(false);
        }

        private void OpenClaudeCodeDownload()
        {
            try { Process.Start(new ProcessStartInfo(ClaudeCodeDownloadUrl) { UseShellExecute = true }); }
            catch { AddMessage("Yok-AI", "Couldn't open your browser. Go to " + ClaudeCodeDownloadUrl + " to install Claude Code."); }
        }

        /// <summary>
        /// Opens 'claude auth login' (which signs in through the browser), then checks every 2 seconds
        /// until the sign-in is done, the sign-in window is closed, or 5 minutes pass.
        /// afterFailedRequest: Claude just refused a question, so sign in again even if Claude Code thinks it
        /// is signed in (a revoked sign-in or a rejected key still looks "signed in" to 'claude auth status').
        /// </summary>
        private async void StartClaudeSignInFlow(bool afterFailedRequest)
        {
            if (isSigningInToClaude)
            {
                AddMessage("Yok-AI", "Sign-in is already open in your browser. Finish it there.");
                return;
            }
            if (AiClient.FindClaudeCode() == null)
            {
                AddActionMessage("Claude Code was not found on this PC. Install it, then come back and sign in.",
                                 "Get Claude Code", null, OpenClaudeCodeDownload);
                return;
            }

            isSigningInToClaude = true;
            UpdateClaudeSignInButton();
            Process signIn = null;
            try
            {
                ClaudeAuthStatus before = await AiClient.GetClaudeAuthStatusAsync();
                if (before == null)
                {
                    AddActionMessage("Claude Code was not found on this PC. Install it, then come back and sign in.",
                                     "Get Claude Code", null, OpenClaudeCodeDownload);
                    return;
                }

                bool wasSignedIn = before.State == ClaudeAuthState.SignedIn;
                if (wasSignedIn && !afterFailedRequest)
                {
                    AddMessage("Yok-AI", "You're already signed in to Claude" + EmailSuffix(before.Email) + ".");
                    return;
                }

                // Only a Claude Code too old for 'claude auth' gets the interactive window; a status check that
                // merely failed this time still uses 'auth login'.
                bool useLoginCommand = before.State != ClaudeAuthState.Unsupported;
                try
                {
                    signIn = AiClient.StartClaudeSignIn(useLoginCommand);
                }
                catch (Exception ex)
                {
                    AddMessage("Yok-AI", "Couldn't open the Claude sign-in: " + ex.Message);
                    return;
                }

                if (!useLoginCommand)
                {
                    AddMessage("Yok-AI", "A Claude Code window opened. Type /login there and sign in in your browser. " +
                                         "Then close that window and send your question again.");
                    return;
                }

                AddMessage("Yok-AI", wasSignedIn
                    ? "Claude refused the request even though Claude Code looks signed in. Opening your browser to sign in again; Yok-AI will notice when you're done."
                    : "Opening your browser to sign in to Claude. Finish there; Yok-AI will notice when you're done.");

                DateTime giveUpAt = DateTime.UtcNow.AddMinutes(5);
                ClaudeAuthStatus now = before;
                bool windowClosed = false;
                while (DateTime.UtcNow < giveUpAt)
                {
                    await Task.Delay(2000);
                    windowClosed = signIn == null || signIn.HasExited;
                    now = await AiClient.GetClaudeAuthStatusAsync();
                    // A new sign-in shows up in the status right away; signing in again only ends when its window closes.
                    if (windowClosed || (!wasSignedIn && now != null && now.LoggedIn)) break;
                }

                bool loginFinishedCleanly = windowClosed && signIn != null && ExitCodeOf(signIn) == 0;
                bool signedIn = now != null && now.LoggedIn && (!wasSignedIn || loginFinishedCleanly);
                // The status couldn't be read, but 'claude auth login' itself reported success.
                if (!signedIn && loginFinishedCleanly && (now == null || now.State == ClaudeAuthState.Unknown))
                    signedIn = true;

                if (signedIn)
                {
                    string email = now != null ? now.Email : null;
                    AddMessage("Yok-AI", "Signed in to Claude" + EmailSuffix(email) + ". Send your question again.");
                }
                else
                {
                    if (!windowClosed) AiClient.KillProcessTree(signIn);
                    AddActionMessage("Sign-in didn't finish. Try again when you're ready.",
                                     "Sign in to Claude", SignInToolTip, () => StartClaudeSignInFlow(afterFailedRequest));
                }
            }
            finally
            {
                signIn?.Dispose();
                isSigningInToClaude = false;
                UpdateClaudeSignInButton();
                // Only Settings shows the status; don't start another 'claude' process for a hidden screen.
                if (LoginGrid.Visibility == Visibility.Visible) RefreshClaudeSignInStatus();
            }
        }

        private static int ExitCodeOf(Process process)
        {
            try { return process.ExitCode; } catch { return -1; }
        }

        private static string EmailSuffix(string email)
        {
            return string.IsNullOrWhiteSpace(email) ? "" : " as " + email;
        }

        private void UpdateClaudeSignInButton()
        {
            if (ClaudeSignInButton == null) return;
            ClaudeSignInButton.IsEnabled = !isSigningInToClaude;
            if (isSigningInToClaude) ClaudeSignInButton.Content = "Waiting for sign-in...";
        }

        /// <summary>Settings: shows whether Claude Code is signed in, with a button to sign in or install it.</summary>
        private async void RefreshClaudeSignInStatus()
        {
            if (ClaudeSignInPanel == null) return;
            int request = ++claudeStatusRequest;

            string p = SelectedProvider();
            if (p != AiProviders.Auto && p != AiProviders.ClaudeCode)
            {
                ClaudeSignInPanel.Visibility = Visibility.Collapsed;
                return;
            }

            ClaudeSignInPanel.Visibility = Visibility.Visible;
            var secondary = (SolidColorBrush)FindResource("TextSecondaryBrush");

            if (AiClient.FindClaudeCode() == null)
            {
                ClaudeSignInStatusText.Text = "Claude Code is not installed on this PC.";
                ClaudeSignInStatusText.Foreground = secondary;
                ClaudeSignInButton.Content = "Get Claude Code";
                ClaudeSignInButton.ToolTip = "Opens " + ClaudeCodeDownloadUrl + " in your browser.";
                ClaudeSignInButton.Visibility = Visibility.Visible;
                return;
            }

            ClaudeSignInButton.ToolTip = SignInToolTip;
            if (isSigningInToClaude)
            {
                ClaudeSignInStatusText.Text = "Finish signing in in your browser...";
                ClaudeSignInStatusText.Foreground = secondary;
                ClaudeSignInButton.Visibility = Visibility.Visible;
                UpdateClaudeSignInButton();
                return;
            }

            ClaudeSignInStatusText.Text = "Checking your Claude sign-in...";
            ClaudeSignInStatusText.Foreground = secondary;
            ClaudeSignInButton.Content = "Sign in to Claude";
            ClaudeSignInButton.Visibility = Visibility.Collapsed;

            ClaudeAuthStatus status = await AiClient.GetClaudeAuthStatusAsync();
            if (request != claudeStatusRequest) return; // the provider changed meanwhile

            if (status != null && status.LoggedIn)
            {
                ClaudeSignInStatusText.Text = "✓ Signed in to Claude" + EmailSuffix(status.Email) + ".";
                ClaudeSignInStatusText.Foreground = (SolidColorBrush)FindResource("SuccessGreenBrush");
                ClaudeSignInButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                bool signedOut = status != null && status.State == ClaudeAuthState.SignedOut;
                ClaudeSignInStatusText.Text = signedOut
                    ? "Not signed in to Claude. Sign in once and Yok-AI uses your own Claude account."
                    : "Couldn't check your Claude sign-in. If answers fail, sign in again.";
                ClaudeSignInStatusText.Foreground = signedOut ? (SolidColorBrush)FindResource("WarningRedBrush") : secondary;
                ClaudeSignInButton.Visibility = Visibility.Visible;
            }
        }

        #endregion

        // Kept for the existing call sites. The app is free: there are no credits.
        private bool CheckCredits(bool showMessage = true)
        {
            string problem = new AiClient(aiSettings).ReadyProblem();
            if (problem != null)
            {
                if (showMessage) AddMessage("Yok-AI", problem);
                return false;
            }
            return true;
        }

        private void ShowLoginScreen()
        {
            PopulateSettingsForm();
            LoginGrid.Visibility = Visibility.Visible;
            isLoggedIn = false;
        }

        private void HideLoginScreen()
        {
            LoginGrid.Visibility = Visibility.Collapsed;
            isLoggedIn = true;
            UpdateCreditsDisplay();
        }

        private bool isPopulatingSettings = false;

        private void PopulateSettingsForm()
        {
            isPopulatingSettings = true;
            ProviderComboBox.Items.Clear();
            foreach (string p in AiProviders.All)
            {
                ProviderComboBox.Items.Add(new ComboBoxItem { Content = AiProviders.DisplayName(p), Tag = p });
            }
            int index = Array.IndexOf(AiProviders.All, aiSettings.Provider);
            ProviderComboBox.SelectedIndex = index < 0 ? 0 : index;

            ApiKeyBox.Password = aiSettings.ApiKey;
            ModelTextBox.Text = aiSettings.Model;
            BaseUrlTextBox.Text = aiSettings.BaseUrl;
            AzureKeyBox.Password = aiSettings.AzureSpeechKey;
            AzureRegionTextBox.Text = aiSettings.AzureSpeechRegion;
            LoginStatusText.Visibility = Visibility.Collapsed;
            isPopulatingSettings = false;
            UpdateProviderHint();
        }

        private string SelectedProvider()
        {
            return (ProviderComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? AiProviders.Auto;
        }

        private void ProviderComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!isPopulatingSettings) UpdateProviderHint();
        }

        private void UpdateProviderHint()
        {
            if (ProviderHintText == null) return;
            string p = SelectedProvider();
            bool needsKey = AiProviders.NeedsKey(p) || p == AiProviders.Auto;
            bool needsUrl = p == AiProviders.Custom || p == AiProviders.Ollama;

            ApiKeyLabel.Visibility = ApiKeyBox.Visibility = needsKey ? Visibility.Visible : Visibility.Collapsed;
            BaseUrlLabel.Visibility = BaseUrlTextBox.Visibility = needsUrl ? Visibility.Visible : Visibility.Collapsed;
            ApiKeyLabel.Text = p == AiProviders.Auto ? "API key (only used if Claude Code is not installed)" : "API key";

            string claude = AiClient.FindClaudeCode();
            string hint;
            switch (p)
            {
                case AiProviders.Auto:
                    hint = claude != null
                        ? "Claude Code found on this PC. Yok-AI will use your own Claude Code sign-in; no key needed."
                        : "Claude Code not found. Install it and sign in, or paste a Claude (sk-ant-...) or OpenAI key.";
                    break;
                case AiProviders.ClaudeCode:
                    hint = claude != null ? "Found: " + claude : "Claude Code not found. Install it from claude.com/claude-code, then sign in here.";
                    break;
                case AiProviders.Ollama:
                    hint = "Free and local. Install Ollama, run 'ollama pull llama3.2'. Leave the address empty for http://localhost:11434/v1.";
                    break;
                case AiProviders.Groq:
                    hint = "Fast and has a free tier. The default model reads text only, so screenshots need a vision model.";
                    break;
                case AiProviders.Custom:
                    hint = "Any server that speaks the OpenAI chat API, for example http://localhost:1234/v1 (LM Studio).";
                    break;
                default:
                    hint = "Default model: " + AiProviders.DefaultModel(p);
                    break;
            }
            ProviderHintText.Text = hint;
            RefreshClaudeSignInStatus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var updated = new AiSettings
            {
                Provider = SelectedProvider(),
                ApiKey = ApiKeyBox.Password.Trim(),
                Model = ModelTextBox.Text.Trim(),
                BaseUrl = BaseUrlTextBox.Text.Trim(),
                AzureSpeechKey = AzureKeyBox.Password.Trim(),
                AzureSpeechRegion = string.IsNullOrWhiteSpace(AzureRegionTextBox.Text) ? "eastus" : AzureRegionTextBox.Text.Trim(),
                ShowDebugMessages = aiSettings.ShowDebugMessages,
                ShowTranscriptPanel = aiSettings.ShowTranscriptPanel,
                ShowOnScreenKeyboard = aiSettings.ShowOnScreenKeyboard,
                AutoSendScreenshots = aiSettings.AutoSendScreenshots,
                WindowOpacity = aiSettings.WindowOpacity,
                AudioPrompt = aiSettings.AudioPrompt,
                ScreenshotPrompt = aiSettings.ScreenshotPrompt,
                SelectionPrompt = aiSettings.SelectionPrompt
            };

            string problem = new AiClient(updated).ReadyProblem();
            if (problem != null)
            {
                ShowLoginError(problem);
                return;
            }

            try
            {
                updated.Save();
            }
            catch (Exception ex)
            {
                ShowLoginError("Could not save settings: " + ex.Message);
                return;
            }

            aiSettings = updated;
            HideLoginScreen();
            AddMessage("Yok-AI", "Settings saved. Using " + AiProviders.DisplayName(new AiClient(aiSettings).EffectiveProvider) + ".");
        }

        // Settings "x": back to the chat when an AI is already set up; on a first run with nothing set up, quit.
        private void CloseSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            if (new AiClient(aiSettings).ReadyProblem() == null) HideLoginScreen();
            else Close();
        }

        private void CreditsLabel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            ShowLoginScreen();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowLoginScreen();
        }

        private enum CaptureHiding { Hidden, BlackBox, Failed, ScreenshotMode }

        /// <summary>
        /// Excludes the window from screen capture and updates the title-bar badge and welcome card
        /// with what really happened. Every place that (re)applies the affinity goes through here,
        /// so a later failure turns the badge red too.
        /// </summary>
        private void ApplyCaptureHiding()
        {
            if (_windowHandle == IntPtr.Zero) return;

            bool accepted = Utilities.NativeMethods.SetWindowDisplayAffinity(_windowHandle, Utilities.NativeMethods.WDA_EXCLUDEFROMCAPTURE);
            if (!accepted) // one retry if Windows refuses
            {
                accepted = Utilities.NativeMethods.SetWindowDisplayAffinity(_windowHandle, Utilities.NativeMethods.WDA_EXCLUDEFROMCAPTURE);
            }

            CaptureHiding state;
            if (Utilities.NativeMethods.ScreenshotMode) state = CaptureHiding.ScreenshotMode;
            else if (!accepted) state = CaptureHiding.Failed;
            else if (!Utilities.NativeMethods.CaptureExclusionSupported) state = CaptureHiding.BlackBox;
            else state = CaptureHiding.Hidden;

            try
            {
                if (Dispatcher.CheckAccess()) ShowCaptureHidingState(state);
                else Dispatcher.InvokeAsync(() => ShowCaptureHidingState(state));
            }
            catch
            {
                // The badge is only information: never let it break hiding the window
            }
        }

        /// <summary>
        /// The title-bar badge and the welcome card's promise. Green "Hidden" only when Windows really
        /// hides the window; amber "Visible" with --screenshot-mode; amber "Black box" on Windows 10
        /// before version 2004 (shares show a black rectangle); red "Not hidden" when Windows refused.
        /// </summary>
        private void ShowCaptureHidingState(CaptureHiding state)
        {
            const string intro = "Ask anything below, or let Yok-AI look at your screen. ";
            switch (state)
            {
                case CaptureHiding.ScreenshotMode:
                    SetCaptureBadge("Visible", "WarningAmberBrush", 0xF5, 0xB5, 0x44,
                        "Started with --screenshot-mode: this window shows up in screenshots and screen sharing.");
                    WelcomePrivacyText.Text = intro + "Started with --screenshot-mode, so this window shows up in screen shares.";
                    break;
                case CaptureHiding.Hidden:
                    SetCaptureBadge("Hidden", "SuccessGreenBrush", 0x3D, 0xD6, 0x8C,
                        "Hidden from screen sharing, recordings, Alt+Tab and the taskbar. Only you can see it.");
                    WelcomePrivacyText.Text = intro + "People in your call can't see this window.";
                    break;
                case CaptureHiding.BlackBox:
                    SetCaptureBadge("Black box", "WarningAmberBrush", 0xF5, 0xB5, 0x44,
                        "This version of Windows can't fully hide windows: screen shares show a black box where Yok-AI is. Update to Windows 10 version 2004 or later to hide it completely.");
                    WelcomePrivacyText.Text = intro + "Careful: on this version of Windows, people in your call see a black box where Yok-AI is. Update to Windows 10 version 2004 or later to hide it completely.";
                    break;
                default:
                    SetCaptureBadge("Not hidden", "WarningRedBrush", 0xF0, 0x56, 0x5A,
                        "Windows didn't allow hiding this window from capture, so it shows up in screen shares. Restart Yok-AI; if it stays red, don't share the screen it's on.");
                    WelcomePrivacyText.Text = intro + "Careful: Windows didn't allow hiding Yok-AI, so it shows up if you share your screen. Restart Yok-AI to try again.";
                    break;
            }
        }

        private void SetCaptureBadge(string text, string brushKey, byte r, byte g, byte b, string toolTip)
        {
            var brush = (SolidColorBrush)FindResource(brushKey);
            StealthStatusText.Text = text;
            StealthStatusText.Foreground = brush;
            StealthStatusDot.Fill = brush;
            StealthStatusPill.Background = new SolidColorBrush(Color.FromArgb(0x1A, r, g, b));
            StealthStatusPill.ToolTip = toolTip;
        }

        private void ShowLoginError(string message)
        {
            Dispatcher.Invoke(() => {
                LoginStatusText.Text = message;
                LoginStatusText.Foreground = new SolidColorBrush(Colors.IndianRed);
                LoginStatusText.Visibility = Visibility.Visible;
            });
        }

        private void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            try
            {
                // Get the window handle as early as possible
                _windowHandle = new WindowInteropHelper(this).Handle;
                _hwndSource = HwndSource.FromHwnd(_windowHandle);
                _hwndSource?.AddHook(new HwndSourceHook(WndProc));

                // Apply window stealth styles first
                int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
                exStyle |= Utilities.NativeMethods.WS_EX_LAYERED | Utilities.NativeMethods.WS_EX_TOOLWINDOW;
                Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);

                // Apply the user's opacity (slider in the status bar)
                ApplyWindowAlpha();

                // Now apply the display affinity to hide from screen capture
                ApplyCaptureHiding();

                // Apply other stealth techniques
                InitializeAntiDetection();
            }
            catch
            {
                // Silent fail - we'll try again in the Window_Loaded event
            }
        }

        #region Window Events

        #region Anti-Detection

        // Call this method from your constructor after InitializeComponent()
        private void InitializeAntiDetection()
        {
            // Apply all anti-detection techniques
            ImplementProcessProtection();
            ApplyWindowCloaking();
        }

        private void ImplementProcessProtection()
        {
            try
            {
                // Get current process
                Process currentProcess = Process.GetCurrentProcess();

                // Change priority to make it less visible in task manager sorts
                currentProcess.PriorityClass = ProcessPriorityClass.BelowNormal;

                // You could potentially rename the process in memory
                // This is complex and usually requires native code injection
            }
            catch
            {
                // Silent fail
            }
        }

        private void ApplyWindowCloaking()
        {
            try
            {
                // Hide window from standard window enumeration
                int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
                exStyle |= Utilities.NativeMethods.WS_EX_TOOLWINDOW; // Hides from ALT+TAB
                exStyle |= Utilities.NativeMethods.WS_EX_LAYERED;    // Enables transparency
                Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);

                // Exclude from screen capture
                ApplyCaptureHiding();
            }
            catch
            {
                // Silent fail
            }
        }

        private void ApplyAdditionalStealth()
        {
            try
            {
                // Apply more aggressive anti-detection techniques

                // Change window title again
                this.Title = "Yok-AI";

                // Further reduce visibility
                this.ShowInTaskbar = false;
                this.WindowStyle = WindowStyle.None;

                // Automatically activate enhanced keyboard protection
                if (!isEnhancedKeyProtectionActive)
                {
                    ToggleKeyProtection();
                }
            }
            catch
            {
                // Silent fail
            }
        }

        #endregion
       
        // Toggle the context panel visibility
        private void ContextButton_Click(object sender, RoutedEventArgs e)
        {
            // If shortcuts panel is visible, hide it
            if (ShortcutsPanel.Visibility == Visibility.Visible)
                ShortcutsPanel.Visibility = Visibility.Collapsed;

            // Toggle context panel
            SetPromptsPanelOpen(MeetingContextPanel.Visibility != Visibility.Visible);

            // If showing the panel, populate text boxes with current default prompts
            if (MeetingContextPanel.Visibility == Visibility.Visible)
            {
                // Show the prompts currently in use (all three, so saving never blanks one by accident)
                AudioPromptTextBox.Text = defaultAudioPrompt;
                ScreenshotPromptTextBox.Text = defaultScreenshotPrompt;
                SelectionPromptTextBox.Text = defaultSelectionPrompt;

                // Enable save button
                SaveContextButton.IsEnabled = true;
            }
        }
        
        // Cancel and close the panel
        private void CancelContextButton_Click(object sender, RoutedEventArgs e)
        {
            SetPromptsPanelOpen(false);
        }

        /// <summary>Shows or hides the Prompts panel, and colors the Prompts button purple while it's open, like the other buttons.</summary>
        private void SetPromptsPanelOpen(bool open)
        {
            MeetingContextPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            ContextButton.Foreground = (SolidColorBrush)FindResource(open ? "AccentBlueBrush" : "TextSecondaryBrush");
        }

        private void SaveContextButton_Click(object sender, RoutedEventArgs e)
        {
            // Get prompt values from text boxes
            aiSettings.AudioPrompt = AudioPromptTextBox.Text.Trim();
            aiSettings.ScreenshotPrompt = ScreenshotPromptTextBox.Text.Trim();
            aiSettings.SelectionPrompt = SelectionPromptTextBox.Text.Trim();
            ApplySavedPrompts();

            // Keep them for next time (encrypted on this PC, like the rest of the settings)
            bool saved = true;
            try { aiSettings.Save(); }
            catch { saved = false; }

            AddMessage("Yok-AI", saved
                ? "Default prompts saved. Yok-AI will use them every time it starts."
                : "Default prompts are set for now, but could not be saved to disk, so they'll reset when Yok-AI restarts.");

            // Close the panel
            SetPromptsPanelOpen(false);
        }

        /// <summary>
        /// Uses the meeting-context prompts saved in settings. An empty transcript or selection prompt
        /// falls back to the built-in one, so the AI always gets an instruction; the screenshot prompt
        /// may be empty (it only pre-fills the message box).
        /// </summary>
        private void ApplySavedPrompts()
        {
            if (aiSettings.AudioPrompt != null)
                defaultAudioPrompt = string.IsNullOrWhiteSpace(aiSettings.AudioPrompt) ? BuiltInAudioPrompt : aiSettings.AudioPrompt;
            if (aiSettings.SelectionPrompt != null)
                defaultSelectionPrompt = string.IsNullOrWhiteSpace(aiSettings.SelectionPrompt) ? BuiltInSelectionPrompt : aiSettings.SelectionPrompt;
            if (aiSettings.ScreenshotPrompt != null)
                defaultScreenshotPrompt = aiSettings.ScreenshotPrompt;

            ContextActiveIndicator.Visibility = aiSettings.HasSavedPrompts ? Visibility.Visible : Visibility.Collapsed;
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            isShortcutsPanelVisible = !isShortcutsPanelVisible;
            ShortcutsPanel.Visibility = isShortcutsPanelVisible ? Visibility.Visible : Visibility.Collapsed;
        }


        private async void ScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            await CaptureScreenWithThumbnail();
        }

        // True while a screenshot is being taken. A second Ctrl+Alt+C in that time saved the already
        // shrunk 1x1 size as "the size to restore", which left Yok-AI as an invisible 1x1 window.
        private bool isTakingScreenshot = false;

        private async Task CaptureScreenWithThumbnail()
        {
            if (isTakingScreenshot) return;
            try
            {
                // Check if we've reached the maximum number for this capture session
                if (screenshotBuffer.Count >= maxScreenshots)
                {
                    // Auto-send is on but screenshots taken while it was off are still attached:
                    // send those now instead of refusing.
                    if (aiSettings.AutoSendScreenshots && isLoggedIn && CheckCredits(showMessage: false))
                    {
                        AddMessage("Yok-AI", $"{screenshotBuffer.Count} screenshots were already attached, so those are sent now. Take the new screenshot again after this.");
                        await ProcessScreenshotMessage(autoSend: true);
                        return;
                    }

                    AddMessage("Yok-AI", $"Maximum screenshots reached ({maxScreenshots}). Please analyze or clear screenshots.");
                    return;
                }

                string base64Image;

                // Shrink Yok-AI out of the way for a moment instead of hiding it: hiding and showing the
                // window again would take the keyboard focus away from the app the user is in.
                // (This was meant for Windows 10 only, but the Windows 11 check never worked: without an
                // OS manifest, Environment.OSVersion reports Windows 8 even on Windows 11.)
                double currentWidth = this.Width;
                double currentHeight = this.Height;
                double currentOpacity = MainBorder.Opacity;
                Effect currentEffect = MainBorder.Effect;

                // Only while the window is shrunk: an auto-send question afterwards may take minutes,
                // and screenshots must still work meanwhile.
                isTakingScreenshot = true;
                this.Width = 1;
                this.Height = 1;
                MainBorder.Opacity = 0.01;
                MainBorder.Effect = new BlurEffect { Radius = 1 };

                try
                {
                    await Task.Delay(300);
                    base64Image = CaptureScreenToBase64();
                }
                finally
                {
                    this.Width = currentWidth;
                    this.Height = currentHeight;
                    MainBorder.Opacity = currentOpacity;
                    MainBorder.Effect = currentEffect;
                    isTakingScreenshot = false;
                }

                if (!string.IsNullOrEmpty(base64Image))
                {
                    // Add to buffer
                    screenshotBuffer.Add(base64Image);

                    // Auto-send on: send right away (with whatever is typed in the message box)
                    // instead of waiting for Send. AI not ready: fall back to the normal flow below,
                    // so the screenshot stays attached and Send explains what's missing.
                    if (aiSettings.AutoSendScreenshots && isLoggedIn && CheckCredits(showMessage: false))
                    {
                        await ProcessScreenshotMessage(autoSend: true);
                        return;
                    }

                    // Create and display thumbnail
                    CreateThumbnail(base64Image, screenshotBuffer.Count);

                    // Enter screenshot mode
                    EnterScreenshotMode();
                }
                else
                {
                    AddMessage("Yok-AI", "Failed to capture screen.");
                }
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error capturing screen: {ex.Message}");
            }
        }


        // Shows which AI is in use (click it to open Settings)
        private void UpdateCreditsDisplay()
        {
            Dispatcher.InvokeAsync(() => {
                string p = new AiClient(aiSettings).EffectiveProvider;
                CreditsLabel.Text = p == null ? "not set up" : AiProviders.DisplayName(p);
            });
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CheckPreviousLogin();
            // Get the window handle
            if (_windowHandle == IntPtr.Zero)
            {
                _windowHandle = new WindowInteropHelper(this).Handle;
                _hwndSource = HwndSource.FromHwnd(_windowHandle);
                _hwndSource?.AddHook(new HwndSourceHook(WndProc));
            }
            // Apply window stealth techniques
            MakeWindowStealth();

            // Register hotkeys
            RegisterAllHotkeys();

            // Install keyboard hook for basic protection at startup
            if (keyboardHookId == IntPtr.Zero)
            {
                keyboardProc = UnifiedKeyboardHook;
                keyboardHookId = SetHook(keyboardProc);
            }

            // Initialize memory toggle state
            MemoryToggleButton.Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush");
            MemoryToggleButton.ToolTip = "Chat Memory: OFF";

            // Show or hide the transcript block as the user last left it
            ApplyTranscriptPanelVisibility();

            // Meeting-context prompts the user saved last time
            ApplySavedPrompts();

            // Build the on-screen keyboard and show it if the user left it on
            BuildOnScreenKeyboard();
            ApplyOnScreenKeyboardVisibility();

            // Auto-send screenshots toggle (off unless the user turned it on)
            ApplyAutoSendScreenshotState();

            // Opacity slider starts at the user's saved value
            OpacitySlider.Value = ClampOpacity(aiSettings.WindowOpacity);
            OpacityValueText.Text = (int)OpacitySlider.Value + "%";
            opacitySliderReady = true;
            ApplyWindowAlpha();

            // Add to Window_Loaded method at the end
            this.SizeChanged += MainWindow_SizeChanged;

        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Maintain stealth properties when window is resized
            if (!isInitializing && _windowHandle != IntPtr.Zero)
            {
                Dispatcher.BeginInvoke(new Action(() => {
                    MaintainStealthInFocusMode();
                }), DispatcherPriority.Background);
            }
        }

        private async void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Finish any delayed opacity save now, before anything below can yield. Done this way, it
            // can never run after an emergency exit has deleted the settings (AiSettings also refuses
            // to save once Delete() ran).
            if (opacitySaveTimer != null && opacitySaveTimer.IsEnabled)
            {
                opacitySaveTimer.Stop();
                try { aiSettings.Save(); } catch { /* not critical */ }
            }

            // Emergency exit: wipe the settings and keys FIRST, synchronously. Everything after the
            // await below may run late or never (the app is shutting down), and by then Ctrl+Alt+X
            // is no longer held, so this must not wait. The key check stays as a fallback.
            if (isEmergencyExit ||
                (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Alt) && Keyboard.IsKeyDown(Key.X)))
            {
                try { AiSettings.Delete(); } catch { /* Silent fail */ }
            }

            // Release the keyboard hooks and shortcuts before awaiting too, for the same reason
            if (keyboardHookId != IntPtr.Zero)
            {
                Utilities.NativeMethods.UnhookWindowsHookEx(keyboardHookId);
                keyboardHookId = IntPtr.Zero;
            }
            Utilities.NativeMethods.StopHidingPopupsFromCapture();
            UnregisterAllHotkeys();

            if (RealtimeTranscriptionDisplay != null)
            {
                RealtimeTranscriptionDisplay.PreviewKeyDown -= TranscriptionDisplay_KeyDown;
            }

            if (selectionDelayTimer != null)
            {
                selectionDelayTimer.Stop();
                selectionDelayTimer = null;
            }
            // Clean up real-time transcription
            if (isRealtimeTranscriptionActive)
            {
                await StopRealtimeTranscription();
            }

            MediaFoundationApi.Shutdown();
        }

        // Set when Ctrl+Alt+X closes the app, so Window_Closing wipes the settings
        private bool isEmergencyExit = false;

        // The window that was active right before Yok-AI (from WM_ACTIVATE), given focus back on hide
        private IntPtr previousForegroundWindow = IntPtr.Zero;

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                Utilities.NativeMethods.ReleaseCapture();
                Utilities.NativeMethods.SendMessage(_windowHandle, Utilities.NativeMethods.WM_NCLBUTTONDOWN, Utilities.NativeMethods.HT_CAPTION, 0);
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleVisibility();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void UserInput_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Handle ESC key to exit reply mode
            if (e.Key == Key.Escape && isInReplyMode)
            {
                ExitReplyMode();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter)
            {
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    // Ctrl+Enter: Insert newline (replacing any selected text)
                    InsertTextAtCaret(UserInput, "\n");
                }
                else if (Keyboard.Modifiers == ModifierKeys.None)
                {
                    // Plain Enter: Send message
                    SendMessageAndClearFocus();
                }

                e.Handled = true;
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            SendMessage();
        }

        private void KeystrokeHideButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleKeyProtection();
        }

        private void CursorHideButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleCursorHiding();
        }

        #endregion

        #region Real-time Transcription

        // True while transcription is starting or stopping: starting takes a moment, and a second
        // click in that time would start a second audio capture and recording.
        private bool isTogglingTranscription = false;

        private async void TranscriptionToggle_Click(object sender, MouseButtonEventArgs e)
        {
            if (isTogglingTranscription) return;

            if (!isLoggedIn)
            {
                AddMessage("Yok-AI", "Please log in to use real-time transcription.");
                return;
            }

            isTogglingTranscription = true;
            try
            {
                if (!isTranscriptionUIEnabled)
                {
                    TranscriptionStatusText.Text = "Starting...";
                    await EnableTranscription();
                }
                else
                {
                    await DisableTranscription();
                }
            }
            finally
            {
                isTogglingTranscription = false;
                // If starting failed, put the status back from "Starting..." to "Disabled"
                if (!isTranscriptionUIEnabled) UpdateTranscriptionToggleUI();
            }
        }
        private async Task EnableTranscription()
        {
            try
            {
                // Start the actual transcription
                await StartRealtimeTranscription();

                // StartRealtimeTranscription reports its own problems (no speech pack, Azure error...)
                // and returns without starting. Then leave the switch off instead of showing it on.
                if (!isRealtimeTranscriptionActive)
                {
                    isTranscriptionUIEnabled = false;
                    UpdateTranscriptionToggleUI();
                    return;
                }

                // Update UI state
                isTranscriptionUIEnabled = true;
                UpdateTranscriptionToggleUI();

                AddMessage("Yok-AI", "Live transcription enabled.");
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Failed to enable transcription: {ex.Message}");
            }
        }

        private async Task DisableTranscription()
        {
            try
            {
                // Stop the actual transcription
                await StopRealtimeTranscription();

                // Update UI state
                isTranscriptionUIEnabled = false;
                UpdateTranscriptionToggleUI();

                AddMessage("Yok-AI", "Live transcription disabled.");
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Failed to disable transcription: {ex.Message}");
            }
        }

        private void UpdateTranscriptionToggleUI()
        {
            if (isTranscriptionUIEnabled)
            {
                // Enabled state - bright and active
                ToggleBackground.Background = (Brush)FindResource("AccentGradientBrush");
                ToggleSlider.Fill = new SolidColorBrush(Colors.White);
                ToggleSlider.HorizontalAlignment = HorizontalAlignment.Right;
                ToggleSlider.Margin = new Thickness(0, 0, 3, 0);
                ToggleIcon.Text = "🎤";
                ToggleIcon.Foreground = new SolidColorBrush(Colors.White);
                ToggleIcon.HorizontalAlignment = HorizontalAlignment.Right;
                ToggleIcon.Margin = new Thickness(0, 0, 8, 0);

                // Remove disabled overlay
                DisabledOverlay.Visibility = Visibility.Collapsed;

                // Brighten the transcription area
                TranscriptionScrollViewer.Opacity = 1.0;
                RealtimeTranscriptionDisplay.Opacity = 1.0;
            }
            else
            {
                // Disabled state - dark and inactive
                ToggleBackground.Background = (Brush)FindResource("BorderLightBrush");
                ToggleSlider.Fill = (Brush)FindResource("TextSecondaryBrush");
                ToggleSlider.HorizontalAlignment = HorizontalAlignment.Left;
                ToggleSlider.Margin = new Thickness(3, 0, 0, 0);
                ToggleIcon.Text = "🔇";
                ToggleIcon.Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153));
                ToggleIcon.HorizontalAlignment = HorizontalAlignment.Left;
                ToggleIcon.Margin = new Thickness(8, 0, 0, 0);

                // Show disabled overlay
                DisabledOverlay.Visibility = Visibility.Visible;

                // Dim the transcription area
                TranscriptionScrollViewer.Opacity = 0.5;
                RealtimeTranscriptionDisplay.Opacity = 0.5;

                // Update status
                TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.Gray);
                TranscriptionStatusText.Text = "Disabled";
            }
        }
        // Live transcription: free offline Windows speech by default, or the user's own Azure Speech key if they added one.
        private WindowsSpeech windowsSpeech;

        private async Task StartRealtimeTranscription()
        {
            try
            {
                if (aiSettings.UseAzureSpeech)
                {
                    var config = SpeechConfig.FromSubscription(aiSettings.AzureSpeechKey, aiSettings.AzureSpeechRegion);
                    config.SpeechRecognitionLanguage = "en-US";
                    config.EnableDictation();

                    pushStream = AudioInputStream.CreatePushStream(AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1));
                    var audioConfig = AudioConfig.FromStreamInput(pushStream);

                    speechRecognizer = new SpeechRecognizer(config, audioConfig);
                    speechRecognizer.Recognizing += OnRecognizing;
                    speechRecognizer.Recognized += OnRecognizedHybrid;
                    speechRecognizer.Canceled += OnCanceled;
                    speechRecognizer.SessionStarted += OnSessionStarted;
                    speechRecognizer.SessionStopped += OnSessionStopped;

                    await speechRecognizer.StartContinuousRecognitionAsync();
                }
                else
                {
                    windowsSpeech = new WindowsSpeech();
                    windowsSpeech.Partial += text => Dispatcher.InvokeAsync(() => UpdatePartialTranscription(text));
                    windowsSpeech.Final += text => Dispatcher.InvokeAsync(() => HandleFinalText(text));
                    windowsSpeech.Error += msg => Dispatcher.InvokeAsync(() => StopTranscriptionAfterError("Windows speech error: " + msg));

                    string problem = windowsSpeech.Start("en-US");
                    if (problem != null)
                    {
                        // Nothing was recorded or started yet, so there is nothing to clean up or report
                        windowsSpeech.Dispose();
                        windowsSpeech = null;
                        AddMessage("Yok-AI", problem);
                        return;
                    }
                    AddMessage("Yok-AI", "Using free offline Windows speech (" + windowsSpeech.RecognizerName + "). For better accuracy, add your own Azure Speech key in Settings.");
                    TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.LightGreen);
                    TranscriptionStatusText.Text = "Listening";
                }

                // Only now that speech recognition really started: begin the local recording (otherwise a
                // failed start left an empty meeting_*.wav and said "Full recording saved")
                InitializeLocalRecording();
                ResetResampler();

                // Start hybrid audio processing
                StartHybridAudioProcessing();

                // Fill the gaps when Windows sends no system audio (nothing playing)
                lastAudioTicks = DateTime.UtcNow.Ticks;
                silenceFeedTimer?.Dispose();
                silenceFeedTimer = new Timer(FeedSilenceDuringGaps, null, 100, 100);

                // Initialize sentence analysis timer
                InitializeSentenceAnalysis();

                // Update UI
                isRealtimeTranscriptionActive = true;
                sessionStartTime = DateTime.Now;
                UpdateTranscriptionUI();
                ApplyTranscriptPanelVisibility();

                lock (billingLock)
                {
                    totalBilledTime = TimeSpan.Zero;
                    isBillingActive = false;
                    billedTimeSessionStart = DateTime.MinValue;
                }

                AddMessage("Yok-AI", "Hybrid transcription started - Local recording + Smart streaming active.");
                UpdateStreamingStatus("Local recording active");
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Failed to start hybrid transcription: {ex.Message}");
                await StopRealtimeTranscription();
            }
        }

        private void InitializeLocalRecording()
        {
            try
            {
                // Create recording file with timestamp
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string recordingsDir = Path.Combine(AppDataPath, "Recordings");

                if (!Directory.Exists(recordingsDir))
                {
                    Directory.CreateDirectory(recordingsDir);
                }

                currentRecordingPath = Path.Combine(recordingsDir, $"meeting_{timestamp}.wav");

                // Initialize wave file writer for local backup
                var waveFormat = new WaveFormat(16000, 16, 1); // 16kHz, 16-bit, mono
                localRecordingWriter = new WaveFileWriter(currentRecordingPath, waveFormat);

                AddMessage("Debug", $"Local recording started: {Path.GetFileName(currentRecordingPath)}");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Failed to initialize local recording: {ex.Message}");
            }
        }

        private void InitializeSentenceAnalysis()
        {
            // Initialize sentence analysis timer (runs every 3 seconds)
            sentenceAnalysisTimer = new Timer(AnalyzePendingSentences, null,
                TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3));
        }

        private async Task StopRealtimeTranscription()
        {
            try
            {
                isRealtimeTranscriptionActive = false;

                // Stop recognition (your existing code)
                if (speechRecognizer != null)
                {
                    await speechRecognizer.StopContinuousRecognitionAsync();
                    speechRecognizer.Dispose();
                    speechRecognizer = null;
                }

                if (windowsSpeech != null)
                {
                    windowsSpeech.Dispose();
                    windowsSpeech = null;
                }

                // Stop audio forwarding (your existing code)
                StopAudioForwarding();

                // Clean up streams (your existing code)
                if (pushStream != null)
                {
                    pushStream.Dispose();
                    pushStream = null;
                }

                // Stop timers (your existing code)
                if (transcriptionTimer != null)
                {
                    transcriptionTimer.Stop();
                    transcriptionTimer = null;
                }

                // NEW: Clean up hybrid system
                CleanupHybridSystem();

                // Update UI
                UpdateTranscriptionUI();
                UpdateStreamingStatus("Stopped");

                AddMessage("Yok-AI", "Hybrid transcription stopped. Local recording saved.");
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error stopping transcription: {ex.Message}");
            }
        }

        private void CleanupHybridSystem()
        {
            try
            {
                // Stop sentence analysis
                if (sentenceAnalysisTimer != null)
                {
                    sentenceAnalysisTimer.Dispose();
                    sentenceAnalysisTimer = null;
                }

                // Stop feeding silence, and wait for an audio chunk being handled right now
                if (silenceFeedTimer != null)
                {
                    silenceFeedTimer.Dispose();
                    silenceFeedTimer = null;
                }

                // Close local recording
                if (localRecordingWriter != null)
                {
                    lock (audioProcessLock)
                    {
                        localRecordingWriter.Dispose();
                        localRecordingWriter = null;
                    }

                    if (!string.IsNullOrEmpty(currentRecordingPath))
                    {
                        AddMessage("Yok-AI", $"Full recording saved: {Path.GetFileName(currentRecordingPath)}");
                    }
                }

                // Clear buffers
                lock (sentenceLock)
                {
                    currentTranscriptBuffer.Clear();
                    recentSentences.Clear();
                }

                recentAudioChunks.Clear();
                pendingStreamBuffer.Clear();

                // Next session starts with a fresh resampler (no audio left over from this one)
                ResetResampler();

                // Reset counters
                processedChunksCount = 0;
                streamedChunksCount = 0;
                isCurrentlyInSpeechSession = false;
                isStreamingToAzure = false;

                // ADD THIS: Reset billed time tracking
                lock (billingLock)
                {
                    // Final billed time calculation
                    if (isBillingActive && billedTimeSessionStart != DateTime.MinValue)
                    {
                        TimeSpan finalSessionTime = DateTime.Now - billedTimeSessionStart;
                        totalBilledTime = totalBilledTime.Add(finalSessionTime);
                    }

                    // Log final billed time for this session
                    AddMessage("Yok-AI", aiSettings.UseAzureSpeech ? $"Session completed. Azure billed time: {FormatBilledTime(totalBilledTime)}" : $"Session completed. Speech time: {FormatBilledTime(totalBilledTime)}");

                    // Reset for next session
                    totalBilledTime = TimeSpan.Zero;
                    isBillingActive = false;
                    billedTimeSessionStart = DateTime.MinValue;
                }

                recentAudioSegments.Clear();
                lock (speakerLock)
                {
                    isInSilencePeriod = false;
                    isCapturingOtherSpeaker = false;
                    currentOtherSpeakerBuffer.Clear();
                    silenceStartTime = DateTime.MinValue;
                    lastOtherSpeakerActivity = DateTime.MinValue;
                }
                consecutiveSilenceChunks = 0;

                AddMessage("Debug", "Speaker detection cleanup completed");

                AddMessage("Debug", "Hybrid system cleanup completed");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Cleanup error: {ex.Message}");
            }
        }

        private void StartAudioForwarding()
        {
            try
            {
                if (audioCapture == null)
                {
                    InitializeAudioCapture();
                }

                // Modify the existing audioCapture DataAvailable handler
                audioCapture.DataAvailable -= OnAudioDataAvailable; // Remove old handler if exists
                audioCapture.DataAvailable += OnAudioDataAvailable;

                if (audioCapture.CaptureState != NAudio.CoreAudioApi.CaptureState.Capturing)
                {
                    audioCapture.StartRecording();
                }
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Failed to start audio forwarding: {ex.Message}");
            }
        }

        private void StopAudioForwarding()
        {
            try
            {
                if (audioCapture != null && audioCapture.CaptureState == NAudio.CoreAudioApi.CaptureState.Capturing)
                {
                    audioCapture.StopRecording();
                }
                ClearVADState();
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error stopping audio forwarding: {ex.Message}");
            }
        }
        private void ClearVADState()
        {
            try
            {
                audioBuffer.Clear();
                isSpeechDetected = false;
                lastSpeechTime = DateTime.MinValue;
                AddMessage("Debug", "VAD state cleared");
            }
            catch
            {
                // Silent fail
            }
        }

        private void OnAudioDataAvailable(object sender, WaveInEventArgs e)
        {
            try
            {
                if (!isRealtimeTranscriptionActive) return;

                // NAudio raises this on every wake-up, also with no audio at all while nothing is playing.
                // Those empty calls must not count as "audio arrived", or the gaps are never filled.
                if (e.BytesRecorded <= 0) return;

                lock (audioProcessLock)
                {
                    // Convert once to 16 kHz mono 16-bit, with the one resampler of this session, and
                    // share the result: recording, Windows speech and Azure all use the same audio.
                    byte[] pcm16k = ConvertTo16kMono(e.Buffer, e.BytesRecorded, audioCapture.WaveFormat);
                    float rmsLevel = CalculateRMSLevel(e.Buffer, e.BytesRecorded, audioCapture.WaveFormat);
                    lastAudioTicks = DateTime.UtcNow.Ticks;

                    ProcessConvertedAudio(pcm16k, rmsLevel);
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Audio processing error: {ex.Message}");
            }
        }

        // Taken by the capture thread, the silence timer and the recording cleanup, so they never
        // work on the recording and the speech queues at the same time.
        private readonly object audioProcessLock = new object();

        // When the last real audio arrived (UTC ticks), or up to when silence was fed in for a gap
        private long lastAudioTicks;
        private Timer silenceFeedTimer;
        private const int SilenceChunkMs = 10; // the same size as WASAPI's own packets
        private const int SilenceFeedMaxChunks = 100; // at most 1 second per tick

        // pcm16k: one piece of audio, already 16 kHz mono 16-bit; rmsLevel: its loudness (0 = silence)
        private void ProcessConvertedAudio(byte[] pcm16k, float rmsLevel)
        {
            // Step 1: Always save to local recording (full fidelity backup)
            SaveToLocalRecording(pcm16k);

            // Step 2: Process for smart streaming
            ProcessAudioForSmartStreaming(rmsLevel, pcm16k);

            // Free Windows speech costs nothing, so it gets all audio (it needs the pauses to end phrases).
            var ws = windowsSpeech;
            if (ws != null)
            {
                ws.Write(pcm16k);
            }

            // Update performance counters
            processedChunksCount++;

            // Update streaming status periodically
            if (processedChunksCount % 50 == 0) // Every ~1 second
            {
                UpdatePerformanceStatus();
            }
        }

        /// <summary>
        /// Runs every 100 ms. When nothing is playing, Windows sends no system audio at all, so speech
        /// recognition never heard the pause after the last sentence and left it unfinished (grey) until
        /// someone spoke again; the recording also skipped the quiet parts. During such a gap, feed in
        /// silence for the time that passed, exactly as if Windows had sent it.
        /// </summary>
        private void FeedSilenceDuringGaps(object state)
        {
            try
            {
                if (!isRealtimeTranscriptionActive) return;

                lock (audioProcessLock)
                {
                    if (!isRealtimeTranscriptionActive) return;

                    long now = DateTime.UtcNow.Ticks;
                    double gapMs = (now - lastAudioTicks) / (double)TimeSpan.TicksPerMillisecond;
                    if (gapMs < 150) return; // real audio is arriving (a packet every ~10 ms)

                    int chunks = (int)(gapMs / SilenceChunkMs);
                    bool caughtUp = chunks <= SilenceFeedMaxChunks;
                    if (!caughtUp) chunks = SilenceFeedMaxChunks;

                    byte[] silence = new byte[SilenceChunkMs * 32]; // 16 kHz x 2 bytes = 32 bytes per ms
                    for (int i = 0; i < chunks; i++)
                        ProcessConvertedAudio(silence, 0f);

                    // A long stall (sleep, debugger): don't keep catching up for ever
                    lastAudioTicks = caughtUp
                        ? lastAudioTicks + chunks * SilenceChunkMs * TimeSpan.TicksPerMillisecond
                        : now;
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Silence feed error: {ex.Message}");
            }
        }

        // pcm16k: this buffer already converted to 16 kHz mono 16-bit (ConvertTo16kMono)
        private void SaveToLocalRecording(byte[] convertedAudio)
        {
            try
            {
                if (localRecordingWriter != null)
                {
                    if (convertedAudio != null && convertedAudio.Length > 0)
                    {
                        localRecordingWriter.Write(convertedAudio, 0, convertedAudio.Length);
                        localRecordingWriter.Flush(); // Ensure data is written immediately
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Local recording error: {ex.Message}");
            }
        }

        // rmsLevel: loudness of the captured audio; pcm16k: the same audio converted for Azure
        private void ProcessAudioForSmartStreaming(float rmsLevel, byte[] pcm16k)
        {
            try
            {
                // Update adaptive VAD
                UpdateAdaptiveVAD(rmsLevel);

                // Determine if this chunk contains speech
                bool isSpeech = IsAdaptiveSpeechDetected(rmsLevel);

                // Create audio chunk with the already converted audio (converting old chunks again later,
                // for the pre-speech context, would push them through the session's resampler twice)
                AudioChunk chunk = new AudioChunk(pcm16k ?? new byte[0], pcm16k?.Length ?? 0, rmsLevel, isSpeech);

                // Add to recent chunks for context
                recentAudioChunks.Enqueue(chunk);
                while (recentAudioChunks.Count > 100) // Keep ~2 seconds of context
                {
                    recentAudioChunks.Dequeue();
                }

                // Process speech session logic
                if (isSpeech)
                {
                    ProcessSpeechDetected(chunk);
                }
                else
                {
                    ProcessSilenceDetected(chunk);
                }

                ProcessAudioLevelForSpeakerDetection(rmsLevel);
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Smart streaming error: {ex.Message}");
            }
        }

        private void UpdateAdaptiveVAD(float currentLevel)
        {
            // Add to noise floor tracker (lower levels)
            if (currentLevel < adaptiveThreshold * 0.5)
            {
                noiseFloorTracker.Add(currentLevel);
            }

            // Add to speech level tracker (higher levels)
            if (currentLevel > adaptiveThreshold * 2.0)
            {
                speechLevelTracker.Add(currentLevel);
            }

            // Update adaptive threshold
            if (noiseFloorTracker.Count > 10 && speechLevelTracker.Count > 5)
            {
                double noiseFloor = noiseFloorTracker.Average;
                double speechLevel = speechLevelTracker.Average;

                // Threshold should be between noise floor and speech level
                double newThreshold = noiseFloor + (speechLevel - noiseFloor) * 0.3;

                // Smooth adaptation
                adaptiveThreshold = adaptiveThreshold * (1 - ADAPTATION_RATE) + newThreshold * ADAPTATION_RATE;

                // Keep within reasonable bounds
                adaptiveThreshold = Math.Max(0.005, Math.Min(0.1, adaptiveThreshold));
            }
        }

        private bool IsAdaptiveSpeechDetected(float currentLevel)
        {
            return currentLevel > adaptiveThreshold;
        }

        private void ProcessSpeechDetected(AudioChunk chunk)
        {
            lastVoiceActivityTime = DateTime.Now;

            if (!isCurrentlyInSpeechSession)
            {
                // Start new speech session
                StartSpeechSession(chunk);
            }

            // Add to pending stream buffer
            pendingStreamBuffer.Enqueue(chunk);

            // Stream if we have enough content
            ProcessPendingStreamBuffer();
        }

        private void ProcessSilenceDetected(AudioChunk chunk)
        {
            if (isCurrentlyInSpeechSession)
            {
                double silenceDuration = (DateTime.Now - lastVoiceActivityTime).TotalMilliseconds;

                if (silenceDuration > MAX_SILENCE_GAP_MS)
                {
                    // End speech session
                    EndSpeechSession();
                }
                else
                {
                    // Still in session, add small silence for context
                    pendingStreamBuffer.Enqueue(chunk);
                }
            }
        }

        // current: the chunk that started the session; ProcessSpeechDetected streams it right after this
        private void StartSpeechSession(AudioChunk current)
        {
            isCurrentlyInSpeechSession = true;
            streamSessionStart = DateTime.Now;

            // Start billing timer
            lock (billingLock)
            {
                if (!isBillingActive)
                {
                    isBillingActive = true;
                    billedTimeSessionStart = DateTime.Now;
                }
            }

            // Add pre-speech context
            AddPreSpeechContext(current);

            UpdateStreamingStatus("Speech detected");
            AddMessage("Debug", "Started speech session - Billing started");
        }

        private void EndSpeechSession()
        {
            isCurrentlyInSpeechSession = false;

            // Stop billing timer and accumulate time
            lock (billingLock)
            {
                if (isBillingActive && billedTimeSessionStart != DateTime.MinValue)
                {
                    TimeSpan sessionBilledTime = DateTime.Now - billedTimeSessionStart;
                    totalBilledTime = totalBilledTime.Add(sessionBilledTime);
                    isBillingActive = false;
                    billedTimeSessionStart = DateTime.MinValue;

                    AddMessage("Debug", $"Speech session ended - Added {sessionBilledTime.TotalSeconds:F1}s to billed time");
                }
            }

            // Process any remaining buffer
            ProcessPendingStreamBuffer();

            UpdateStreamingStatus("Speech ended - Analyzing...");
        }

        private void AddPreSpeechContext(AudioChunk current)
        {
            // Add recent audio chunks as context (last 1 second). Not the chunk that started the session:
            // it is already in recentAudioChunks and is queued again by ProcessSpeechDetected, so Azure
            // got it twice (a doubled bit of audio at the start of every phrase).
            var contextChunks = recentAudioChunks.Where(c => c != current &&
                (DateTime.Now - c.Timestamp).TotalMilliseconds <= PRE_SPEECH_CONTEXT_MS).ToList();

            foreach (var chunk in contextChunks)
            {
                pendingStreamBuffer.Enqueue(chunk);
            }
        }

        private void ProcessPendingStreamBuffer()
        {
            try
            {
                // Process chunks in buffer
                while (pendingStreamBuffer.Count > 0)
                {
                    var chunk = pendingStreamBuffer.Dequeue();
                    StreamChunkToAzure(chunk);
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Stream buffer processing error: {ex.Message}");
            }
        }

        private void StreamChunkToAzure(AudioChunk chunk)
        {
            try
            {
                // chunk.Data is already 16 kHz mono 16-bit
                if (pushStream != null && chunk.Data.Length > 0)
                {
                    pushStream.Write(chunk.Data);
                    streamedChunksCount++;
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Azure streaming error: {ex.Message}");
            }
        }

        private void UpdatePerformanceStatus()
        {
            Dispatcher.InvokeAsync(() =>
            {
                double efficiency = processedChunksCount > 0 ?
                    (double)streamedChunksCount / processedChunksCount * 100 : 0;

                // Calculate current billed time
                TimeSpan currentBilledTime;
                lock (billingLock)
                {
                    currentBilledTime = totalBilledTime;
                    if (isBillingActive && billedTimeSessionStart != DateTime.MinValue)
                    {
                        currentBilledTime = currentBilledTime.Add(DateTime.Now - billedTimeSessionStart);
                    }
                }

                // Format billed time
                string billedTimeText;
                if (currentBilledTime.TotalHours >= 1)
                {
                    billedTimeText = $"{(int)currentBilledTime.TotalHours}h {currentBilledTime.Minutes}m {currentBilledTime.Seconds}s";
                }
                else if (currentBilledTime.TotalMinutes >= 1)
                {
                    billedTimeText = $"{currentBilledTime.Minutes}m {currentBilledTime.Seconds}s";
                }
                else
                {
                    billedTimeText = $"{currentBilledTime.Seconds}s";
                }

                string status = aiSettings.UseAzureSpeech
                    ? $"Efficiency: {efficiency:F1}% | Processed: {processedChunksCount} | Streamed: {streamedChunksCount} | Azure billed: {billedTimeText}"
                    : $"Listening (free Windows speech) | Speech time: {billedTimeText}";
                UpdateStreamingStatus(status);
            });
        }
        
        private void UpdateStreamingStatus(string status)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (StreamingStatusText != null)
                {
                    StreamingStatusText.Text = status;
                }
            });
        }

        private void OnRecognizedHybrid(object sender, SpeechRecognitionEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Result.Text))
            {
                string text = e.Result.Text;
                Dispatcher.InvokeAsync(() => HandleFinalText(text));
            }
        }

        // Same handling for Azure and Windows speech results.
        private void HandleFinalText(string text)
        {
            AddFinalTranscription(text);
            ProcessRecognizedTextForSentences(text);
            ProcessTranscriptionForSpeakerChange(text);
        }

        private void ProcessRecognizedTextForSentences(string recognizedText)
        {
            try
            {
                lock (sentenceLock)
                {
                    // Add to current transcript buffer
                    currentTranscriptBuffer.Append(" " + recognizedText.Trim());

                    // Check for sentence completion markers
                    string currentText = currentTranscriptBuffer.ToString().Trim();

                    // Look for sentence endings. Free Windows speech returns text without punctuation, but each
                    // of its results is one phrase (it ends a phrase at a pause), so a phrase counts as a sentence.
                    // Without this the insights never ran with Windows speech and this buffer grew all meeting.
                    string[] sentenceMarkers = { ".", "!", "?", "...", ":", ";" };
                    bool foundSentenceEnd = sentenceMarkers.Any(marker => currentText.EndsWith(marker))
                                            || windowsSpeech != null
                                            || currentText.Length > 1000; // safety net: never keep growing

                    if (foundSentenceEnd && currentText.Length > 15) // Minimum meaningful sentence length
                    {
                        // Complete sentence found
                        recentSentences.Add(currentText);
                        currentTranscriptBuffer.Clear();

                        // Keep only recent sentences for analysis
                        while (recentSentences.Count > MAX_SENTENCES_FOR_ANALYSIS)
                        {
                            recentSentences.RemoveAt(0);
                        }

                        AddMessage("Debug", $"Sentence captured: {currentText.Substring(0, Math.Min(40, currentText.Length))}...");
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Sentence processing error: {ex.Message}");
            }
        }

        private void ProcessTranscriptionForSpeakerChange(string recognizedText)
        {
            try
            {
                bool captured = false;
                lock (speakerLock)
                {
                    if (!isInSilencePeriod && isCapturingOtherSpeaker)
                    {
                        // We're capturing other speaker's text
                        currentOtherSpeakerBuffer.AppendLine(recognizedText);
                        lastOtherSpeakerActivity = DateTime.Now;
                        captured = true;
                    }
                }

                if (captured)
                    AddMessage("Debug", $"Capturing other speaker: {recognizedText.Substring(0, Math.Min(30, recognizedText.Length))}...");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Speaker change processing error: {ex.Message}");
            }
        }

        private void ProcessAudioLevelForSpeakerDetection(float audioLevel)
        {
            try
            {
                bool isCurrentlySilent = audioLevel < SILENCE_AUDIO_THRESHOLD;

                // Add to recent segments for analysis
                recentAudioSegments.Enqueue(new AudioSegment(audioLevel, isCurrentlySilent));
                while (recentAudioSegments.Count > 50) // Keep last 50 segments (~5 seconds)
                {
                    recentAudioSegments.Dequeue();
                }

                if (isCurrentlySilent)
                {
                    consecutiveSilenceChunks++;

                    if (!isInSilencePeriod && consecutiveSilenceChunks >= MIN_SILENCE_CHUNKS)
                    {
                        // Transition to silence period (user is speaking)
                        StartSilencePeriod();
                    }
                }
                else
                {
                    consecutiveSilenceChunks = 0;

                    if (isInSilencePeriod)
                    {
                        // Transition back to audio (other speakers resumed)
                        EndSilencePeriod();
                    }
                    else if (!isCapturingOtherSpeaker)
                    {
                        // Start capturing other speaker
                        StartCapturingOtherSpeaker();
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Audio level processing error: {ex.Message}");
            }
        }

        private void StartSilencePeriod()
        {
            try
            {
                string otherSpeakerText = null;
                lock (speakerLock)
                {
                    isInSilencePeriod = true;
                    silenceStartTime = DateTime.Now;

                    // Take the other speaker segment that just ended
                    if (isCapturingOtherSpeaker && currentOtherSpeakerBuffer.Length > 10)
                        otherSpeakerText = currentOtherSpeakerBuffer.ToString().Trim();

                    // Reset other speaker capture
                    isCapturingOtherSpeaker = false;
                    currentOtherSpeakerBuffer.Clear();
                }

                // This runs on the audio capture thread: analyze on the UI thread, where the chat
                // history and the chat bubbles live.
                if (otherSpeakerText != null)
                    Dispatcher.InvokeAsync(() => ProcessOtherSpeakerSegment(otherSpeakerText));

                UpdateStreamingStatus("User speaking - Others silent");
                AddMessage("Debug", "Silence period started - User is speaking");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Start silence error: {ex.Message}");
            }
        }

        private void EndSilencePeriod()
        {
            try
            {
                if (isInSilencePeriod)
                {
                    TimeSpan silenceDuration = DateTime.Now - silenceStartTime;
                    AddMessage("Debug", $"Silence period ended - Duration: {silenceDuration.TotalSeconds:F1}s");
                }

                isInSilencePeriod = false;
                silenceStartTime = DateTime.MinValue;

                // Don't immediately start capturing - wait for actual transcription
                UpdateStreamingStatus("Others speaking - Monitoring");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"End silence error: {ex.Message}");
            }
        }

        private void StartCapturingOtherSpeaker()
        {
            try
            {
                bool started = false;
                lock (speakerLock)
                {
                    if (!isInSilencePeriod && !isCapturingOtherSpeaker)
                    {
                        isCapturingOtherSpeaker = true;
                        currentOtherSpeakerBuffer.Clear();
                        lastOtherSpeakerActivity = DateTime.Now;
                        started = true;
                    }
                }

                if (started)
                    AddMessage("Debug", "Started capturing other speaker");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Start capturing error: {ex.Message}");
            }
        }

        private async void ProcessOtherSpeakerSegment(string otherSpeakerText)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(otherSpeakerText) || otherSpeakerText.Length < 20)
                {
                    AddMessage("Debug", "Other speaker segment too short, skipping AI analysis");
                    return;
                }

                // Check credits silently
                if (!CheckCredits(false))
                {
                    AddMessage("Debug", "No credits available for speaker analysis");
                    return;
                }

                // Add the other speaker's text to chat history as user input
                string displayText = otherSpeakerText;
                AddPromptMessage($"\"{displayText}\": {defaultAudioPrompt}");

                // Removed again by this request only (finding "the last Speaker Analysis bubble" could pick another one)
                Border analyzing = AddThinkingMessage($"Analyzing: {otherSpeakerText.Substring(0, Math.Min(50, otherSpeakerText.Length))}...");

                try
                {
                    string prompt = $"\"{otherSpeakerText}\": {defaultAudioPrompt}";
                    string response = await SendMessageToAPI(prompt, InsightRequest);
                    ShowAiAnswer(analyzing, response);
                }
                catch (Exception apiEx)
                {
                    RemoveThinkingMessage(analyzing);
                    AddMessage("Speaker Analysis", "Analysis temporarily unavailable");
                    AddMessage("Debug", $"API error in speaker analysis: {apiEx.Message}");
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Process speaker segment error: {ex.Message}");
            }
        }
        
        // Runs on a thread-pool timer every 3 seconds.
        private void AnalyzePendingSentences(object state)
        {
            try
            {
                // One insight at a time: a slow answer (Claude Code can take minutes) must not let the
                // timer start a new request every tick. Sentences keep collecting until it's done.
                if (Interlocked.CompareExchange(ref insightRequestRunning, 1, 0) != 0) return;

                List<string> sentencesToAnalyze = null;
                lock (sentenceLock)
                {
                    if (recentSentences.Count >= 2) // Need at least 2 sentences
                    {
                        sentencesToAnalyze = new List<string>(recentSentences);
                        recentSentences.Clear();
                    }
                }

                if (sentencesToAnalyze == null)
                {
                    Interlocked.Exchange(ref insightRequestRunning, 0);
                    return;
                }

                // Ask on the UI thread, where the chat history and the chat bubbles live
                Dispatcher.InvokeAsync(async () =>
                {
                    try { await AnalyzeSentencesWithAI(sentencesToAnalyze); }
                    finally { Interlocked.Exchange(ref insightRequestRunning, 0); }
                });
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref insightRequestRunning, 0);
                AddMessage("Debug", $"Sentence analysis error: {ex.Message}");
            }
        }

        private async Task AnalyzeSentencesWithAI(List<string> sentences)
        {
            // In AnalyzeSentencesWithAI method, replace the try block with this:
            try
            {
                // Check credits silently
                if (!CheckCredits(false)) return;

                string combinedText = string.Join(" ", sentences);
                // The "For the live transcript" prompt, exactly as the Prompts panel shows it
                string prompt = $"{defaultAudioPrompt}\n\nWhat was just said in the meeting:\n\n{combinedText}";

                Border analyzing = AddThinkingMessage("Analyzing recent discussion...");

                try
                {
                    string response = await SendMessageToAPI(prompt, InsightRequest);
                    ShowAiAnswer(analyzing, response);
                }
                catch
                {
                    RemoveThinkingMessage(analyzing);
                    AddMessage("AI Insights", "Analysis temporarily unavailable.");
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"AI analysis error: {ex.Message}");
            }
        }

        private bool DetectSpeechInChunk(byte[] buffer, int bytesRecorded)
        {
            try
            {
                // Simple volume-based VAD using RMS
                double sum = 0;
                int sampleCount = 0;

                for (int i = 0; i < bytesRecorded; i += 2)
                {
                    if (i + 1 < bytesRecorded)
                    {
                        // Convert two bytes to 16-bit sample
                        short sample = (short)(buffer[i] | (buffer[i + 1] << 8));
                        sum += (sample * sample);
                        sampleCount++;
                    }
                }

                if (sampleCount == 0) return false;

                // Calculate RMS
                double rms = Math.Sqrt(sum / sampleCount);
                double normalizedRms = rms / short.MaxValue;

                return normalizedRms > SPEECH_THRESHOLD;
            }
            catch
            {
                return false; // Default to no speech on error
            }
        }

        // One resampler for the whole transcription session (system audio -> 16 kHz mono 16-bit).
        // A new resampler per 10 ms buffer restarted its filter at every buffer edge (clicks, lost
        // samples) and created hundreds of Media Foundation transforms a second. Only used on the
        // audio capture thread; CleanupHybridSystem drops it so the next session starts fresh.
        private BufferedWaveProvider resamplerInput;
        private IWaveProvider resamplerOutput;
        private WaveFormat resamplerSourceFormat;

        private byte[] ConvertTo16kMono(byte[] inputBuffer, int bytesRecorded, WaveFormat sourceFormat)
        {
            try
            {
                if (sourceFormat == null || bytesRecorded <= 0) return new byte[0];

                if (resamplerInput == null || !sourceFormat.Equals(resamplerSourceFormat))
                {
                    resamplerSourceFormat = sourceFormat;
                    resamplerInput = new BufferedWaveProvider(PlainFormatOf(sourceFormat))
                    {
                        ReadFully = false,              // hand back only what has arrived
                        DiscardOnBufferOverflow = true,
                        BufferDuration = TimeSpan.FromSeconds(5)
                    };

                    ISampleProvider samples = resamplerInput.ToSampleProvider();
                    if (samples.WaveFormat.Channels > 1)
                        samples = new DownmixToMonoSampleProvider(samples);
                    if (samples.WaveFormat.SampleRate != 16000)
                        samples = new NAudio.Wave.SampleProviders.WdlResamplingSampleProvider(samples, 16000);
                    resamplerOutput = new NAudio.Wave.SampleProviders.SampleToWaveProvider16(samples);
                }

                resamplerInput.AddSamples(inputBuffer, 0, bytesRecorded);

                using (var output = new MemoryStream())
                {
                    byte[] buffer = new byte[4096];
                    int bytesRead;
                    while ((bytesRead = resamplerOutput.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, bytesRead);
                    }
                    return output.ToArray();
                }
            }
            catch
            {
                // Return empty array on conversion error
                return new byte[0];
            }
        }

        private void ResetResampler()
        {
            resamplerInput = null;
            resamplerOutput = null;
            resamplerSourceFormat = null;
        }

        // WASAPI describes its mix format as WAVE_FORMAT_EXTENSIBLE. The bytes are plain float or PCM,
        // so describe them that way for NAudio's sample converters.
        private static WaveFormat PlainFormatOf(WaveFormat format)
        {
            if (format.Encoding != WaveFormatEncoding.Extensible) return format;
            if (IsFloat32(format)) return WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, format.Channels);
            return new WaveFormat(format.SampleRate, format.BitsPerSample, format.Channels);
        }

        /// <summary>Averages all channels into one (system audio is usually stereo or more).</summary>
        private sealed class DownmixToMonoSampleProvider : ISampleProvider
        {
            private readonly ISampleProvider source;
            private readonly int channels;
            private float[] sourceBuffer;

            public DownmixToMonoSampleProvider(ISampleProvider source)
            {
                this.source = source;
                channels = source.WaveFormat.Channels;
                WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, 1);
            }

            public WaveFormat WaveFormat { get; }

            public int Read(float[] buffer, int offset, int count)
            {
                int needed = count * channels;
                if (sourceBuffer == null || sourceBuffer.Length < needed) sourceBuffer = new float[needed];

                int frames = source.Read(sourceBuffer, 0, needed) / channels;
                for (int f = 0; f < frames; f++)
                {
                    float sum = 0;
                    for (int c = 0; c < channels; c++) sum += sourceBuffer[f * channels + c];
                    buffer[offset + f] = sum / channels;
                }
                return frames;
            }
        }
        
        // Speech recognition event handlers
        private void OnRecognizing(object sender, SpeechRecognitionEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Result.Text))
            {
                Dispatcher.InvokeAsync(() => UpdatePartialTranscription(e.Result.Text));
            }
        }

        private void OnRecognized(object sender, SpeechRecognitionEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Result.Text))
            {
                Dispatcher.InvokeAsync(() => AddFinalTranscription(e.Result.Text));
            }
        }

        private void OnCanceled(object sender, SpeechRecognitionCanceledEventArgs e)
        {
            if (e.Reason != CancellationReason.Error) return;
            string details = e.ErrorDetails;
            Dispatcher.InvokeAsync(() => StopTranscriptionAfterError("Speech recognition error: " + details));
        }

        /// <summary>
        /// The speech service stopped by itself (for example a wrong Azure key or region, or the network
        /// dropped). Stop everything and turn the switch off, so it never shows "on" while nothing listens.
        /// Runs on the UI thread.
        /// </summary>
        private async void StopTranscriptionAfterError(string message)
        {
            // Already stopped (for example the user just turned it off): nothing to report
            if (!isRealtimeTranscriptionActive && !isTranscriptionUIEnabled) return;

            AddMessage("Yok-AI", message + " Transcription is off now. Fix the problem, then turn it on again.");
            await StopRealtimeTranscription();
            isTranscriptionUIEnabled = false;
            UpdateTranscriptionToggleUI();
        }

        private void OnSessionStarted(object sender, SessionEventArgs e)
        {
            Dispatcher.InvokeAsync(() => {
                TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.LightGreen);
                TranscriptionStatusText.Text = "Listening";
            });
        }

        private void OnSessionStopped(object sender, SessionEventArgs e)
        {
            Dispatcher.InvokeAsync(() => {
                TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.Gray);
                TranscriptionStatusText.Text = "Stopped";
            });
        }

        private void UpdatePartialTranscription(string text)
        {
            try
            {
                FlowDocument doc = RealtimeTranscriptionDisplay.Document;

                // Find or create the partial results paragraph
                Paragraph partialPara = null;

                // Look for existing partial paragraph (last paragraph with italic text)
                if (doc.Blocks.Count > 0 && doc.Blocks.LastBlock is Paragraph lastPara)
                {
                    foreach (var inline in lastPara.Inlines)
                    {
                        if (inline is Run run && run.FontStyle == FontStyles.Italic)
                        {
                            partialPara = lastPara;
                            break;
                        }
                    }
                }

                if (partialPara == null)
                {
                    // Create new partial paragraph
                    partialPara = new Paragraph() { Margin = new Thickness(0, 2, 0, 2) };
                    doc.Blocks.Add(partialPara);
                }

                // Clear and update partial paragraph
                partialPara.Inlines.Clear();

                // Add timestamp
                Run timeRun = new Run($"[{DateTime.Now:HH:mm:ss}] ");
                timeRun.Foreground = (Brush)FindResource("TextMutedBrush");
                timeRun.FontSize = 9;  // Slightly smaller
                timeRun.FontWeight = FontWeights.Light;  // Lighter weight

                partialPara.Inlines.Add(timeRun);  // ← ADD THIS LINE!

                // Add partial text
                Run textRun = new Run(text);
                textRun.Foreground = new SolidColorBrush(Colors.LightGray);
                textRun.FontStyle = FontStyles.Italic;
                partialPara.Inlines.Add(textRun);

                // Scroll to end
                RealtimeTranscriptionDisplay.ScrollToEnd();
            }
            catch
            {
                // Silent fail
            }
        }

        private void AddFinalTranscription(string text)
        {
            try
            {
                FlowDocument doc = RealtimeTranscriptionDisplay.Document;

                // Remove any partial results paragraph
                if (doc.Blocks.Count > 0 && doc.Blocks.LastBlock is Paragraph lastPara)
                {
                    foreach (var inline in lastPara.Inlines)
                    {
                        if (inline is Run run && run.FontStyle == FontStyles.Italic)
                        {
                            doc.Blocks.Remove(lastPara);
                            break;
                        }
                    }
                }

                // Create final paragraph
                Paragraph finalPara = new Paragraph() { Margin = new Thickness(0, 2, 0, 2) };

                // Add timestamp
                Run timeRun = new Run($"[{DateTime.Now:HH:mm:ss}] ");
                timeRun.Foreground = new SolidColorBrush(Color.FromRgb(139, 128, 255)); // Soft accent
                timeRun.FontSize = 9;  // Slightly smaller
                timeRun.FontWeight = FontWeights.Light;  // Lighter weight

                finalPara.Inlines.Add(timeRun); 

                // Add final text
                Run textRun = new Run(text);
                textRun.Foreground = new SolidColorBrush(Colors.White);
                finalPara.Inlines.Add(textRun);

                doc.Blocks.Add(finalPara);

                // Update full transcription text
                fullTranscriptionText.AppendLine($"[{DateTime.Now:HH:mm:ss}] {text}");

                // Update word count
                transcriptionWordCount += text.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                TranscriptionWordCountLabel.Text = $"{transcriptionWordCount} words";

                // Scroll to end
                RealtimeTranscriptionDisplay.ScrollToEnd();
            }
            catch
            {
                // Silent fail
            }
        }

        private void UpdateTranscriptionUI()
        {
            if (isRealtimeTranscriptionActive)
            {
                TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.LightGreen);
                TranscriptionStatusText.Text = "Listening";
            }
            else
            {
                if (isTranscriptionUIEnabled)
                {
                    TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.Orange);
                    TranscriptionStatusText.Text = "Ready";
                }
                else
                {
                    TranscriptionStatusDot.Fill = new SolidColorBrush(Colors.Gray);
                    TranscriptionStatusText.Text = "Disabled";
                }
            }
        }

        private async void ClearTranscriptionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Clear the display
                FlowDocument doc = new FlowDocument();
                Paragraph para = new Paragraph();
                Run run = new Run("Transcription cleared...");
                run.Foreground = new SolidColorBrush(Colors.Gray);
                run.FontStyle = FontStyles.Italic;
                para.Inlines.Add(run);
                doc.Blocks.Add(para);
                RealtimeTranscriptionDisplay.Document = doc;

                // Reset counters
                fullTranscriptionText.Clear();
                transcriptionWordCount = 0;
                TranscriptionWordCountLabel.Text = "0 words";

                AddMessage("Yok-AI", "Transcription cleared.");
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error clearing transcription: {ex.Message}");
            }
        }

        private async void ExportTranscriptionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Check if there's any content to export
                bool hasTranscription = fullTranscriptionText.Length > 0;
                bool hasChatHistory = chatHistory.Count > 0;

                if (!hasTranscription && !hasChatHistory)
                {
                    AddMessage("Yok-AI", "No transcription or chat history to export.");
                    return;
                }

                // Create save file dialog
                Microsoft.Win32.SaveFileDialog saveDialog = new Microsoft.Win32.SaveFileDialog();
                saveDialog.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                saveDialog.DefaultExt = "txt";
                saveDialog.FileName = $"Session_Export_{DateTime.Now:yyyyMMdd_HHmmss}";

                if (saveDialog.ShowDialog() == true)
                {
                    // Create export content with header
                    StringBuilder exportContent = new StringBuilder();
                    exportContent.AppendLine("=== Yok-AI Session Export ===");
                    exportContent.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd}");
                    exportContent.AppendLine($"Session Duration: {FormatSessionDuration()}");
                    exportContent.AppendLine($"Speech Time: {FormatBilledTime(totalBilledTime)}");
                    exportContent.AppendLine($"Transcription Words: {transcriptionWordCount}");
                    exportContent.AppendLine($"Chat Messages: {chatHistory.Count}");
                    exportContent.AppendLine();

                    // Add transcription if available
                    if (hasTranscription)
                    {
                        exportContent.AppendLine("=== Live Transcription ===");
                        exportContent.AppendLine(fullTranscriptionText.ToString());
                        exportContent.AppendLine();
                    }

                    // Add chat history if available
                    if (hasChatHistory)
                    {
                        exportContent.AppendLine("=== Chat History ===");

                        foreach (var chatMsg in chatHistory)
                        {
                            // Format timestamp
                            string timestamp = chatMsg.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");

                            // Add message header
                            exportContent.AppendLine($"[{timestamp}] {chatMsg.MessageType}:");

                            // Add message content
                            exportContent.AppendLine(chatMsg.Content);

                            // Add image info if present
                            if (chatMsg.Images != null && chatMsg.Images.Count > 0)
                            {
                                exportContent.AppendLine($"   [Attached {chatMsg.Images.Count} image(s)]");
                            }

                            // Add request type info if not standard text
                            if (!string.IsNullOrEmpty(chatMsg.RequestType) && chatMsg.RequestType != "text")
                            {
                                exportContent.AppendLine($"   [Request Type: {chatMsg.RequestType}]");
                            }

                            exportContent.AppendLine(); // Blank line between messages
                        }
                    }

                    // Write to file
                    File.WriteAllText(saveDialog.FileName, exportContent.ToString());

                    // Success message
                    string itemsText = string.Join(" and ", new[]
                    {
                        hasTranscription ? "transcription" : null,
                        hasChatHistory ? "chat history" : null
                    }.Where(x => x != null));
                    
                    AddMessage("Yok-AI", $"Session {itemsText} exported to: {Path.GetFileName(saveDialog.FileName)}");
                }
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error exporting session: {ex.Message}");
            }
        }
        private async void SendToAIButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (fullTranscriptionText.Length == 0)
                {
                    AddMessage("Yok-AI", "No transcription to send to AI.");
                    return;
                }

                if (!CheckCredits())
                    return;

                string transcriptText = fullTranscriptionText.ToString();
                string prompt = "Please analyze this meeting transcription and provide a summary with key points:\n\n" + transcriptText;

                AddMessage("You", "Analyze meeting transcription");
                Border thinking = AddThinkingMessage();

                try
                {
                    string response = await SendMessageToAPI(prompt, "text");
                    ShowAiAnswer(thinking, response);
                }
                catch (Exception ex)
                {
                    RemoveThinkingMessage(thinking);
                    ShowAiError("Error analyzing transcription: ", ex);
                }
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error sending transcription to AI: {ex.Message}");
            }
        }

        #endregion


        #region Stealth Features

        private void MakeWindowStealth()
        {
            try
            {
                if (_windowHandle == IntPtr.Zero)
                {
                    _windowHandle = new WindowInteropHelper(this).Handle;
                }

                if (_windowHandle != IntPtr.Zero)
                {
                    // Make the window layered and hide from taskbar
                    int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
                    exStyle |= Utilities.NativeMethods.WS_EX_LAYERED | Utilities.NativeMethods.WS_EX_TOOLWINDOW;
                    Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);

                    // Opacity through Window.Opacity (AllowsTransparency keeps the window layered)
                    ApplyWindowAlpha();

                    // Exclude the window from capture; this also updates the title-bar badge
                    ApplyCaptureHiding();

                    // Additional window tweaks that help with release mode
                    this.ShowInTaskbar = false;
                    this.Topmost = true;
                }
            }
            catch
            {
                // Silent fail - no logs. The badge was already set by ApplyCaptureHiding (here or
                // when the window was created), so a failure in the tweaks above doesn't change it.
            }
        }

        // Add a method to call from App.xaml.cs to ensure the stealth mode is applied
        // even if something goes wrong in the window initialization
        public void ReapplyStealthMeasures()
        {
            Dispatcher.InvokeAsync(() => {
                if (_windowHandle == IntPtr.Zero)
                {
                    _windowHandle = new WindowInteropHelper(this).Handle;
                }

                if (_windowHandle != IntPtr.Zero)
                {
                    // Reapply all stealth techniques
                    int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
                    exStyle |= Utilities.NativeMethods.WS_EX_LAYERED | Utilities.NativeMethods.WS_EX_TOOLWINDOW;
                    Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);

                    // Always reapply transparency
                    ApplyWindowAlpha();

                    // Reapply display affinity
                    ApplyCaptureHiding();
                }
            });
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;

            // Remember which window was active just before Yok-AI, so hiding Yok-AI (Ctrl+Alt+Y) can hand
            // the keyboard back to exactly that app. lParam is the window losing activation.
            const int WM_ACTIVATE = 0x0006;
            if (msg == WM_ACTIVATE && (wParam.ToInt64() & 0xFFFF) != 0 && lParam != IntPtr.Zero && lParam != _windowHandle)
            {
                previousForegroundWindow = lParam;
            }

            // Keep the plain arrow everywhere on the window, including the resize edges and grip
            if (msg == Utilities.NativeMethods.WM_SETCURSOR)
            {
                Utilities.NativeMethods.SetArrowCursor();
                handled = true;
                return (IntPtr)1;
            }

            if (msg == WM_HOTKEY)
            {
                int hotkeyId = wParam.ToInt32();

                try
                {
                    switch (hotkeyId)
                    {
                        case Utilities.NativeMethods.HOTKEY_CURSOR_HIDE:
                            ToggleCursorHiding();
                            break;
                        case Utilities.NativeMethods.HOTKEY_KEYSTROKE_HIDE:
                            ToggleKeyProtection();
                            break;
                        case Utilities.NativeMethods.HOTKEY_TOGGLE_UI:
                            ToggleVisibility();
                            break;
                        case Utilities.NativeMethods.HOTKEY_CLICK_THROUGH:
                            ToggleClickThrough();
                            break;
                        case Utilities.NativeMethods.HOTKEY_SCREEN_CAPTURE:
                            CaptureScreen();
                            break;
                        
                        case Utilities.NativeMethods.HOTKEY_EMERGENCY_EXIT:
                            if (screenshotBuffer.Count > 0)
                            {
                                ExitScreenshotMode();
                            }
                            else
                            {
                                // Mark it now: Window_Closing must not rely on Ctrl+Alt+X still being held
                                isEmergencyExit = true;
                                this.Close();
                                System.Windows.Application.Current.Shutdown();
                            }
                            break;
                    }

                    handled = true;
                }
                catch (Exception ex)
                {
                    AddMessage("Yok-AI", $"Error processing hotkey: {ex.Message}");
                }
            }

            return IntPtr.Zero;
        }
        private void RegisterAllHotkeys()
        {
            // Unregister any existing hotkeys first
            UnregisterAllHotkeys();

            // Register hotkeys with system; name any combo another app already owns.
            uint mods = Utilities.NativeMethods.MOD_CONTROL | Utilities.NativeMethods.MOD_ALT;
            var hotkeys = new (int id, uint vk, string label)[]
            {
                (Utilities.NativeMethods.HOTKEY_TOGGLE_UI, Utilities.NativeMethods.VK_Y, "Ctrl+Alt+Y"),
                (Utilities.NativeMethods.HOTKEY_SCREEN_CAPTURE, Utilities.NativeMethods.VK_C, "Ctrl+Alt+C"),
                (Utilities.NativeMethods.HOTKEY_EMERGENCY_EXIT, Utilities.NativeMethods.VK_X, "Ctrl+Alt+X"),
                (Utilities.NativeMethods.HOTKEY_KEYSTROKE_HIDE, (uint)'K', "Ctrl+Alt+K"),
                (Utilities.NativeMethods.HOTKEY_CLICK_THROUGH, Utilities.NativeMethods.VK_T, "Ctrl+Alt+T"),
                (Utilities.NativeMethods.HOTKEY_CURSOR_HIDE, (uint)'H', "Ctrl+Alt+H"),
            };
            var failed = new List<string>();
            foreach (var h in hotkeys)
            {
                bool ok = Utilities.NativeMethods.RegisterHotKey(_windowHandle, h.id, mods, h.vk);
                if (!ok) failed.Add(h.label);
                if (h.id == Utilities.NativeMethods.HOTKEY_CLICK_THROUGH) clickThroughHotkeyRegistered = ok;
            }
            if (failed.Count > 0)
            {
                AddMessage("Yok-AI", "Warning: " + string.Join(", ", failed) + " could not be registered; another app is already using " + (failed.Count == 1 ? "it." : "them."));
            }
        }

        private void UnregisterAllHotkeys()
        {
            // Unregister all hotkeys
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_TOGGLE_UI);
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_SCREEN_CAPTURE);
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_EMERGENCY_EXIT);
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_KEYSTROKE_HIDE);
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_CLICK_THROUGH);
            Utilities.NativeMethods.UnregisterHotKey(_windowHandle, Utilities.NativeMethods.HOTKEY_CURSOR_HIDE);
        }

        #endregion

        #region UI Visibility

        private Size sizeBeforeHide;

        private void ToggleVisibility()
        {
            isMinimized = !isMinimized;

            if (isMinimized)
            {
                // Remember the size so showing it again restores what the user had
                sizeBeforeHide = new Size(this.ActualWidth, this.ActualHeight);

                // Shrink to minimal presence but still accessible
                this.Width = 5;
                this.Height = 5;

                // Make almost transparent with blur
                MainBorder.Effect = new BlurEffect { Radius = 1 };
                MainBorder.Opacity = 0.05;

                // The shrunk window is still a real window. If it kept keyboard focus, everything the
                // user types would vanish into an invisible box. Hand focus back to the app below.
                Keyboard.ClearFocus();
                if (Utilities.NativeMethods.GetForegroundWindow() == _windowHandle)
                {
                    Utilities.NativeMethods.ActivateWindowBelow(_windowHandle, previousForegroundWindow);
                }
            }
            else
            {
                // Restore the size it had before it was hidden
                this.Width = sizeBeforeHide.Width > 50 ? sizeBeforeHide.Width : 480;
                this.Height = sizeBeforeHide.Height > 50 ? sizeBeforeHide.Height : 700;
                MainBorder.Effect = null;
                MainBorder.Opacity = 1;
            }
        }
        #endregion

        #region Keystroke & Cursor Hiding


        // Toggle cursor hiding
        private void ToggleCursorHiding()
        {
            // Just call keyboard hiding instead
            ToggleKeyProtection();
            AddMessage("Yok-AI", "Ctrl+Alt+H does the same as Ctrl+Alt+K (hide keystrokes).");
        }

        // Toggle enhanced key protection mode
        private void ToggleKeyProtection()
        {
            // Toggle the protection state
            isEnhancedKeyProtectionActive = !isEnhancedKeyProtectionActive;

            // Ensure we have a keyboard hook installed regardless of mode
            if (keyboardHookId == IntPtr.Zero)
            {
                keyboardProc = UnifiedKeyboardHook;
                keyboardHookId = SetHook(keyboardProc);
            }

            // Apply visual indicators based on state
            if (isEnhancedKeyProtectionActive)
            {
                // Visual indicator that protection is active
                UserInput.Background = (SolidColorBrush)FindResource("AccentSoftBrush");

                // Focus the appropriate input field based on current mode, but with a slight delay
                Dispatcher.InvokeAsync(() => {
                    UserInput.Focus();
                }, DispatcherPriority.Background);

                AddMessage("Yok-AI", "Keystroke protection on: what you type in Yok-AI's message box is hidden from keyboard hooks that started before Yok-AI. Keyloggers started later can still see keys, so use the on-screen keyboard (Keyboard button) for anything secret.");
            }
            else
            {
                // Reset visual indicators
                UserInput.Background = (SolidColorBrush)FindResource("BackgroundLightBrush");

                AddMessage("Yok-AI", "Enhanced keyboard protection deactivated. Basic protection still active.");
            }
        }
        
        // Set keyboard hook for all input protection
        private IntPtr SetHook(Utilities.NativeMethods.LowLevelKeyboardProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return Utilities.NativeMethods.SetWindowsHookEx(Utilities.NativeMethods.WH_KEYBOARD_LL, proc,
                    Utilities.NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        // Enhanced unified keyboard hook callback
        private IntPtr UnifiedKeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                Key key = KeyInterop.KeyFromVirtualKey(vkCode);

                // Read the real keyboard state: WPF's Keyboard.Modifiers can be stale inside a
                // low-level hook, especially while Yok-AI is not the foreground app.
                bool ctrlDown = Utilities.NativeMethods.IsCtrlDown;
                bool altDown = Utilities.NativeMethods.IsAltDown;

                // Check if this is the Ctrl+Alt+K hotkey combination
                bool isCtrlAltK = ctrlDown && altDown && key == Key.K;

                // ALWAYS handle Ctrl+Alt+K toggle hotkey first, regardless of any other conditions
                if (isCtrlAltK && wParam.ToInt32() == Utilities.NativeMethods.WM_KEYDOWN)
                {
                    // Process the toggle directly
                    Dispatcher.BeginInvoke(new Action(() => {
                        ToggleKeyProtection();
                    }));

                    // Always intercept this keystroke
                    return (IntPtr)1;
                }

                // Safety net for click-through: if another app owns Ctrl+Alt+T, RegisterHotKey failed and
                // WM_HOTKEY never arrives, so while click-through is on (when nothing in Yok-AI can be
                // clicked) catch Ctrl+Alt+T here instead. Without this the user would be stuck.
                if (isClickThrough && !clickThroughHotkeyRegistered
                    && ctrlDown && altDown && key == Key.T
                    && wParam.ToInt32() == Utilities.NativeMethods.WM_KEYDOWN)
                {
                    Dispatcher.BeginInvoke(new Action(() => {
                        if (isClickThrough) ToggleClickThrough();
                    }));
                    return (IntPtr)1;
                }

                // Handle other Ctrl+Alt hotkeys
                bool isCtrlAlt = ctrlDown && altDown;

                if (isCtrlAlt && appHotkeys.Contains(key) && key != Key.K) // Skip K as we handled it above
                {
                    // Let other hotkeys through to the WndProc handler
                    return Utilities.NativeMethods.CallNextHookEx(keyboardHookId, nCode, wParam, lParam);
                }

                // Enhanced protection mode: swallow only plain typing that is really going into
                // Yok-AI's visible message box. Everything else (other apps, a hidden Yok-AI,
                // shortcuts, Alt+Tab, Win, Esc, F-keys) always passes through untouched, so the
                // keyboard can never get "stuck" on Yok-AI.
                if (isEnhancedKeyProtectionActive
                    && wParam.ToInt32() == Utilities.NativeMethods.WM_KEYDOWN
                    && !ctrlDown && !altDown && !Utilities.NativeMethods.IsWinDown
                    && IsTypingIntoYokAi())
                {
                    // Shift, Caps Lock and the like just pass through. They don't type anything, and
                    // Shift may be pressed between an accent (dead key) and its letter, as in ' + Shift+E = É.
                    if (Utilities.NativeMethods.IsModifierOrLockKey((uint)vkCode))
                        return Utilities.NativeMethods.CallNextHookEx(keyboardHookId, nCode, wParam, lParam);

                    // Enter sends the message
                    if (key == Key.Enter && !Utilities.NativeMethods.IsShiftDown)
                    {
                        hasPendingDeadKey = false;
                        Dispatcher.BeginInvoke(new Action(() => {
                            SendMessageAndClearFocus();
                        }));
                        return (IntPtr)1;
                    }

                    // Backspace, Delete and Left/Right: edit the text ourselves
                    if (IsProtectedEditKey(key))
                    {
                        hasPendingDeadKey = false; // like Windows: Backspace cancels a waiting accent
                        Dispatcher.Invoke(() => {
                            ProcessKeyForTextBox(key);
                        });
                        return (IntPtr)1;
                    }

                    // Any key that types a character: turn it into text with the user's own keyboard
                    // layout, Shift and Caps Lock (so Urdu, symbols and capitals all come out right),
                    // type it ourselves and block it for everything else.
                    uint scanCode = (uint)Marshal.ReadInt32(lParam, 4);
                    bool isDeadKey;
                    string text = Utilities.NativeMethods.TranslateKeyToText((uint)vkCode, scanCode, out isDeadKey);

                    if (hasPendingDeadKey && (isDeadKey || text != null))
                    {
                        // An accent typed just before: combine it with this key (' then e gives é,
                        // ' then s gives 's), exactly as Windows would.
                        hasPendingDeadKey = false;
                        text = Utilities.NativeMethods.ComposeDeadKey(pendingDeadVk, pendingDeadScanCode, pendingDeadKeyState,
                                                                      (uint)vkCode, scanCode) ?? text;
                    }
                    else if (isDeadKey)
                    {
                        // An accent key (US-International, French, German...): remember it and wait for the next key
                        hasPendingDeadKey = true;
                        pendingDeadVk = (uint)vkCode;
                        pendingDeadScanCode = scanCode;
                        pendingDeadKeyState = Utilities.NativeMethods.CurrentKeyState();
                        return (IntPtr)1;
                    }

                    if (!string.IsNullOrEmpty(text))
                    {
                        Dispatcher.Invoke(() => {
                            if (UserInput.IsFocused) InsertTextAtCaret(UserInput, text);
                        });
                        return (IntPtr)1;
                    }

                    // Anything else (Up/Down, Home/End...) goes to the message box normally
                    hasPendingDeadKey = false;
                }
                else if ((wParam.ToInt32() == Utilities.NativeMethods.WM_KEYDOWN || wParam.ToInt32() == WM_SYSKEYDOWN)
                         && !Utilities.NativeMethods.IsModifierOrLockKey((uint)vkCode))
                {
                    // Typing somewhere else, or a shortcut: forget any accent waiting from before
                    hasPendingDeadKey = false;
                }
            }

            // For all other cases, pass the keystroke normally
            return Utilities.NativeMethods.CallNextHookEx(keyboardHookId, nCode, wParam, lParam);
        }

        // Accent (dead key) typed under keystroke protection, waiting to be combined with the next key
        private const int WM_SYSKEYDOWN = 0x0104;
        private bool hasPendingDeadKey = false;
        private uint pendingDeadVk, pendingDeadScanCode;
        private byte[] pendingDeadKeyState;

        /// <summary>
        /// True only when the user is really typing into Yok-AI: its window is the foreground window
        /// (checked with Windows itself, not WPF's IsActive), it is not shrunk/hidden with Ctrl+Alt+Y,
        /// and the message box has keyboard focus.
        /// </summary>
        private bool IsTypingIntoYokAi()
        {
            return !isMinimized
                && this.IsVisible
                && _windowHandle != IntPtr.Zero
                && Utilities.NativeMethods.GetForegroundWindow() == _windowHandle
                && UserInput.IsKeyboardFocused;
        }

        /// <summary>Editing keys that keystroke protection handles itself (via ProcessKeyForTextBox).</summary>
        private static bool IsProtectedEditKey(Key key)
        {
            if (key == Key.Back || key == Key.Delete) return true;

            // Shift+Left/Right selects text: let the text box handle that the normal way
            if (key == Key.Left || key == Key.Right) return !Utilities.NativeMethods.IsShiftDown;

            return false;
        }
        
        // Process keys directly for our active text box
        private void ProcessKeyForTextBox(Key key)
        {

            // Only proceed if main input has focus
            if (!UserInput.IsFocused) return;

            // Get the active textbox
            TextBox activeTextBox = UserInput;

            try
            {
                // Handle different key types
                if (key >= Key.A && key <= Key.Z)
                {
                    // Handle letters
                    bool isShift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                    char c = isShift ? (char)('A' + (key - Key.A)) : (char)('a' + (key - Key.A));
                    InsertTextAtCaret(activeTextBox, c.ToString());
                }
                else if (key >= Key.D0 && key <= Key.D9)
                {
                    // Handle number keys
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                    {
                        // Shift+number keys for symbols
                        char[] shiftSymbols = { ')', '!', '@', '#', '$', '%', '^', '&', '*', '(' };
                        InsertTextAtCaret(activeTextBox, shiftSymbols[key - Key.D0].ToString());
                    }
                    else
                    {
                        // Regular number keys
                        InsertTextAtCaret(activeTextBox, (key - Key.D0).ToString());
                    }
                }
                else if (key >= Key.NumPad0 && key <= Key.NumPad9)
                {
                    // Handle numpad keys
                    InsertTextAtCaret(activeTextBox, (key - Key.NumPad0).ToString());
                }
                else
                {
                    // Handle special keys
                    switch (key)
                    {
                        case Key.Space:
                            InsertTextAtCaret(activeTextBox, " ");
                            break;
                        case Key.Back:
                            HandleBackspace(activeTextBox);
                            break;
                        case Key.Delete:
                            HandleDelete(activeTextBox);
                            break;
                        case Key.Left:
                            // With text selected, Left jumps to the start of the selection (like a normal text box)
                            if (activeTextBox.SelectionLength > 0)
                                activeTextBox.CaretIndex = activeTextBox.SelectionStart;
                            else if (activeTextBox.CaretIndex > 0)
                                activeTextBox.CaretIndex--;
                            break;
                        case Key.Right:
                            // With text selected, Right jumps to the end of the selection
                            if (activeTextBox.SelectionLength > 0)
                                activeTextBox.CaretIndex = activeTextBox.SelectionStart + activeTextBox.SelectionLength;
                            else if (activeTextBox.CaretIndex < activeTextBox.Text.Length)
                                activeTextBox.CaretIndex++;
                            break;


                        case Key.Enter:
                            // Special handling for Enter key (always UserInput now)
                            if (Keyboard.Modifiers == ModifierKeys.Control)
                            {
                                // Ctrl+Enter - insert newline
                                InsertTextAtCaret(activeTextBox, "\n");
                            }
                            else if (Keyboard.Modifiers == ModifierKeys.None)
                            {
                                // Plain Enter - send message and move focus out
                                SendMessageAndClearFocus();
                            }
                            else
                            {
                                // Other modifiers - just add a newline
                                InsertTextAtCaret(activeTextBox, "\n");
                            }
                            break;

                        case Key.OemPeriod:
                            InsertTextAtCaret(activeTextBox, (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? ">" : ".");
                            break;
                        case Key.OemComma:
                            InsertTextAtCaret(activeTextBox, (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? "<" : ",");
                            break;
                        case Key.OemSemicolon:
                            InsertTextAtCaret(activeTextBox, (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? ":" : ";");
                            break;
                        case Key.OemQuestion:
                            InsertTextAtCaret(activeTextBox, (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? "?" : "/");
                            break;
                            // Add handling for more special keys as needed
                    }
                }
            }
            catch
            {
                // Silent fail
            }
        }

        // Helper method to send message and clear focus
        private void SendMessageAndClearFocus()
        {
            // Send the message
            SendMessage();

            // Clear focus by focusing on a non-input element
            Dispatcher.InvokeAsync(() => {
                ChatScrollViewer.Focus(); // Move focus to chat scroll viewer to clear any textbox focus
            });
        }

        // These helpers type and delete for keystroke protection and the on-screen keyboard, so they
        // must behave like a normal text box: typing over selected text replaces it, and Backspace or
        // Delete with text selected removes the whole selection, not just one character.

        // Removes the selected text (if any). Returns true if something was selected.
        private static bool DeleteSelection(TextBox textBox)
        {
            int length = textBox.SelectionLength;
            if (length <= 0) return false;

            int start = textBox.SelectionStart;
            textBox.Text = textBox.Text.Remove(start, length);
            textBox.CaretIndex = start;
            return true;
        }

        // Inserts text at the caret, replacing the selected text if there is any
        private void InsertTextAtCaret(TextBox textBox, string text)
        {
            DeleteSelection(textBox);
            int caretIndex = textBox.CaretIndex;
            textBox.Text = textBox.Text.Insert(caretIndex, text);
            textBox.CaretIndex = caretIndex + text.Length;
        }

        // Backspace: removes the selection, or the character before the caret
        private void HandleBackspace(TextBox textBox)
        {
            if (DeleteSelection(textBox)) return;

            int caretIndex = textBox.CaretIndex;
            if (caretIndex > 0)
            {
                textBox.Text = textBox.Text.Remove(caretIndex - 1, 1);
                textBox.CaretIndex = caretIndex - 1;
            }
        }

        // Delete: removes the selection, or the character after the caret
        private void HandleDelete(TextBox textBox)
        {
            if (DeleteSelection(textBox)) return;

            int caretIndex = textBox.CaretIndex;
            if (caretIndex < textBox.Text.Length)
            {
                textBox.Text = textBox.Text.Remove(caretIndex, 1);
                textBox.CaretIndex = caretIndex;
            }
        }

        #endregion

        #region Screen Capture
        private async void CaptureScreen()
        {
            // Unified screenshot capture - call the same method as button
            await CaptureScreenWithThumbnail();
        }

        private void AddScreenshotThumbnail(int screenshotNumber)
        {
            // Create a special bubble for screenshot thumbnails
            Border thumbnailBubble = new Border
            {
                Background = (SolidColorBrush)FindResource("BackgroundLightBrush"),
                BorderBrush = (SolidColorBrush)FindResource("BorderDarkBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(50, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                MaxWidth = 300
            };

            StackPanel contentPanel = new StackPanel();

            // Add screenshot icon and text
            StackPanel thumbnailContent = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            TextBlock iconText = new TextBlock
            {
                Text = "",
                FontFamily = (FontFamily)FindResource("IconFont"),
                Foreground = (SolidColorBrush)FindResource("AccentBlueBrush"),
                FontSize = 14,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBlock screenshotText = new TextBlock
            {
                Text = $"Screenshot {screenshotNumber} captured",
                Foreground = (SolidColorBrush)FindResource("TextPrimaryBrush"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center
            };

            thumbnailContent.Children.Add(iconText);
            thumbnailContent.Children.Add(screenshotText);
            contentPanel.Children.Add(thumbnailContent);

            thumbnailBubble.Child = contentPanel;

            // Add to chat container
            ChatBubbleContainer.Children.Add(thumbnailBubble);
            ScrollToBottom();
        }
        // Capture screen and convert to base64
        private string CaptureScreenToBase64()
        {
            try
            {
                // Physical pixels. SystemParameters.PrimaryScreenWidth/Height are WPF units, which are
                // smaller than pixels with display scaling above 100%, so only part of the screen was captured.
                int screenWidth = Utilities.NativeMethods.GetSystemMetrics(Utilities.NativeMethods.SM_CXSCREEN);
                int screenHeight = Utilities.NativeMethods.GetSystemMetrics(Utilities.NativeMethods.SM_CYSCREEN);
                if (screenWidth <= 0 || screenHeight <= 0)
                {
                    screenWidth = (int)System.Windows.SystemParameters.PrimaryScreenWidth;
                    screenHeight = (int)System.Windows.SystemParameters.PrimaryScreenHeight;
                }

                using (var bitmap = new DrawingBitmap(
                    (int)screenWidth,
                    (int)screenHeight,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (var graphics = DrawingGraphics.FromImage(bitmap))
                    {
                        graphics.CopyFromScreen(
                            0, 0,
                            0, 0,
                            new DrawingSize((int)screenWidth, (int)screenHeight),
                            System.Drawing.CopyPixelOperation.SourceCopy);
                    }

                    // Convert to base64
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        byte[] imageBytes = ms.ToArray();
                        return Convert.ToBase64String(imageBytes);
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Error capturing screenshot: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region Voice Capture

        // Initialize audio capture for system audio
        private void InitializeAudioCapture()
        {
            try
            {
                audioCapture = new WasapiLoopbackCapture();
                audioCapture.DataAvailable += OnAudioDataAvailable;
            }
            catch (Exception ex)
            {
                AddMessage("Yok-AI", $"Failed to initialize audio capture: {ex.Message}");
            }
        }
        
        #endregion


        #region Context Management

        // File operations for contexts
        private void SaveContextToFile(string name, string context)
        {
            try
            {
                string filePath = Path.Combine(AppDataPath, $"context_{name}.dat");

                // Ensure directory exists
                if (!Directory.Exists(AppDataPath))
                {
                    Directory.CreateDirectory(AppDataPath);
                }

                string encryptedContext = EncryptString(context);
                File.WriteAllText(filePath, encryptedContext);
            }
            catch
            {
                // Silent fail
            }
        }

        private string LoadContextFromFile(string name)
        {
            try
            {
                string filePath = Path.Combine(AppDataPath, $"context_{name}.dat");
                if (File.Exists(filePath))
                {
                    string encryptedContext = File.ReadAllText(filePath);
                    return DecryptString(encryptedContext);
                }
            }
            catch
            {
                // Silent fail
            }

            return null;
        }

        #endregion

        #region Utility Methods


        // Local data is encrypted with Windows DPAPI: only this Windows user on this PC can read it.
        private static readonly byte[] LocalEntropy = Encoding.UTF8.GetBytes("YokAI-local-v1");

        private string EncryptString(string plainText)
        {
            byte[] data = ProtectedData.Protect(Encoding.UTF8.GetBytes(plainText), LocalEntropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(data);
        }

        private string DecryptString(string cipherText)
        {
            byte[] data = ProtectedData.Unprotect(Convert.FromBase64String(cipherText), LocalEntropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }

        #endregion

        #region Message Display

        // Add a message to the chat history with bubble formatting
        private void AddMessage(string messageType, string message)
        {
            if (messageType == "Debug" && !aiSettings.ShowDebugMessages) return;
            Dispatcher.InvokeAsync(() =>
            {
                CreateMessageBubble(messageType, message, false);
            });
        }

        /// <summary>A Yok-AI message with one button under the text (for example "Sign in to Claude").</summary>
        private void AddActionMessage(string message, string buttonText, string toolTip, Action onClick)
        {
            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    var bubble = new Border { Style = GetBubbleStyle("Yok-AI") };
                    var panel = new StackPanel();
                    panel.Children.Add(CreateSelectableTextBox(message, GetTextColor("Yok-AI"), 12));

                    var button = new Button
                    {
                        Content = buttonText,
                        Style = (Style)FindResource("SmallActionButtonStyle"),
                        Margin = new Thickness(0, 6, 0, 2),
                        ToolTip = toolTip
                    };
                    button.Click += (s, e) => onClick();
                    panel.Children.Add(button);

                    bubble.Child = panel;
                    ChatBubbleContainer.Children.Add(bubble);
                    ScrollToBottom();
                }
                catch
                {
                    CreateSimpleFallbackBubble("Yok-AI", message);
                }
            });
        }

        // Core method to create message bubbles
        private void CreateMessageBubble(string messageType, string message, bool isFormatted = false)
        {
            try
            {
                // Get bubble style and text color
                Style bubbleStyle = GetBubbleStyle(messageType);
                SolidColorBrush textColor = GetTextColor(messageType);

                // Create the bubble container
                Border bubble = new Border
                {
                    Style = bubbleStyle
                };

                // Create content container
                StackPanel contentPanel = new StackPanel();

                // Handle formatted content or regular text
                if (isFormatted)
                {
                    CreateFormattedContent(contentPanel, message, textColor, "");
                }
                else
                {
                    // Regular text content - use RichTextBox for text selection
                    RichTextBox messageText = CreateSelectableTextBox(message, textColor,
                        string.Equals(messageType, "debug", StringComparison.OrdinalIgnoreCase) ? 8 : 12);

                    // Center align debug messages within the content panel
                    if (messageType.ToLower() == "debug")
                    {
                        messageText.HorizontalAlignment = HorizontalAlignment.Center;
                    }

                    contentPanel.Children.Add(messageText);
                }

                bubble.Child = contentPanel;

                // Add to chat container
                ChatBubbleContainer.Children.Add(bubble);

                // Auto-scroll to bottom
                ScrollToBottom();
            }
            catch (Exception ex)
            {
                // Fallback to simple text if bubble creation fails
                CreateSimpleFallbackBubble(messageType, message);
            }
        }

        // Helper method to determine bubble style
        private Style GetBubbleStyle(string messageType)
        {
            switch (messageType?.ToLower())
            {
                case "user":
                    return (Style)FindResource("UserBubbleStyle");
                case "ai":
                    return (Style)FindResource("AIBubbleStyle");
                case "debug":
                default:
                    return (Style)FindResource("DebugBubbleStyle");
            }
        }

        // Helper method to determine text color
        private SolidColorBrush GetTextColor(string messageType)
        {
            switch (messageType?.ToLower())
            {
                case "user":
                    return new SolidColorBrush(Colors.White);
                case "ai":
                    return new SolidColorBrush(Colors.White);
                case "debug":
                default:
                    return new SolidColorBrush(Color.FromRgb(184, 190, 202));
            }
        }

        // Helper method to scroll to bottom
        private void ScrollToBottom()
        {
            ChatScrollViewer.ScrollToEnd();
            ChatScrollViewer.UpdateLayout();
        }

        // Fallback method for error cases
        private void CreateSimpleFallbackBubble(string sender, string message)
        {
            try
            {
                Border fallbackBubble = new Border
                {
                    Background = (SolidColorBrush)FindResource("BackgroundLightBrush"),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(8, 4, 60, 4),
                    HorizontalAlignment = HorizontalAlignment.Left
                };

                string displayText = string.IsNullOrEmpty(sender) ? message : $"{sender}: {message}";
                RichTextBox fallbackText = CreateSelectableTextBox(displayText,
                    (SolidColorBrush)FindResource("TextPrimaryBrush"), 12);

                fallbackBubble.Child = fallbackText;
                ChatBubbleContainer.Children.Add(fallbackBubble);
                ScrollToBottom();
            }
            catch
            {
                // Ultimate fallback - do nothing to prevent crashes
            }
        }

        // Add a formatted message to the chat history with code highlighting
        private void AddFormattedMessage(string messageType, string message)
        {
            Dispatcher.InvokeAsync(() =>
            {
                CreateMessageBubble(messageType, message, true);
            });
        }

        // Blue function - for prompts going TO the AI
        private void AddPromptMessage(string promptText)
        {
            Dispatcher.InvokeAsync(() =>
            {
                // Create blue bubble (right-aligned, user style)
                Border bubble = new Border
                {
                    Style = (Style)FindResource("UserBubbleStyle")
                };

                RichTextBox messageText = CreateSelectableTextBox(promptText,
                    new SolidColorBrush(Colors.White), 12);
                bubble.Child = messageText;

                ChatBubbleContainer.Children.Add(bubble);
                ScrollToBottom();
            });
        }

        // Dark function - for responses coming FROM the AI  
        private void AddResponseMessage(string responseText)
        {
            Dispatcher.InvokeAsync(() =>
            {
                string messageId = "ai_" + Guid.NewGuid().ToString("N").Substring(0, 8);

                Border bubble = new Border
                {
                    Style = (Style)FindResource("AIBubbleStyle")
                };

                StackPanel contentPanel = new StackPanel();
                CreateFormattedContent(contentPanel, responseText, new SolidColorBrush(Colors.White), messageId);

                bubble.Child = contentPanel;
                ChatBubbleContainer.Children.Add(bubble);
                ScrollToBottom();
            });
        }

        // Helper method to extract code blocks from message
        private MarkdownContent ParseMarkdownContent(string message)
        {
            var content = new MarkdownContent();
            var parts = new List<MarkdownPart>();

            int pos = 0;

            while (pos < message.Length)
            {
                // Find code blocks first
                int codeStart = message.IndexOf("```", pos);

                if (codeStart >= 0)
                {
                    // Add text before code block
                    if (codeStart > pos)
                    {
                        string textBeforeCode = message.Substring(pos, codeStart - pos);
                        parts.AddRange(ParseTextMarkdown(textBeforeCode));
                    }

                    // Find code block end. No closing ``` (for example an answer cut off by the token
                    // limit): the rest of the message is the code block, instead of being dropped.
                    int codeEnd = message.IndexOf("```", codeStart + 3);
                    bool closed = codeEnd > codeStart;
                    string codeContent = closed
                        ? message.Substring(codeStart + 3, codeEnd - codeStart - 3)
                        : message.Substring(codeStart + 3);

                    // Skip language specifier
                    int newlinePos = codeContent.IndexOf('\n');
                    if (newlinePos >= 0 && newlinePos < 20)
                    {
                        codeContent = codeContent.Substring(newlinePos + 1);
                    }

                    if (codeContent.Trim().Length > 0)
                        parts.Add(new MarkdownPart { Type = "code", Content = codeContent.Trim() });

                    if (!closed) break;
                    pos = codeEnd + 3;
                }
                else
                {
                    // No more code blocks, parse remaining text
                    string remainingText = message.Substring(pos);
                    parts.AddRange(ParseTextMarkdown(remainingText));
                    break;
                }
            }

            content.Parts = parts;
            return content;
        }

        private List<MarkdownPart> ParseTextMarkdown(string text)
        {
            var parts = new List<MarkdownPart>();
            var lines = text.Split('\n');

            foreach (string line in lines)
            {
                string trimmedLine = line.Trim();

                if (string.IsNullOrEmpty(trimmedLine))
                {
                    parts.Add(new MarkdownPart { Type = "paragraph", Content = "" });
                    continue;
                }

                // Headers
                if (trimmedLine.StartsWith("### "))
                {
                    parts.Add(new MarkdownPart { Type = "h3", Content = trimmedLine.Substring(4) });
                }
                else if (trimmedLine.StartsWith("## "))
                {
                    parts.Add(new MarkdownPart { Type = "h2", Content = trimmedLine.Substring(3) });
                }
                else if (trimmedLine.StartsWith("# "))
                {
                    parts.Add(new MarkdownPart { Type = "h1", Content = trimmedLine.Substring(2) });
                }
                // Lists
                else if (trimmedLine.StartsWith("- ") || trimmedLine.StartsWith("* "))
                {
                    parts.Add(new MarkdownPart { Type = "list", Content = trimmedLine.Substring(2) });
                }
                else if (Regex.IsMatch(trimmedLine, @"^\d+\.\s"))
                {
                    Match number = Regex.Match(trimmedLine, @"^(\d+)\.\s");
                    string listContent = trimmedLine.Substring(number.Length);
                    parts.Add(new MarkdownPart { Type = "numbered-list", Content = listContent, Number = number.Groups[1].Value });
                }
                // Regular paragraph with inline formatting
                else
                {
                    parts.Add(new MarkdownPart { Type = "paragraph", Content = trimmedLine });
                }
            }

            return parts;
        }
        // Helper method to create formatted content with code blocks
        private void CreateFormattedContent(StackPanel container, string message, SolidColorBrush textColor, string messageId = "")
        {
            var markdownContent = ParseMarkdownContent(message);

            foreach (var part in markdownContent.Parts)
            {
                switch (part.Type)
                {
                    case "h1":
                        container.Children.Add(CreateHeading(part.Content, 18, textColor));
                        break;
                    case "h2":
                        container.Children.Add(CreateHeading(part.Content, 16, textColor));
                        break;
                    case "h3":
                        container.Children.Add(CreateHeading(part.Content, 14, textColor));
                        break;
                    case "list":
                        container.Children.Add(CreateListItem(part.Content, textColor, "•"));
                        break;
                    case "numbered-list":
                        container.Children.Add(CreateListItem(part.Content, textColor, part.Number + "."));
                        break;
                    case "code":
                        container.Children.Add(CreateCodeBlock(part.Content));
                        break;
                    case "paragraph":
                        if (!string.IsNullOrEmpty(part.Content))
                        {
                            container.Children.Add(CreateFormattedParagraph(part.Content, textColor));
                        }
                        else
                        {
                            container.Children.Add(CreateSpacing());
                        }
                        break;
                }
            }

            // Add reply button for AI messages
            if (!string.IsNullOrEmpty(messageId) && !messageId.StartsWith("user_") && !messageId.StartsWith("debug_"))
            {
                container.Children.Add(CreateReplyButton(messageId, message));
            }

            // Fallback if no parts were created
            if (container.Children.Count == 0)
            {
                container.Children.Add(CreateSelectableTextBox(message, textColor, 12));
            }
        }

        private RichTextBox CreateHeading(string text, double fontSize, SolidColorBrush textColor)
        {
            RichTextBox richTextBox = new RichTextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                FontSize = fontSize,
                Foreground = textColor,
                Cursor = Cursors.Arrow,
                Margin = new Thickness(0, 8, 0, 4),
                Padding = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(0);

            Paragraph para = new Paragraph();
            para.Margin = new Thickness(0);

            Run run = new Run(text);
            run.FontWeight = FontWeights.Bold;
            para.Inlines.Add(run);

            doc.Blocks.Add(para);
            richTextBox.Document = doc;

            return richTextBox;
        }

        private RichTextBox CreateListItem(string text, SolidColorBrush textColor, string bullet)
        {
            RichTextBox richTextBox = new RichTextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                FontSize = 12,
                Foreground = textColor,
                Cursor = Cursors.Arrow,
                Margin = new Thickness(16, 2, 0, 2),
                Padding = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(0);

            Paragraph para = new Paragraph();
            para.Margin = new Thickness(0);

            // Add bullet ("•" for a list, the item's own number for a numbered list)
            Run bulletRun = new Run(bullet + " ");
            bulletRun.Foreground = textColor;
            para.Inlines.Add(bulletRun);

            // Add formatted text
            para.Inlines.AddRange(ParseInlineFormatting(text, textColor));

            doc.Blocks.Add(para);
            richTextBox.Document = doc;

            return richTextBox;
        }

        private RichTextBox CreateFormattedParagraph(string text, SolidColorBrush textColor)
        {
            RichTextBox richTextBox = new RichTextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                FontSize = 12,
                Foreground = textColor,
                Cursor = Cursors.Arrow,
                Margin = new Thickness(0, 2, 0, 6),
                Padding = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(0);

            Paragraph para = new Paragraph();
            para.Margin = new Thickness(0);
            para.Inlines.AddRange(ParseInlineFormatting(text, textColor));

            doc.Blocks.Add(para);
            richTextBox.Document = doc;

            return richTextBox;
        }

        private Border CreateCodeBlock(string code)
        {
            Border codeContainer = new Border
            {
                Background = (SolidColorBrush)FindResource("BackgroundDarkBrush"),
                BorderBrush = (SolidColorBrush)FindResource("BorderDarkBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 4, 0, 8)
            };

            RichTextBox codeText = CreateSelectableTextBox(code,
                new SolidColorBrush(Color.FromRgb(214, 222, 235)), 11);
            codeText.FontFamily = new FontFamily("Cascadia Mono, Consolas");
            codeText.Margin = new Thickness(0);

            codeContainer.Child = codeText;
            return codeContainer;
        }

        private UIElement CreateSpacing()
        {
            return new Border { Height = 8 };
        }

        private Border CreateReplyButton(string messageId, string messageContent)
        {
            // A quiet row of actions under an AI answer
            Border buttonContainer = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-6, 4, 0, 0),
                Background = Brushes.Transparent
            };

            StackPanel buttonPanel = new StackPanel { Orientation = Orientation.Horizontal };

            Button replyButton = CreateBubbleActionButton("", "Reply",
                "Ask a follow-up about this answer");
            Button focusButton = CreateBubbleActionButton("", "Focus",
                "Show only this answer in a small window (Esc to go back)");

            // Store message content for reply functionality
            if (!messageContentMap.ContainsKey(messageId))
            {
                string cleanContent = CleanMessageForReply(messageContent);
                messageContentMap[messageId] = cleanContent;
            }

            replyButton.Tag = messageId;
            replyButton.Click += ReplyButton_Click;

            focusButton.Tag = messageId;
            focusButton.Click += FocusButton_Click;

            buttonPanel.Children.Add(replyButton);
            buttonPanel.Children.Add(focusButton);

            buttonContainer.Child = buttonPanel;
            return buttonContainer;
        }

        private Button CreateBubbleActionButton(string glyph, string label, string toolTip)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = (FontFamily)FindResource("IconFont"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });

            return new Button
            {
                Style = (Style)FindResource("BubbleActionButtonStyle"),
                Content = content,
                ToolTip = toolTip
            };
        }

        // The whole answer, so a reply about any part of it ("explain step 4") has that part as context.
        // Only the preview bar above the message box is shortened (EnterReplyMode).
        private string CleanMessageForReply(string content)
        {
            return (content ?? "").Trim();
        }

        // Bold **x**, italic *x* and inline code `x`, handled in the order they appear in the text.
        // Code spans are taken as-is (a * inside them is code, not italic), and a lone * with spaces
        // around it (2 * 3) stays a plain asterisk.
        private List<Inline> ParseInlineFormatting(string text, SolidColorBrush textColor)
        {
            var inlines = new List<Inline>();
            var plain = new StringBuilder();
            int pos = 0;

            Action flushPlain = () =>
            {
                if (plain.Length > 0)
                {
                    inlines.Add(new Run(plain.ToString()));
                    plain.Clear();
                }
            };

            while (pos < text.Length)
            {
                int marker = text.IndexOfAny(new[] { '`', '*' }, pos);
                if (marker < 0)
                {
                    plain.Append(text, pos, text.Length - pos);
                    break;
                }

                plain.Append(text, pos, marker - pos);

                if (text[marker] == '`')
                {
                    int codeEnd = text.IndexOf('`', marker + 1);
                    if (codeEnd > marker + 1)
                    {
                        flushPlain();
                        Run codeRun = new Run(text.Substring(marker + 1, codeEnd - marker - 1));
                        codeRun.Background = (SolidColorBrush)FindResource("SurfaceRaisedBrush");
                        codeRun.FontFamily = new FontFamily("Cascadia Mono, Consolas");
                        codeRun.Foreground = new SolidColorBrush(Color.FromRgb(240, 179, 126));
                        inlines.Add(codeRun);
                        pos = codeEnd + 1;
                    }
                    else
                    {
                        plain.Append('`');
                        pos = marker + 1;
                    }
                    continue;
                }

                // Bold **text**
                if (marker + 1 < text.Length && text[marker + 1] == '*')
                {
                    int boldEnd = text.IndexOf("**", marker + 2, StringComparison.Ordinal);
                    if (boldEnd > marker + 2)
                    {
                        flushPlain();
                        Run boldRun = new Run(text.Substring(marker + 2, boldEnd - marker - 2));
                        boldRun.FontWeight = FontWeights.Bold;
                        inlines.Add(boldRun);
                        pos = boldEnd + 2;
                    }
                    else
                    {
                        plain.Append("**");
                        pos = marker + 2;
                    }
                    continue;
                }

                // Italic *text*: the text must hug the asterisks, so "2 * 3 * 4" stays as it is
                int italicEnd = text.IndexOf('*', marker + 1);
                bool opens = marker + 1 < text.Length && !char.IsWhiteSpace(text[marker + 1]);
                if (opens && italicEnd > marker + 1 && !char.IsWhiteSpace(text[italicEnd - 1]))
                {
                    flushPlain();
                    Run italicRun = new Run(text.Substring(marker + 1, italicEnd - marker - 1));
                    italicRun.FontStyle = FontStyles.Italic;
                    inlines.Add(italicRun);
                    pos = italicEnd + 1;
                }
                else
                {
                    plain.Append('*');
                    pos = marker + 1;
                }
            }

            flushPlain();

            // Fallback if no inlines were created
            if (inlines.Count == 0)
            {
                inlines.Add(new Run(text));
            }

            return inlines;
        }

        private void EnterScreenshotMode()
        {
            try
            {
                // Show thumbnail panel
                ThumbnailPreviewArea.Visibility = Visibility.Visible;

                // Pre-fill the screenshot prompt only for the first screenshot (or an empty box): a second
                // or third screenshot must not wipe the question typed after the first one.
                if (!isScreenshotModeActive || string.IsNullOrWhiteSpace(UserInput.Text))
                    UserInput.Text = defaultScreenshotPrompt;

                UserInput.Focus();
                UserInput.CaretIndex = UserInput.Text.Length;

                // Set flag
                isScreenshotModeActive = true;

                AddMessage("Yok-AI", $"Screenshot mode active ({screenshotBuffer.Count}/{maxScreenshots})");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Enter screenshot mode error: {ex.Message}");
            }
        }

        private void ExitScreenshotMode(bool announce = true)
        {
            try
            {
                // Clear screenshots
                screenshotBuffer.Clear();
                ClearAllThumbnails();

                // Hide thumbnail panel
                ThumbnailPreviewArea.Visibility = Visibility.Collapsed;

                // Reset input
                UserInput.Clear();

                // Clear flag
                isScreenshotModeActive = false;

                if (announce)
                    AddMessage("Yok-AI", "Screenshot mode exited.");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Exit screenshot mode error: {ex.Message}");
            }
        }

        private bool IsInScreenshotMode()
        {
            return screenshotBuffer.Count > 0;
        }

        // Send a message to the AI
        private async void SendMessage()
        {
            if (!isLoggedIn)
            {
                AddMessage("Yok-AI", "Please log in to use Yok-AI.");
                return;
            }

            // Check if we're in screenshot mode
            if (IsInScreenshotMode())
            {
                await ProcessScreenshotMessage();
                return;
            }

            // Normal text message processing
            if (string.IsNullOrWhiteSpace(UserInput.Text))
                return;

            // Check usage limits first
            if (!CheckCredits())
                return;

            string userMessage = UserInput.Text.Trim();

            // In reply mode the AI gets the answer being replied to, so it knows what "this" refers to.
            // The chat shows only what the user typed.
            string messageToSend = userMessage;
            if (isInReplyMode && currentReplyContext != null)
            {
                messageToSend = $"[Replying to: \"{currentReplyContext.OriginalContent}\"]\n\n{userMessage}";

                // Exit reply mode after sending
                ExitReplyMode();
            }

            // Show in UI
            AddPromptMessage(userMessage);
            UserInput.Clear();

            // Show typing indicator
            Border thinking = AddThinkingMessage();

            try
            {
                // Get response with memory context
                string response = await SendMessageToAPI(messageToSend, "text");

                // Replace the "thinking" message with the answer
                ShowAiAnswer(thinking, response);
            }
            catch (Exception ex)
            {
                // Remove the "thinking" message and say what went wrong
                RemoveThinkingMessage(thinking);
                ShowAiError("Couldn't get an answer: ", ex);

                // Give the question back so it doesn't have to be retyped (unless something new was typed)
                if (string.IsNullOrWhiteSpace(UserInput.Text))
                    UserInput.Text = userMessage;
            }
        }

        // Used by auto-send when neither the message box nor the saved screenshot prompt has any text,
        // so the AI still gets an instruction with the image.
        private const string AutoSendFallbackPrompt =
            "Look at this screenshot and answer any question or solve any task shown on it. Be concise.";

        private async Task ProcessScreenshotMessage(bool autoSend = false)
        {
            Border thinking = null;
            string customPrompt = "";
            try
            {
                if (screenshotBuffer.Count == 0)
                {
                    AddMessage("Yok-AI", "No screenshots to analyze.");
                    return;
                }

                // Check usage limits
                if (!CheckCredits())
                    return;

                // Get custom prompt from main input
                customPrompt = UserInput.Text.Trim();

                // Create a copy of screenshots for processing BEFORE clearing
                List<string> screenshotsCopy = new List<string>(screenshotBuffer);

                // Build final prompt: [custom prompt] + [default prompt]. The box is usually pre-filled with the
                // default prompt already, so only add it when it isn't there (otherwise the AI got it twice).
                string defaultPrompt = (defaultScreenshotPrompt ?? "").Trim();
                string finalPrompt;
                if (string.IsNullOrWhiteSpace(customPrompt))
                    finalPrompt = defaultPrompt;
                else if (defaultPrompt.Length == 0 || customPrompt.Contains(defaultPrompt))
                    finalPrompt = customPrompt;
                else
                    finalPrompt = customPrompt + "\n\n" + defaultPrompt;
                if (autoSend && string.IsNullOrWhiteSpace(finalPrompt))
                    finalPrompt = AutoSendFallbackPrompt;

                // Replying to an answer: send it along, like a typed reply does, and close the reply bar
                // (otherwise the next question would still be sent as this reply).
                if (isInReplyMode && currentReplyContext != null)
                {
                    finalPrompt = $"[Replying to: \"{currentReplyContext.OriginalContent}\"]\n\n{finalPrompt}";
                    ExitReplyMode();
                }

                // Show in UI. Normally the box was pre-filled with the screenshot prompt, so it is part of
                // customPrompt. Auto-send skips that pre-fill, so show the full prompt actually sent.
                string shownPrompt = autoSend ? finalPrompt : customPrompt;
                AddPromptMessage($"📷 Analyzing {screenshotsCopy.Count} screenshot(s): {shownPrompt}");

                // **EXIT SCREENSHOT MODE IMMEDIATELY** ← This is the key change
                // (auto-send never showed screenshot mode, so don't announce leaving it)
                ExitScreenshotMode(announce: !autoSend);

                // Show typing indicator
                thinking = AddThinkingMessage();

                // Process screenshots using unified method
                string aiResponse = await SendMessageToAPI(finalPrompt, "image", screenshotsCopy);

                // Remove thinking message and show response (or say it came back empty)
                ShowAiAnswer(thinking, aiResponse);
            }
            catch (Exception ex)
            {
                RemoveThinkingMessage(thinking);
                ShowAiError("Couldn't analyze the screenshot: ", ex);

                // Auto-send cleared the box before sending: give the typed question back so it isn't lost
                if (autoSend && !string.IsNullOrWhiteSpace(customPrompt) && string.IsNullOrWhiteSpace(UserInput.Text))
                    UserInput.Text = customPrompt;
            }
        }

        /// <summary>Replaces this request's "Thinking..." bubble with the AI's answer, or says so when the answer
        /// was empty (otherwise "Thinking..." would stay on screen forever).</summary>
        private void ShowAiAnswer(Border thinking, string response)
        {
            RemoveThinkingMessage(thinking);
            if (string.IsNullOrWhiteSpace(response))
                AddMessage("Yok-AI", "The AI sent back an empty answer. Try again, or ask in a different way.");
            else
                AddResponseMessage(response);
        }

        /// <summary>Says in the chat why a request failed. A missing or expired Claude sign-in gets a button that fixes it.</summary>
        private void ShowAiError(string prefix, Exception ex)
        {
            var signInEx = ex as ClaudeSignInRequiredException;
            if (signInEx != null)
            {
                string said = string.IsNullOrEmpty(signInEx.Detail) ? "" : "\nClaude Code said: " + signInEx.Detail;
                AddActionMessage("Your Claude sign-in has expired, is missing, or was rejected. Sign in, then send your question again." + said,
                                 "Sign in to Claude", SignInToolTip, () => StartClaudeSignInFlow(true));
                return;
            }
            AddMessage("Yok-AI", prefix + AiErrorText(ex));
        }

        /// <summary>A plain explanation of why a request to the AI failed, instead of always blaming the internet.</summary>
        private string AiErrorText(Exception ex)
        {
            if (ex is TaskCanceledException || ex is TimeoutException)
                return "The AI took too long to answer. Try again, or ask a shorter question.";
            if (ex is HttpRequestException)
            {
                // Ollama and custom servers usually run on this PC or network: "check your internet" would mislead.
                string provider = null;
                try { provider = new AiClient(aiSettings).EffectiveProvider; } catch { }
                if (provider == AiProviders.Ollama || provider == AiProviders.Custom)
                    return $"Could not reach your {AiProviders.DisplayName(provider)} server. Check that it is running and that the address in Settings is right.";
                return "Could not reach the AI. Check your internet connection and try again.";
            }
            return ex.Message;
        }

        /// <summary>Shows a "Thinking..." bubble and returns it, so the request that added it can remove exactly
        /// this one (with several requests running, removing "the last Thinking bubble" picked the wrong one).</summary>
        /// Called on the UI thread. Adding and removing are queued with InvokeAsync, like the prompt bubble before
        /// it, so the bubble keeps its place in the chat and a quick failure can never remove it before it is added.
        private Border AddThinkingMessage(string text = "Thinking...")
        {
            Border bubble = new Border { Style = (Style)FindResource("AIBubbleStyle") };
            Dispatcher.InvokeAsync(() =>
            {
                // No message id: a "Thinking..." bubble gets no Reply or Focus buttons
                StackPanel contentPanel = new StackPanel();
                CreateFormattedContent(contentPanel, text, new SolidColorBrush(Colors.White));
                bubble.Child = contentPanel;
                ChatBubbleContainer.Children.Add(bubble);
                ScrollToBottom();
            });
            return bubble;
        }

        private void RemoveThinkingMessage(Border thinking)
        {
            if (thinking == null) return;
            Dispatcher.InvokeAsync(() =>
            {
                try { ChatBubbleContainer.Children.Remove(thinking); }
                catch { /* already gone (for example the chat was cleared) */ }
            });
        }

        // Helper method to find text within a bubble
        private bool FindTextInBubble(Border bubble, string searchText)
        {
            return FindTextInUIElement(bubble, searchText);
        }

        // Recursive helper to search for text in UI elements
        private bool FindTextInUIElement(DependencyObject element, string searchText)
        {
            if (element is TextBlock textBlock)
            {
                return textBlock.Text?.Contains(searchText) == true;
            }

            // ADD THIS: Check RichTextBox content
            if (element is RichTextBox richTextBox)
            {
                try
                {
                    TextRange textRange = new TextRange(
                        richTextBox.Document.ContentStart,
                        richTextBox.Document.ContentEnd);
                    return textRange.Text?.Contains(searchText) == true;
                }
                catch
                {
                    return false;
                }
            }

            // Search children
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(element, i);
                if (FindTextInUIElement(child, searchText))
                    return true;
            }

            // Also check logical children for panels
            if (element is Panel panel)
            {
                foreach (UIElement child in panel.Children)
                {
                    if (FindTextInUIElement(child, searchText))
                        return true;
                }
            }

            return false;
        }
        #endregion

        // Add these missing methods to your MainWindow class

        private void StartHybridAudioProcessing()
        {
            try
            {
                // Start the audio capture for hybrid processing
                StartAudioForwarding();
                AddMessage("Debug", "Hybrid audio processing started");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Failed to start hybrid audio processing: {ex.Message}");
            }
        }

        // KSDATAFORMAT_SUBTYPE_IEEE_FLOAT: the sub-format of a WAVE_FORMAT_EXTENSIBLE float stream
        private static readonly Guid FloatSubFormat = new Guid("00000003-0000-0010-8000-00aa00389b71");

        // True for 32-bit float audio, whether described plainly or as WAVE_FORMAT_EXTENSIBLE
        // (WASAPI's mix format is usually the extensible kind).
        private static bool IsFloat32(WaveFormat format)
        {
            if (format == null || format.BitsPerSample != 32) return false;
            if (format.Encoding == WaveFormatEncoding.IeeeFloat) return true;
            var extensible = format as WaveFormatExtensible;
            return extensible != null && extensible.SubFormat == FloatSubFormat;
        }

        // Loudness of a chunk, 0 (silence) to about 1 (full scale). System audio from WASAPI loopback is
        // normally 32-bit float; reading those bytes as 16-bit samples gave near-random levels.
        private float CalculateRMSLevel(byte[] buffer, int bytesRecorded, WaveFormat format)
        {
            try
            {
                double sum = 0;
                int sampleCount = 0;

                if (IsFloat32(format))
                {
                    for (int i = 0; i + 3 < bytesRecorded; i += 4)
                    {
                        float sample = BitConverter.ToSingle(buffer, i);
                        sum += sample * sample;
                        sampleCount++;
                    }
                    if (sampleCount == 0) return 0;
                    return (float)Math.Sqrt(sum / sampleCount);
                }

                for (int i = 0; i < bytesRecorded; i += 2)
                {
                    if (i + 1 < bytesRecorded)
                    {
                        // Convert two bytes to 16-bit sample
                        short sample = (short)(buffer[i] | (buffer[i + 1] << 8));
                        sum += (sample * sample);
                        sampleCount++;
                    }
                }

                if (sampleCount == 0) return 0;

                // Calculate RMS
                double rms = Math.Sqrt(sum / sampleCount);
                return (float)(rms / short.MaxValue);
            }
            catch
            {
                return 0; // Default to no audio on error
            }
        }

        private void RemoveLastMessage(string senderName)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    // Find and remove the last message from the specified sender
                    for (int i = ChatBubbleContainer.Children.Count - 1; i >= 0; i--)
                    {
                        if (ChatBubbleContainer.Children[i] is Border bubble)
                        {
                            if (FindTextInBubble(bubble, senderName))
                            {
                                ChatBubbleContainer.Children.RemoveAt(i);
                                return;
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error removing message: {ex.Message}");
            }
        }

        // Unified method to send all types of messages to the API
        // Request type of the automatic transcript insights. They are kept in the chat history (export
        // shows them) but are not sent as memory: during a long meeting they would swamp every question.
        private const string InsightRequest = "insight";

        // Chat memory sends at most this much of the earlier conversation, newest first, so a long session
        // can't grow every question until the AI times out.
        private const int MemoryMaxMessages = 20;
        private const int MemoryMaxChars = 12000;

        // Errors are not caught here: callers tell a timeout or network error from other failures.
        private async Task<string> SendMessageToAPI(string message, string requestType, List<string> images = null)
        {
            // STEP 1: ALWAYS store the user message first (regardless of memory setting)
            ChatMessage current = StoreChatMessage("User", message, images, requestType);

            // STEP 2: Prepare the message with or without chat history based on memory setting
            string finalMessage = message;

            if (isChatMemoryEnabled && requestType == "text")
            {
                // The most recent messages that fit, without this one and without automatic insights.
                // (Not "all but the last": another request may have added messages since.)
                var earlier = new List<string>();
                int chars = 0;
                for (int i = chatHistory.Count - 1; i >= 0 && earlier.Count < MemoryMaxMessages; i--)
                {
                    var chatMsg = chatHistory[i];
                    if (chatMsg == current || chatMsg.RequestType == InsightRequest) continue;

                    string role = chatMsg.MessageType == "User" ? "User" : "Assistant";
                    string line = chatMsg.Images.Count > 0
                        ? $"{role}: {chatMsg.Content} [with {chatMsg.Images.Count} image(s)]"
                        : $"{role}: {chatMsg.Content}";
                    if (chars + line.Length > MemoryMaxChars && earlier.Count > 0) break;
                    earlier.Insert(0, line);
                    chars += line.Length;
                }

                if (earlier.Count > 0)
                {
                    StringBuilder conversationBuilder = new StringBuilder();
                    conversationBuilder.AppendLine("=== Previous Conversation ===");
                    foreach (string line in earlier)
                    {
                        conversationBuilder.AppendLine(line);
                        conversationBuilder.AppendLine();
                    }
                    conversationBuilder.AppendLine("=== Current Message ===");
                    conversationBuilder.Append(message);
                    finalMessage = conversationBuilder.ToString();
                }
            }

            // STEP 3: Ask the AI the user picked (their own key or their own Claude Code)
            var ai = new AiClient(aiSettings);
            string aiResponse = await ai.AskAsync(finalMessage, requestType == "image" ? images : null);

            // STEP 4: ALWAYS store AI response (regardless of memory setting)
            StoreChatMessage("AI", aiResponse, null, requestType);

            return aiResponse;
        }

        // Helper classes for audio processing
        public class AudioChunk
        {
            public byte[] Data { get; set; }
            public DateTime Timestamp { get; set; }
            public float RMSLevel { get; set; }
            public bool IsSpeech { get; set; }
            public int SampleRate { get; set; }

            public AudioChunk(byte[] data, int length, float rmsLevel, bool isSpeech)
            {
                length = Math.Max(0, Math.Min(length, data.Length));
                Data = new byte[length];
                Array.Copy(data, Data, length);
                Timestamp = DateTime.Now;
                RMSLevel = rmsLevel;
                IsSpeech = isSpeech;
                SampleRate = 16000;
            }
        }

        public class MovingAverage
        {
            private Queue<double> values = new Queue<double>();
            private int maxSize;
            private double sum = 0;

            public MovingAverage(int size)
            {
                maxSize = size;
            }

            public void Add(double value)
            {
                values.Enqueue(value);
                sum += value;

                while (values.Count > maxSize)
                {
                    sum -= values.Dequeue();
                }
            }

            public double Average => values.Count > 0 ? sum / values.Count : 0;
            public int Count => values.Count;
        }

        private string FormatBilledTime(TimeSpan billedTime)
        {
            if (billedTime.TotalHours >= 1)
            {
                return $"{(int)billedTime.TotalHours}h {billedTime.Minutes}m {billedTime.Seconds}s";
            }
            else if (billedTime.TotalMinutes >= 1)
            {
                return $"{billedTime.Minutes}m {billedTime.Seconds}s";
            }
            else
            {
                return $"{billedTime.Seconds}s";
            }
        }

        private string FormatSessionDuration()
        {
            if (isRealtimeTranscriptionActive && sessionStartTime != DateTime.MinValue)
            {
                TimeSpan sessionDuration = DateTime.Now - sessionStartTime;
                return FormatTimeSpan(sessionDuration);
            }
            else if (sessionStartTime != DateTime.MinValue)
            {
                // For completed sessions, calculate from start to when it was stopped
                TimeSpan sessionDuration = DateTime.Now - sessionStartTime;
                return FormatTimeSpan(sessionDuration);
            }
            return "00:00:00";
        }

        private string FormatTimeSpan(TimeSpan timeSpan)
        {
            return $"{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
        }

        private void InitializeTextSelectionFeature()
        {
            try
            {
                // Initialize debounce timer for selection
                selectionDelayTimer = new DispatcherTimer();
                selectionDelayTimer.Interval = TimeSpan.FromMilliseconds(300); // 300ms delay
                selectionDelayTimer.Tick += SelectionDelayTimer_Tick;

                // Attach selection event
                RealtimeTranscriptionDisplay.SelectionChanged += TranscriptionDisplay_SelectionChanged;

                // Monitor chat input changes to detect manual edits
                UserInput.TextChanged += UserInput_TextChanged;
                
                //Listen for Enter key on RichTextBox
                RealtimeTranscriptionDisplay.PreviewKeyDown += TranscriptionDisplay_KeyDown;
                AddMessage("Debug", "Perfect text selection initialized");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error initializing selection: {ex.Message}");
            }
        }

        private void TranscriptionDisplay_SelectionChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                // Stop and restart the timer on every selection change
                selectionDelayTimer.Stop();
                selectionDelayTimer.Start();
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Selection change error: {ex.Message}");
            }
        }

        private void SelectionDelayTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                // Stop the timer
                selectionDelayTimer.Stop();

                // Get current selection after delay
                string currentSelection = GetCleanSelectedText();
                currentSelectedText = currentSelection;
                if (currentSelection.Length > 5) // Minimum meaningful text
                {
                    // Clear any previous auto-filled text first
                    if (isAutoFilled && !string.IsNullOrEmpty(lastAutoFilledText))
                    {
                        string currentText = UserInput.Text;
                        if (currentText.Contains(lastAutoFilledText))
                        {
                            UserInput.Text = currentText.Replace(lastAutoFilledText, "").Trim();
                        }
                    }

                    // Create new prompt using default selection prompt
                    string newPrompt = $"\"{currentSelection}\": {defaultSelectionPrompt}";
                    
                    // Add to chat input
                    string existingText = UserInput.Text.Trim();
                    if (string.IsNullOrEmpty(existingText))
                    {
                        UserInput.Text = newPrompt;
                    }
                    else
                    {
                        UserInput.Text = existingText + " " + newPrompt;
                    }

                    // Store auto-filled text for future reference
                    lastAutoFilledText = newPrompt;
                    isAutoFilled = true;

                    // Focus and position cursor
                    //UserInput.Focus();
                    //UserInput.CaretIndex = UserInput.Text.Length;

                    // Visual feedback
                    AddMessage("Yok-AI", $"✓ Selected text added to chat input ({currentSelection.Length} characters)");
                }
                else if (currentSelection.Length == 0 && isAutoFilled)
                {
                    // Clear selection when deselected
                    currentSelectedText = "";

                    // Selection cleared - remove auto-filled text
                    ClearAutoFilledText();
                    AddMessage("Yok-AI", "Selection cleared");
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Timer tick error: {ex.Message}");
            }
        }

        private async void TranscriptionDisplay_KeyDown(object sender, KeyEventArgs e)
        {
            // Only plain Enter with transcript text selected asks the AI. Every other key (arrows,
            // Shift to extend the selection, Ctrl+C to copy) does what it normally does.
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            // Read the selection now: the 300 ms selection timer may not have run yet
            string selected = GetCleanSelectedText();
            if (string.IsNullOrWhiteSpace(selected)) return;
            currentSelectedText = selected;
            e.Handled = true;

            try
            {
                // Create prompt for selected text using default selection prompt
                string prompt = $"\"{currentSelectedText}\": {defaultSelectionPrompt}";

                // Anything the user typed in the message box goes along with it, instead of being erased
                // when the box is cleared below. (The selection prompt the timer added is left out: it's
                // the same as prompt.)
                string typed = UserInput.Text;
                if (!string.IsNullOrEmpty(lastAutoFilledText))
                    typed = typed.Replace(lastAutoFilledText, "");
                typed = typed.Trim();
                if (typed.Length > 0)
                    prompt = typed + "\n\n" + prompt;

                // Check login and credits
                if (!isLoggedIn)
                {
                    AddMessage("Yok-AI", "Please log in to use Yok-AI.");
                    return;
                }

                if (!CheckCredits())
                    return;

                // Add user message to chat
                AddPromptMessage(prompt);
                Border thinking = AddThinkingMessage();
                // Clear the chat input box
                UserInput.Clear();

                try
                {
                    // Send to API
                    string response = await SendMessageToAPI(prompt, "text");

                    // Remove thinking message and add response
                    ShowAiAnswer(thinking, response);

                    // Clear the selection after successful send
                    RealtimeTranscriptionDisplay.Selection.Select(
                        RealtimeTranscriptionDisplay.Document.ContentStart,
                        RealtimeTranscriptionDisplay.Document.ContentStart);
                    currentSelectedText = "";

                    // Visual feedback
                    AddMessage("Yok-AI", "✓ Selected text analyzed via Enter key");
                }
                catch (Exception apiEx)
                {
                    RemoveThinkingMessage(thinking);
                    ShowAiError("Analysis failed: ", apiEx);
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"KeyDown error: {ex.Message}");
            }
        }

        private void UserInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                // If user manually edits the input, clear auto-fill tracking
                if (isAutoFilled)
                {
                    // Check if the auto-filled text is still present
                    string currentText = UserInput.Text;
                    if (!currentText.Contains(lastAutoFilledText))
                    {
                        // User has manually edited/removed auto-filled text
                        ResetAutoFillState();
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Input change error: {ex.Message}");
            }
        }

        private void ClearAutoFilledText()
        {
            try
            {
                if (isAutoFilled && !string.IsNullOrEmpty(lastAutoFilledText))
                {
                    string currentText = UserInput.Text;
                    if (currentText.Contains(lastAutoFilledText))
                    {
                        UserInput.Text = currentText.Replace(lastAutoFilledText, "").Trim();
                    }
                    ResetAutoFillState();
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Clear auto-fill error: {ex.Message}");
            }
        }

        private void ResetAutoFillState()
        {
            lastAutoFilledText = "";
            isAutoFilled = false;
            currentSelectedText = "";
        }

        private string GetCleanSelectedText()
        {
            try
            {
                TextSelection selection = RealtimeTranscriptionDisplay.Selection;
                if (selection.IsEmpty)
                    return "";

                // Get the raw selected text
                string selectedText = selection.Text;

                if (string.IsNullOrEmpty(selectedText))
                    return "";

                // Remove timestamp patterns [HH:mm:ss] using regex
                // This pattern matches: [12:34:56] followed by optional space
                string cleanText = System.Text.RegularExpressions.Regex.Replace(
                    selectedText,
                    @"\[\d{2}:\d{2}:\d{2}\]\s*",
                    "",
                    System.Text.RegularExpressions.RegexOptions.Multiline
                );

                // Clean up multiple spaces and newlines
                cleanText = System.Text.RegularExpressions.Regex.Replace(cleanText, @"\s+", " ");

                return cleanText.Trim();
            }
            catch (Exception ex)
            {
                // Fallback to original selection if regex fails
                AddMessage("Debug", $"Clean selection error: {ex.Message}");
                return RealtimeTranscriptionDisplay.Selection.Text?.Trim() ?? "";
            }
        }

        // Add this new helper class for speaker detection
        public class AudioSegment
        {
            public DateTime Timestamp { get; set; }
            public float AudioLevel { get; set; }
            public bool IsSilence { get; set; }
            public string TranscriptionText { get; set; }

            public AudioSegment(float audioLevel, bool isSilence, string text = "")
            {
                Timestamp = DateTime.Now;
                AudioLevel = audioLevel;
                IsSilence = isSilence;
                TranscriptionText = text ?? "";
            }
        }

        // Helper method to create selectable text using RichTextBox
        private RichTextBox CreateSelectableTextBox(string text, SolidColorBrush textColor, double fontSize = 12)
        {
            RichTextBox richTextBox = new RichTextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                IsReadOnly = true,
                FontSize = fontSize,
                Foreground = textColor,
                Cursor = Cursors.Arrow,
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = fontSize <= 9 ? HorizontalAlignment.Center : HorizontalAlignment.Stretch,
                IsDocumentEnabled = true,
                AcceptsReturn = false,
                AcceptsTab = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            // Create FlowDocument with the text
            FlowDocument doc = new FlowDocument();

            // Set document properties for text wrapping
            doc.PagePadding = new Thickness(0);
            doc.FontSize = fontSize;
            doc.PageWidth = double.NaN; // This allows the document to use available width
            doc.ColumnWidth = double.PositiveInfinity; // This prevents column layout

            Paragraph para = new Paragraph(new Run(text))
            {
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                LineHeight = 16,
                TextAlignment = fontSize <= 9 ? TextAlignment.Center : TextAlignment.Left
            };

            doc.Blocks.Add(para);
            richTextBox.Document = doc;

            // Disable context menu to make it cleaner
            richTextBox.ContextMenu = null;

            return richTextBox;
        }

        private void TranscriptToggleButton_Click(object sender, RoutedEventArgs e)
        {
            aiSettings.ShowTranscriptPanel = !aiSettings.ShowTranscriptPanel;
            ApplyTranscriptPanelVisibility();

            try { aiSettings.Save(); }
            catch { /* Not critical: the choice just won't be remembered next time. */ }
        }

        /// <summary>
        /// Shows or hides the Live Meeting Transcription block. Hiding it only hides the block:
        /// a running transcription keeps going in the background.
        /// </summary>
        private void ApplyTranscriptPanelVisibility()
        {
            bool show = aiSettings.ShowTranscriptPanel;
            RealtimeTranscriptionPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            TranscriptToggleButton.Foreground = (SolidColorBrush)FindResource(show ? "AccentBlueBrush" : "TextSecondaryBrush");
            TranscriptToggleButton.ToolTip = show ? "Hide Live Transcript" : "Show Live Transcript";
        }

        #region Window opacity and click-through

        private bool opacitySliderReady = false;
        private DispatcherTimer opacitySaveTimer;
        private bool isClickThrough = false;
        private bool clickThroughHotkeyRegistered = false; // false: another app owns Ctrl+Alt+T

        private static int ClampOpacity(int percent) => Math.Max(20, Math.Min(100, percent));

        /// <summary>
        /// Applies the user's opacity. The window uses AllowsTransparency="True", so WPF itself keeps
        /// it a layered window and Window.Opacity works. (Calling SetLayeredWindowAttributes here
        /// would break WPF's rendering, and with AllowsTransparency off WPF strips WS_EX_LAYERED,
        /// which is why the old fixed 96% never took effect.)
        /// </summary>
        private void ApplyWindowAlpha()
        {
            this.Opacity = ClampOpacity(aiSettings.WindowOpacity) / 100.0;
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!opacitySliderReady) return; // ignore the value set while the window is loading

            aiSettings.WindowOpacity = ClampOpacity((int)Math.Round(OpacitySlider.Value));
            OpacityValueText.Text = aiSettings.WindowOpacity + "%";
            ApplyWindowAlpha();

            // Save once the user stops dragging, not on every pixel
            if (opacitySaveTimer == null)
            {
                opacitySaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                opacitySaveTimer.Tick += (s, args) =>
                {
                    opacitySaveTimer.Stop();
                    try { aiSettings.Save(); } catch { /* not critical */ }
                };
            }
            opacitySaveTimer.Stop();
            opacitySaveTimer.Start();
        }

        private void ClickThroughButton_Click(object sender, RoutedEventArgs e)
        {
            if (!isClickThrough) ToggleClickThrough();
        }

        /// <summary>
        /// Click-through: the mouse goes straight through Yok-AI to the window behind it. The pointer
        /// is then exactly what that window shows (I-beam over text, hand over links...), so a screen
        /// share sees nothing unusual. Clicks and scrolling also go to the window behind. To type in
        /// Yok-AI, press Ctrl+Alt+T again: click-through turns off and the cursor goes to the message box.
        /// </summary>
        private void ToggleClickThrough()
        {
            if (_windowHandle == IntPtr.Zero) return;
            isClickThrough = !isClickThrough;

            int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
            exStyle |= Utilities.NativeMethods.WS_EX_LAYERED; // required for click-through
            if (isClickThrough) exStyle |= Utilities.NativeMethods.WS_EX_TRANSPARENT;
            else exStyle &= ~Utilities.NativeMethods.WS_EX_TRANSPARENT;
            Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);
            ApplyWindowAlpha();

            ClickThroughIndicator.Visibility = isClickThrough ? Visibility.Visible : Visibility.Collapsed;
            ClickThroughButton.Foreground = (SolidColorBrush)FindResource(isClickThrough ? "AccentBlueBrush" : "TextSecondaryBrush");

            AddMessage("Yok-AI", isClickThrough
                ? "Click-through on: the mouse now goes to the window behind Yok-AI, and the pointer looks exactly like that window's. Press Ctrl+Alt+T to type in Yok-AI or click it again."
                : "Click-through off: you can click Yok-AI again, and the cursor is in the message box.");

            // While click-through is on, nothing in Yok-AI can be clicked, so there'd be no way to start
            // typing in it. Turning it off therefore brings Yok-AI to the front with the cursor in the
            // message box, ready to type.
            if (!isClickThrough && !isMinimized)
            {
                Activate();
                UserInput.Focus();
                UserInput.CaretIndex = UserInput.Text.Length;
            }
        }

        #endregion

        #region On-screen keyboard (type with the mouse, nothing goes through the real keyboard)

        // Each key carries the character it types unshifted and shifted, e.g. "a","A" or "1","!".
        // Clicking a key inserts that character straight into the message box, so no physical key
        // is ever pressed and nothing that watches the keyboard (whenever it started) can see it.
        private bool onScreenShift = false;
        private readonly System.Collections.Generic.List<Button> characterKeys = new System.Collections.Generic.List<Button>();

        private static readonly string[][] KeyRows = new[]
        {
            new[] { "`~", "1!", "2@", "3#", "4$", "5%", "6^", "7&", "8*", "9(", "0)", "-_", "=+" },
            new[] { "qQ", "wW", "eE", "rR", "tT", "yY", "uU", "iI", "oO", "pP", "[{", "]}", "\\|" },
            new[] { "aA", "sS", "dD", "fF", "gG", "hH", "jJ", "kK", "lL", ";:", "'\"" },
            new[] { "zZ", "xX", "cC", "vV", "bB", "nN", "mM", ",<", ".>", "/?" },
        };

        private void BuildOnScreenKeyboard()
        {
            if (KeyboardRows == null || KeyboardRows.Children.Count > 0) return;

            foreach (string[] row in KeyRows)
                KeyboardRows.Children.Add(BuildKeyRow(row));

            // Bottom row: Shift, Space, Backspace, Enter
            var bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            bottom.Children.Add(MakeSpecialKey("Shift", 70, (s, e) => { onScreenShift = !onScreenShift; UpdateShiftVisual(); }));
            bottom.Children.Add(MakeSpecialKey("Space", 180, (s, e) => TypeFromKeyboard(" ")));
            bottom.Children.Add(MakeSpecialKey("Back", 70, (s, e) => { HandleBackspace(UserInput); KeepCaret(); }));
            bottom.Children.Add(MakeSpecialKey("Enter", 90, (s, e) => SendMessageFromOnScreen()));
            KeyboardRows.Children.Add(bottom);
            UpdateShiftVisual();
        }

        private StackPanel BuildKeyRow(string[] keys)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (string pair in keys)
            {
                string lower = pair.Substring(0, 1);
                var key = MakeKeyButton(lower);
                key.Tag = pair;
                key.Click += LetterOrSymbolKey_Click;
                characterKeys.Add(key); // every character key, so Shift relabels symbols too (2 -> @)
                row.Children.Add(key);
            }
            return row;
        }

        private Button MakeKeyButton(string content)
        {
            return new Button
            {
                Content = content,
                Width = 34,
                Height = 32,
                Margin = new Thickness(1),
                Focusable = false, // never take focus away from the message box
                Cursor = System.Windows.Input.Cursors.Hand,
                FontSize = 13,
                Style = (Style)FindResource("ModernButtonStyle"),
                Padding = new Thickness(0)
            };
        }

        private Button MakeSpecialKey(string label, double width, RoutedEventHandler onClick)
        {
            var b = MakeKeyButton(label);
            b.Width = width;
            b.FontSize = 12;
            b.Click += onClick;
            return b;
        }

        private void LetterOrSymbolKey_Click(object sender, RoutedEventArgs e)
        {
            string pair = (sender as Button)?.Tag as string;
            if (string.IsNullOrEmpty(pair)) return;
            string ch = onScreenShift ? pair.Substring(1, 1) : pair.Substring(0, 1);
            TypeFromKeyboard(ch);

            if (onScreenShift) // Shift acts for one key, like a phone keyboard
            {
                onScreenShift = false;
                UpdateShiftVisual();
            }
        }

        private void TypeFromKeyboard(string text)
        {
            InsertTextAtCaret(UserInput, text);
            KeepCaret();
        }

        // Keep the caret blinking in the message box so the next real-keyboard key still works too.
        private void KeepCaret()
        {
            if (!UserInput.IsKeyboardFocused)
                UserInput.Focus();
        }

        private void SendMessageFromOnScreen()
        {
            // Attached screenshots can be sent with an empty box, like the real Enter key
            if (!string.IsNullOrWhiteSpace(UserInput.Text) || screenshotBuffer.Count > 0)
                SendMessage();
        }

        private void UpdateShiftVisual()
        {
            foreach (Button key in characterKeys)
            {
                string pair = key.Tag as string;
                if (pair != null)
                    key.Content = onScreenShift ? pair.Substring(1, 1) : pair.Substring(0, 1);
            }
        }

        private void KeyboardToggleButton_Click(object sender, RoutedEventArgs e)
        {
            aiSettings.ShowOnScreenKeyboard = !aiSettings.ShowOnScreenKeyboard;
            ApplyOnScreenKeyboardVisibility();

            try { aiSettings.Save(); }
            catch { /* Not critical: the choice just won't be remembered next time. */ }
        }

        private void ApplyOnScreenKeyboardVisibility()
        {
            bool show = aiSettings.ShowOnScreenKeyboard;
            OnScreenKeyboardPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            KeyboardToggleButton.Foreground = (SolidColorBrush)FindResource(show ? "AccentBlueBrush" : "TextSecondaryBrush");
            KeyboardToggleButton.ToolTip = show ? "Hide on-screen keyboard" : "Show on-screen keyboard";
            if (show) KeepCaret();
        }

        #endregion

        private void AutoSendScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            aiSettings.AutoSendScreenshots = !aiSettings.AutoSendScreenshots;
            ApplyAutoSendScreenshotState();

            AddMessage("Yok-AI", aiSettings.AutoSendScreenshots
                ? "Auto-send is on: screenshots go to the AI as soon as you take them, with anything you typed in the message box."
                : "Auto-send is off: take your screenshots, then click Send.");

            try { aiSettings.Save(); }
            catch { /* Not critical: the choice just won't be remembered next time. */ }
        }

        private void ApplyAutoSendScreenshotState()
        {
            bool on = aiSettings.AutoSendScreenshots;
            AutoSendScreenshotButton.Foreground = (SolidColorBrush)FindResource(on ? "AccentBlueBrush" : "TextSecondaryBrush");
            AutoSendScreenshotButton.ToolTip = on
                ? "Auto-send screenshots: ON (sent to the AI as soon as you take them)"
                : "Auto-send screenshots: OFF (click Send after taking a screenshot)";
            ScreenshotButton.ToolTip = on ? "Capture Screenshot and send it now" : "Capture Screenshot";
        }

        private void MemoryToggleButton_Click(object sender, RoutedEventArgs e)
        {
            isChatMemoryEnabled = !isChatMemoryEnabled;

            // Update visual state only
            if (isChatMemoryEnabled)
            {
                MemoryToggleButton.Foreground = (SolidColorBrush)FindResource("AccentBlueBrush");
                MemoryToggleButton.ToolTip = "Chat Memory: ON";
            }
            else
            {
                MemoryToggleButton.Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush");
                MemoryToggleButton.ToolTip = "Chat Memory: OFF";
            }
        }

        private void ReplyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button button = sender as Button;
                string messageId = button?.Tag as string;

                if (string.IsNullOrEmpty(messageId) || !messageContentMap.ContainsKey(messageId))
                    return;

                string originalContent = messageContentMap[messageId];

                // Enter reply mode
                EnterReplyMode(messageId, originalContent);
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Reply button error: {ex.Message}");
            }
        }

        private void FocusButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button button = sender as Button;
                string messageId = button?.Tag as string;

                if (string.IsNullOrEmpty(messageId))
                    return;

                // Find the message bubble that contains this button
                Border targetBubble = FindMessageBubbleByButton(button);

                if (targetBubble != null)
                {
                    if (!isFocusModeActive)
                    {
                        EnterFocusMode(targetBubble);
                    }
                    else
                    {
                        ExitFocusMode();
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Focus button error: {ex.Message}");
            }
        }

        private void EnterReplyMode(string messageId, string originalContent)
        {
            try
            {
                // Set reply state
                isInReplyMode = true;
                replyMessageId = messageId;
                currentReplyContext = new ReplyContext(messageId, originalContent, "AI");

                // Show reply context bar
                ReplyContextBar.Visibility = Visibility.Visible;

                // Set preview text (one line, shortened)
                string preview = Regex.Replace(originalContent, @"\s+", " ").Trim();
                ReplyPreviewText.Text = preview.Length > 80
                    ? preview.Substring(0, 77) + "..."
                    : preview;

                // The answer goes to the AI once, as reply context (SendMessage). The box stays for
                // the follow-up question only, so the answer isn't quoted into it and sent twice.
                UserInput.Clear();

                // Position cursor at the end
                UserInput.Focus();
                UserInput.CaretIndex = UserInput.Text.Length;

                // Visual feedback
                UserInput.BorderBrush = (SolidColorBrush)FindResource("AccentBlueBrush");
                UserInput.BorderThickness = new Thickness(2);
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Enter reply mode error: {ex.Message}");
            }
        }

        private void CloseReplyButton_Click(object sender, RoutedEventArgs e)
        {
            ExitReplyMode();
        }

        private void ExitReplyMode()
        {
            try
            {
                // Reset state
                isInReplyMode = false;
                replyMessageId = "";
                currentReplyContext = null;

                // Hide context bar
                ReplyContextBar.Visibility = Visibility.Collapsed;

                // Reset input styling
                UserInput.BorderBrush = (SolidColorBrush)FindResource("BorderDarkBrush");
                UserInput.BorderThickness = new Thickness(1);

                // Clear input (optional - you might want to keep non-quoted text)
                UserInput.Clear();

                // Reset preview
                ReplyPreviewText.Text = "";
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Exit reply mode error: {ex.Message}");
            }
        }

        // Helper method to store chat messages (hidden from UI)
        private ChatMessage StoreChatMessage(string messageType, string content, List<string> images = null, string requestType = "text")
        {
            var message = new ChatMessage(messageType, content, images, requestType);
            chatHistory.Add(message);
            return message;
        }

        private Border FindMessageBubbleByButton(Button button)
        {
            try
            {
                // Walk up the visual tree to find the message bubble
                DependencyObject current = button;

                while (current != null)
                {
                    if (current is Border border)
                    {
                        // Check if this border has the bubble styles
                        if (border.Style == (Style)FindResource("AIBubbleStyle") ||
                            border.Style == (Style)FindResource("UserBubbleStyle"))
                        {
                            return border;
                        }
                    }
                    current = VisualTreeHelper.GetParent(current);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private void EnterFocusMode(Border targetBubble)
        {
            try
            {
                isFocusModeActive = true;
                focusedMessageBubble = targetBubble;
                hiddenElements.Clear();

                // Store original window properties
                originalMainBorderMargin = MainBorder.Margin;
                originalWindowWidth = this.Width;
                originalWindowHeight = this.Height;

                // Hide all main UI elements from the Grid
                Grid mainGrid = (Grid)MainBorder.Child;

                for (int i = 0; i < mainGrid.Children.Count; i++)
                {
                    UIElement child = mainGrid.Children[i];
                    if (child.Visibility == Visibility.Visible)
                    {
                        hiddenElements.Add(child);
                        child.Visibility = Visibility.Collapsed;
                    }
                }

                // Hide all other chat messages except the focused one
                foreach (UIElement child in ChatBubbleContainer.Children)
                {
                    if (child != targetBubble && child.Visibility == Visibility.Visible)
                    {
                        hiddenElements.Add(child);
                        child.Visibility = Visibility.Collapsed;
                    }
                }

                // Make the chat scroll viewer visible again and show only focused message
                ChatScrollViewer.Visibility = Visibility.Visible;

                // Center the focused message with minimal frame
                targetBubble.HorizontalAlignment = HorizontalAlignment.Center;
                targetBubble.VerticalAlignment = VerticalAlignment.Center;
                targetBubble.Margin = new Thickness(10); // Reduced from 20 to 10

                // Adjust window and border for focus mode with minimal padding
                MainBorder.Margin = new Thickness(0);

                // Resize window to fit content with minimal frame
                this.Width = Math.Max(200, targetBubble.ActualWidth + 40); // Reduced from +100 to +40
                this.Height = Math.Max(100, targetBubble.ActualHeight + 60); // Reduced from +100 to +60
                
                // Ensure stealth properties are maintained
                MaintainStealthInFocusMode();

                // Add ESC key handler for focus mode
                this.KeyDown += FocusMode_KeyDown;

                AddMessage("Debug", "Focus mode activated - Press ESC to exit");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Enter focus mode error: {ex.Message}");
                // Fallback: exit focus mode if something goes wrong
                ExitFocusMode();
            }
        }

        private void ExitFocusMode()
        {
            try
            {
                if (!isFocusModeActive) return;

                isFocusModeActive = false;

                // Remove ESC key handler
                this.KeyDown -= FocusMode_KeyDown;

                // Restore focused message properties
                if (focusedMessageBubble != null)
                {
                    // Back to what the bubble's style says (left for answers, right for questions)
                    focusedMessageBubble.ClearValue(HorizontalAlignmentProperty);
                    focusedMessageBubble.ClearValue(VerticalAlignmentProperty);
                    focusedMessageBubble.ClearValue(MarginProperty);
                }

                // Restore all hidden elements
                foreach (UIElement element in hiddenElements)
                {
                    element.Visibility = Visibility.Visible;
                }

                // Restore window properties
                MainBorder.Margin = originalMainBorderMargin;
                this.Width = originalWindowWidth;
                this.Height = originalWindowHeight;

                // Clear state
                hiddenElements.Clear();
                focusedMessageBubble = null;

                // Ensure stealth properties are maintained
                MaintainStealthInFocusMode();

                AddMessage("Debug", "Focus mode deactivated");
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Exit focus mode error: {ex.Message}");
            }
        }

        private void FocusMode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && isFocusModeActive)
            {
                ExitFocusMode();
                e.Handled = true;
            }
        }

        private void MaintainStealthInFocusMode()
        {
            try
            {
                // Reapply all stealth measures to ensure they're not broken
                if (_windowHandle != IntPtr.Zero)
                {
                    // Reapply window stealth properties
                    int exStyle = Utilities.NativeMethods.GetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE);
                    exStyle |= Utilities.NativeMethods.WS_EX_LAYERED | Utilities.NativeMethods.WS_EX_TOOLWINDOW;
                    Utilities.NativeMethods.SetWindowLong(_windowHandle, Utilities.NativeMethods.GWL_EXSTYLE, exStyle);

                    // Reapply transparency
                    ApplyWindowAlpha();

                    // Reapply display affinity (anti-capture)
                    ApplyCaptureHiding();

                    // Ensure topmost
                    this.Topmost = true;
                    this.ShowInTaskbar = false;
                }
            }
            catch
            {
                // Silent fail to maintain stealth
            }
        }

        private void CreateThumbnail(string base64Image, int screenshotNumber)
        {
            try
            {
                // Convert base64 to BitmapImage for display
                byte[] imageBytes = Convert.FromBase64String(base64Image);

                using (MemoryStream ms = new MemoryStream(imageBytes))
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.DecodePixelWidth = 120; // Thumbnail width
                    bitmap.EndInit();
                    bitmap.Freeze();

                    // Create thumbnail container
                    Border thumbnailBorder = new Border
                    {
                        Width = 120,
                        Height = 70,
                        Margin = new Thickness(0, 0, 8, 0),
                        BorderBrush = (SolidColorBrush)FindResource("BorderLightBrush"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Background = (SolidColorBrush)FindResource("BackgroundDarkBrush")
                    };

                    // Create image display
                    Image thumbnailImage = new Image
                    {
                        Source = bitmap,
                        Stretch = Stretch.UniformToFill,
                        Width = 118,
                        Height = 68
                    };

                    // Main overlay grid
                    Grid overlayGrid = new Grid();
                    overlayGrid.Children.Add(thumbnailImage);

                    // Number badge (bottom left)
                    Border numberBadge = new Border
                    {
                        Background = (SolidColorBrush)FindResource("AccentBlueBrush"),
                        CornerRadius = new CornerRadius(8),
                        Width = 16,
                        Height = 16,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(2, 0, 0, 2)
                    };

                    TextBlock numberText = new TextBlock
                    {
                        Text = screenshotNumber.ToString(),
                        Foreground = Brushes.White,
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    numberBadge.Child = numberText;
                    overlayGrid.Children.Add(numberBadge);

                    // Remove button (top right) - using Border + Button approach
                    Border removeButtonBorder = new Border
                    {
                        Width = 18,
                        Height = 18,
                        Background = new SolidColorBrush(Color.FromArgb(200, 239, 68, 68)), // Semi-transparent red
                        CornerRadius = new CornerRadius(9),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 2, 2, 0),
                        Cursor = Cursors.Hand
                    };

                    Button removeButton = new Button
                    {
                        Style = (Style)FindResource("CloseButtonStyle"),
                        Background = new SolidColorBrush(Color.FromArgb(190, 15, 17, 21)),
                        Foreground = Brushes.White,
                        Content = "",
                        FontSize = 7,
                        Width = 20,
                        Height = 20,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 3, 3, 0),
                        ToolTip = "Remove screenshot"
                    };

                    // Add click handler for remove button
                    removeButton.Click += (s, e) => {
                        e.Handled = true; // Prevent event bubbling
                        RemoveThumbnail(thumbnailBorder);
                    };


                    overlayGrid.Children.Add(removeButton);
                    thumbnailBorder.Child = overlayGrid;

                    // Remove the old click handler for the entire thumbnail
                    thumbnailBorder.ToolTip = $"Screenshot {screenshotNumber}";

                    // Add to container
                    ThumbnailContainer.Children.Add(thumbnailBorder);
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error creating thumbnail: {ex.Message}");
            }
        }

        private void RemoveThumbnail(Border thumbnailBorder)
        {
            try
            {
                // Its position now, not when it was added: earlier removals shift the screenshots, and a
                // fixed index removed a different screenshot than the thumbnail clicked.
                int index = ThumbnailContainer.Children.IndexOf(thumbnailBorder);
                if (index >= 0 && index < screenshotBuffer.Count)
                {
                    // Remove from buffer
                    screenshotBuffer.RemoveAt(index);

                    // Remove from UI
                    ThumbnailContainer.Children.Remove(thumbnailBorder);

                    // Update numbering for remaining thumbnails
                    UpdateThumbnailNumbers();

                    // Check if we should exit screenshot mode
                    if (screenshotBuffer.Count == 0)
                    {
                        ExitScreenshotMode();
                    }
                    else
                    {
                        AddMessage("Yok-AI", $"Screenshot removed. {screenshotBuffer.Count} remaining.");
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error removing thumbnail: {ex.Message}");
            }
        }

        private void UpdateThumbnailNumbers()
        {
            try
            {
                for (int i = 0; i < ThumbnailContainer.Children.Count; i++)
                {
                    if (ThumbnailContainer.Children[i] is Border border)
                    {
                        if (border.Child is Grid grid)
                        {
                            // Find the number badge
                            foreach (UIElement child in grid.Children)
                            {
                                if (child is Border badge && badge.Child is TextBlock textBlock)
                                {
                                    textBlock.Text = (i + 1).ToString();
                                    border.ToolTip = $"Screenshot {i + 1} - Click to remove";
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error updating thumbnail numbers: {ex.Message}");
            }
        }

        private void ClearAllThumbnails()
        {
            try
            {
                ThumbnailContainer.Children.Clear();
                ThumbnailPreviewArea.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                AddMessage("Debug", $"Error clearing thumbnails: {ex.Message}");
            }
        }

        private void ClearAllScreenshotsButton_Click(object sender, RoutedEventArgs e)
        {
            ExitScreenshotMode();
        }

    }
}
