# TextToSpeech V3 — Design & Setup

## Overview

A Windows tray application that reads text aloud. It supports two input modes:

- **Standard Speech** — sends `Ctrl+C` to the active window and speaks the clipboard contents (text must be selected first).
- **Screenshot OCR** — either a snipping-box screenshot (instant) or a previously saved fixed screen region, which is captured, optionally processed, run through Tesseract OCR, and spoken.

The main window is hidden (`ShowInTaskbar="False"`, `Visibility="Hidden"`); the app lives entirely in a Hardcodet `TaskbarIcon` in the notification tray. Everything is driven by global hotkeys.

## Tech stack

| Component | Choice |
|---|---|
| Framework | .NET 8 (`net8.0-windows10.0.19041.0`), WPF + WinForms interop |
| UI pattern | MVVM (hand-rolled, no framework) |
| Tray icon | `Hardcodet.NotifyIcon.Wpf` 1.1.0 |
| Behaviors | `Microsoft.Xaml.Behaviors.Wpf` |
| Image processing | OpenCvSharp4 4.9.0 (+ `.Extensions`, `..Windows`) |
| OCR | Tesseract 4.1.1 + `Tesseract.Drawing`, trained data in `TextToSpeechV3/tessdata` (`eng.traineddata`, `eng-best.traineddata`) |
| Legacy speech | COM reference to SAPI (`SpeechLib` 5.4, embedded interop types) |
| Modern speech | Windows.Media.SpeechSynthesis (WinRT) |
| Serialization | System.Text.Json via `JsonUtility` |
| Tests | xUnit (`TextToSpeechV3.Tests`), 27 regression tests for the crash fixes |
| Solution layout | `TextToSpeechV3.sln` at repo root; app project `TextToSpeechV3/` (namespace `TextToSpeech`, assembly `TextToSpeech`) + test project `TextToSpeechV3.Tests/` (namespace `TextToSpeech.Tests.<Folder>`, mirroring the app's folders) |

## Project layout

```
TextToSpeechV3/
├── App.xaml(.cs)              # Application entry; OnStartup registers a global
│                              #   DispatcherUnhandledException handler that marks
│                              #   exceptions handled (last-resort crash net)
├── Hotkeys/                   # Global hotkey registration (Win32)
│   ├── HotKeyRegister.cs      #   registers a key combo against the MainWindow handle;
│   │                          #   invokes HotkeyTriggered inside try/catch so a
│   │                          #   failing handler cannot reach the dispatcher
│   ├── IHotKeyRegister.cs
│   └── EnumKeys.cs, EnumKeyModifiers.cs
├── Model/
│   ├── SpeechSettings.cs      # Voice, Rate, Volume, Engine, Hotkeys dict; validation
│   ├── Hotkey.cs              # Key + Modifier pair
│   ├── ObjectPositionAndSize.cs  # saved screenshot region (serialised)
│   └── ImagePrcessing/        # ImageProcessingStage + per-stage config classes
│                              #   (Resize, GrayScale, GaussianBlur, MedianBlur, Thresholding)
├── Services/
│   ├── CopyTextFromScreenService.cs   # SendKeys Ctrl+C, read clipboard
│   ├── SnippingScreenshot.cs          # opens SnippingTool dialog, returns cropped Bitmap
│   ├── SetScreenshotLocation.cs       # same snipping flow, persists region to Settings
│   ├── CreateBitmapService.cs         # screen-capture into Bitmap
│   ├── TesseractOcrEngine.cs          # OCR via ./tessdata, "eng", EngineMode.Default
│   ├── Interfaces/                    # ICopyTextFromScreenService, ISnippingScreenshot,
│   │                                  # IOcrEngine, IImageProcessingService, ...
│   └── ImagePrcessingServices/        # One IImageProcessingService per stage + factories
│                                      #   (ImageProcessingServiceFactory, ImageProcessingConfigFactory)
├── SpeechManager/
│   ├── ISpeechManager.cs      # SpeakText / StopSpeaking / GetVoices / Set*
│   ├── SAPI.cs                # Legacy engine (COM SpeechLib)
│   ├── WindowsMediaSpeechSynthesis.cs  # Windows 10 engine
│   ├── SpeechManagerFactory.cs         # picks engine from EnumSpeechEngine
│   └── EnumSpeechEngine.cs    # Legacy | Windows10
├── ViewModels/
│   ├── MainWindowViewModel.cs          # central hub (see Architecture)
│   ├── SettingsViewModel.cs            # speech settings dialog
│   ├── ImageProcessingSettingsViewModel.cs  # pipeline builder + live preview
│   └── SnippingToolViewModel.cs
├── Views/
│   ├── MainWindow.xaml         # hidden window: taskbar icon + context menu + hotkey list
│   ├── SettingsView.xaml       # voice/rate/volume/engine + hotkey assignment
│   ├── ImageProcessingSettingsView.xaml  # OCR pipeline configuration
│   ├── SnippingTool.xaml       # fullscreen overlay for drag-select
│   └── AboutView.xaml
├── Utility/
│   ├── RelayCommand.cs, EnumFeatures.cs, EnumImageProcessingStages.cs
│   ├── JsonUtility.cs, TextProcessing.cs (speech text cleanup; no Regex.Unescape —
│   │                          #   backslash-laden OCR text passes through safely)
│   └── Converters/ (BitmapConverter, FlagEnumConverter)
├── Properties/
│   └── Settings.settings       # two user-scoped strings: SpeechSettings, ScreenshotSettings
└── tessdata/                   # Tesseract trained data, copied to output
```

## Architecture

MVVM without a DI container: services are instantiated directly in the ViewModel constructors (`new SnippingScreenshot()`, `new TesseractOcrEngine()`, ...) behind interfaces, so they are swappable but not injected.

`MainWindow` creates `MainWindowViewModel(this)` and sets it as `DataContext`; the VM holds a reference back to the window for `CloseAction` and (formerly) error dialogs.

### MainWindowViewModel — the hub

- Loads `SpeechSettings` from `Properties.Settings.Default.SpeechSettings` (JSON string) with a hard-coded fallback (Rate 1.6, Volume 1, Legacy engine).
- Creates the `ISpeechManager` via `SpeechManagerFactory`.
- Ensures every supported `EnumFeature` has a hotkey (`CheckAndAddHotKey` with defaults: Ctrl+NumPad9 speak, Ctrl+NumPad8 instant screenshot, Ctrl+NumPad5 set location, Ctrl+NumPad6 read screenshot region), then registers all of them through `HotKeyRegister`.
- Exposes tray-menu commands: Settings, ImageProcessing settings, About, Exit.

### Feature pipelines

```
Speak (Ctrl+NumPad9):
  CopyTextFromScreenService (SendKeys ^c, 80 ms sleep, read clipboard)
  → TextProcessing.ProcessTextForSpeech → ISpeechManager.SpeakText
  (If already speaking, the same hotkey calls StopSpeaking.)

Instant Screenshot (Ctrl+NumPad8):
  SnippingScreenshot → SnippingTool dialog (drag-select) → CreateBitmapService
  → current IImageProcessingService.ProcessImage (default: Resize)
  → temporary Grayscale stage (hard-coded in the VM, marked "Temp")
  → TesseractOcrEngine.RunOcr → TextProcessing → ISpeechManager.SpeakText

Set Screenshot Location (Ctrl+NumPad5):
  SnippingTool dialog → region serialised to Settings.Default.ScreenshotSettings
  (Escape during the snip leaves the saved region untouched)

Speak Screenshot (Ctrl+NumPad6):
  ScreenshotSettings deserialised → CreateBitmapService.CreateBitmap(rect)
  → RunOcr → TextProcessing → SpeakText
```

### Image processing pipeline

Stages are modelled as `ImageProcessingStage { IImageProcessingService, IImageProcessingConfig }`, with parallel factories in `Services/ImagePrcessingServices/` keyed by `EnumImageProcessingStages` (Resize, GrayScale, GaussianBlur, MedianBlur, Threshholding). `ImageProcessingSettingsViewModel` lets the user snip a sample image, build a stage list, configure per-stage options (e.g. OpenCvSharp `ThresholdTypes`), and preview results before OCR.

### Speech engines

`ISpeechManager` abstracts speaking; `SpeechManagerFactory` returns `SAPI` (COM SpeechLib) or `WindowsMediaSpeechSynthesis` based on `EnumSpeechEngine`. Unknown engine values (e.g. from corrupt settings JSON) fall back to Legacy — the factory never returns null. `SAPI` clamps `Rate` to −10..10 and `Volume` to 0..100, and bails out of `SetVoice` when no SAPI voices are installed. `SetAllSettings` swallows per-setter failures on both engines, so a bad settings value cannot crash startup or the settings dialog. Settings changes call `SetAllSettings` on the active manager; changing settings in the dialog also unregisters and re-registers all hotkeys.

### Settings persistence

Two user-scoped string settings hold serialised JSON:

- `SpeechSettings` — `SpeechSettings` object (voice, rate, volume, engine, hotkey map).
- `ScreenshotSettings` — `ObjectPositionAndSize` for the fixed read region.

Both are read with `JsonUtility.DeserializeOrDefault`/`TryDeserialize`, so missing or corrupt values fall back to defaults rather than crashing. `TryDeserialize` returns `false` when the JSON deserialises to null (e.g. the literal string `"null"`), so a degenerate value is treated as "no data". On the write side, `SetScreenshotLocation` skips the save entirely when the user Escapes the snip, and `ReadScreenshotHotkeyMethod` additionally rejects null or zero-size regions before capturing.

### Error handling policy

Failures are deliberately swallowed silently — no error dialogs. A failed operation (clipboard read, snip, OCR, speech) does nothing on that hotkey press and the user is free to retry. Defence in depth:

1. Each hotkey handler and settings command in `MainWindowViewModel` wraps its body in `try/catch`.
2. `HotKeyRegister.ThreadPreprocessMessageMethod` invokes `HotkeyTriggered` inside try/catch, so no handler exception can reach the WPF dispatcher.
3. `App.DispatcherUnhandledException` marks any remaining UI-thread exception handled, as a last-resort net against process death.
4. Input validation rejects degenerate data before it can throw (zero-size regions, null bitmaps, empty OCR lists, out-of-range speech settings).

The crash fixes and their guard rails are locked in by the xUnit regression suite in `TextToSpeechV3.Tests/` (`Utility/TextProcessingTests`, `Utility/JsonUtilityTests`, `SpeechManager/SpeechManagerFactoryTests`, `SpeechManager/SapiTests`); two `OldImplementation_*` tests prove the original crash mechanisms (Regex.Unescape, SAPI volume 500) really threw.

## Setup / build

1. Windows 10+ (WinRT speech APIs require build 19041 target; OpenCV and Tesseract are x64/x86 native — build the **x64** platform, `AnyCPU` is also defined but native packages matter).
2. .NET 8 SDK (desktop workload; WPF + WinForms) and Visual Studio 2022+ with the desktop workload.
3. Build with Visual Studio or `MSBuild.exe TextToSpeechV3.sln` — the `SpeechLib` COM reference cannot be resolved by `dotnet build` (it fails with MSB4803: "ResolveComReference is not supported on the .NET Core version of MSBuild"). The `tessdata` files are copied to the output directory automatically; OCR resolves them relative to the working directory (`./tessdata`).
4. Tests: run from Visual Studio Test Explorer, or `vstest.console.exe TextToSpeechV3.Tests\bin\...\TextToSpeechV3.Tests.dll`. The SAPI tests need a machine with SAPI voices installed (any normal Windows desktop).
5. No external services, keys, or installation steps beyond the .NET runtime. End users need the .NET 8 Desktop Runtime.

## Known quirks / in-progress notes

- Exceptions are swallowed by design (no error dialogs) — see "Error handling policy" above. A failed operation is a silent no-op for that hotkey press.
- The grayscale stage in `InstantScreenshotHotkeyMethod` is marked temporary; the configurable pipeline from `ImageProcessingSettingsViewModel` is not yet wired into the instant-screenshot path.
- `CopyTextFromScreenService` has a hard-coded 80 ms clipboard wait (TODO: configurable).
- Instant screenshot historically only supports the main monitor and top-left→bottom-right drags (per README).
- The `Images`/`Image` display properties on the main window are commented out in both VM and XAML.
- Property names in the VM are bound by string (`OnPropertyChanged(nameof(...))`), and `Settings`/`Image`/`Images` lack change notification in their setters — only `OnPropertyChanged(nameof(Settings))` is raised explicitly after settings close.
- `WindowsMediaSpeechSynthesis.SetVolume` still throws `NotImplementedException` and `_isSpeaking` can stick after `Pause()` — the Windows 10 engine remains a partial implementation (not exercised by the default Legacy engine).
