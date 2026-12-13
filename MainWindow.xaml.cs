using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MazliBoost
{
    public partial class MainWindow : Window
    {
        // =========================================================
        // GAME DETECTION
        // =========================================================

        private const string NoGameName = "No game detected";

        private int detectedGamePid = -1;
        private string detectedGameName = NoGameName;
        private string detectedProcessName = string.Empty;
        private string detectedExecutablePath = string.Empty;
        private bool isLoadingSettings = true;
        private bool isChangingControlState;
        private bool settingsChanged;
        private bool closingAfterDecision;

        private readonly Dictionary<string, string> knownGames =
            new(StringComparer.OrdinalIgnoreCase)
            {
                // Rockstar Games
                ["GTA5"] = "Grand Theft Auto V",
                ["GTA5Enhanced"] = "Grand Theft Auto V Enhanced",
                ["GTA5_Enhanced"] = "Grand Theft Auto V Enhanced",
                ["RDR2"] = "Red Dead Redemption 2",
                ["larp"] = "Grand Theft Auto VI",

                // Multiplayer / competitive
                ["cs2"] = "Counter-Strike 2",
                ["VALORANT-Win64-Shipping"] = "VALORANT",
                ["FortniteClient-Win64-Shipping"] = "Fortnite",
                ["RobloxPlayerBeta"] = "Roblox",
                ["r5apex"] = "Apex Legends",
                ["League of Legends"] = "League of Legends",
                ["Overwatch"] = "Overwatch 2",
                ["OverwatchTest"] = "Overwatch 2",
                ["RainbowSix"] = "Rainbow Six Siege",
                ["RainbowSix_Vulkan"] = "Rainbow Six Siege",
                ["RustClient"] = "Rust",
                ["Discovery"] = "THE FINALS",
                ["Destiny2"] = "Destiny 2",

                // World of Tanks
                ["WorldOfTanks"] = "World of Tanks",
                ["WorldOfTanksCE"] = "World of Tanks",

                // Survival / sandbox
                ["Terraria"] = "Terraria",
                ["FactoryGame"] = "Satisfactory",
                ["FactoryGame-Win64-Shipping"] = "Satisfactory",
                ["BeamNG.drive"] = "BeamNG.drive",
                ["Minecraft.Windows"] = "Minecraft",
                ["Stardew Valley"] = "Stardew Valley",
                ["Noita"] = "Noita",

                // RPG / action
                ["eldenring"] = "Elden Ring",
                ["HogwartsLegacy"] = "Hogwarts Legacy",
                ["Cyberpunk2077"] = "Cyberpunk 2077",
                ["witcher3"] = "The Witcher 3",
                ["bg3"] = "Baldur's Gate 3",
                ["MonsterHunterWorld"] = "Monster Hunter: World",
                ["MonsterHunterRise"] = "Monster Hunter Rise",
                ["Starfield"] = "Starfield",
                ["NMS"] = "No Man's Sky",
                ["GenshinImpact"] = "Genshin Impact",
                ["StarRail"] = "Honkai: Star Rail",
                ["ffxiv_dx11"] = "Final Fantasy XIV",
                ["Diablo IV"] = "Diablo IV",
                ["Fallout4"] = "Fallout 4",
                ["FalloutNV"] = "Fallout: New Vegas",
                ["Fallout3"] = "Fallout 3",
                ["JediSurvivor"] = "Star Wars Jedi: Survivor",
                ["Outlaws"] = "Star Wars Outlaws",

                // Racing
                ["RocketLeague"] = "Rocket League",
                ["ForzaHorizon5"] = "Forza Horizon 5",
                ["ForzaHorizon6"] = "Forza Horizon 6",
                ["forza_gaming.desktop.x64_release_final"] = "Forza Motorsport",

                // Shooters / action
                ["HaloInfinite"] = "Halo Infinite",
                ["FarCry6"] = "Far Cry 6",
                ["DyingLightGame_x64_rwdi"] = "Dying Light 2",
                ["AlanWake2"] = "Alan Wake 2",
                ["CoDSP"] = "Call of Duty",
                ["CoDMP"] = "Call of Duty",
                ["DOOMx64vk"] = "DOOM",
                ["DOOMEternalx64vk"] = "DOOM Eternal",
                ["StreetFighter6"] = "Street Fighter 6",
                ["re8"] = "Resident Evil Village",
                ["GoW"] = "God of War",
                ["GoWR"] = "God of War Ragnarök",
                ["BatmanAK"] = "Batman: Arkham Knight",
                ["P3R"] = "Persona 3 Reload",
                ["P4G"] = "Persona 4 Golden",
                ["P5R"] = "Persona 5 Royal"
            };

        private readonly string[] supportedLanguages =
        {
            "English",
            "Magyar",
            "Deutsch",
            "Español",
            "Français",
            "Italiano",
            "Português"
        };

        // =========================================================
        // SETTINGS / LOCALIZATION
        // =========================================================

        private AppSettings settings = new();
        private string currentLanguage = "English";
        private Dictionary<string, string> translations =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly JsonSerializerOptions TranslationJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private static readonly Dictionary<string, string> fallbackStrings =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["subtitle"] = "Windows Gaming Performance Utility",
                ["languages"] = "Languages",
                ["ready"] = "READY",
                ["detectedGame"] = "DETECTED GAME",
                ["noGame"] = "No game detected",
                ["detectAgain"] = "DETECT AGAIN",
                ["detectHint"] = "Start a game and detect it.",
                ["gamingOptimizations"] = "GAMING OPTIMIZATIONS",
                ["choose"] = "Choose what MázliBoost should apply.",
                ["independent"] = "Each optimization can be enabled or disabled independently.",
                ["highPerformance"] = "High Performance Power Plan",
                ["gameMode"] = "Windows Game Mode",
                ["gameDvr"] = "Disable Game DVR / Background Capture",
                ["gamePriority"] = "Set game process priority to High",
                ["memoryCleanup"] = "Background Memory Cleanup",
                ["gamePowerThrottling"] = "Disable Game Power Throttling",
                ["gameFullscreenOptimization"] = "Disable Fullscreen Optimizations (Detected Game)",
                ["selected"] = "Selected",
                ["apply"] = "APPLY SELECTED OPTIMIZATIONS",
                ["moreTweaks"] = "MORE OPTIMIZATIONS & TWEAKS",
                ["system"] = "SYSTEM",
                ["currentHardware"] = "Current hardware",
                ["memory"] = "MEMORY",
                ["powerPlan"] = "POWER PLAN",
                ["advanced"] = "ADVANCED",
                ["future"] = "More tweaks available.",
                ["futureDescription"] = "Open More Optimizations & Tweaks to explore additional options.",
                ["statusReady"] = "Status: Ready",
                ["statusDetecting"] = "Status: Detecting game...",
                ["statusDetected"] = "Status: Game detected",
                ["statusOptimizing"] = "Status: Applying selected optimizations...",
                ["statusComplete"] = "Status: Optimization complete",
                ["footer"] = "Performance without the snake oil.",
                ["nothingSelected"] = "Select at least one optimization.",
                ["optimizationComplete"] = "MázliBoost finished processing the selected optimizations.",
                ["noOptimization"] = "No optimization could be applied.",
                ["detected"] = "Detected game",
                ["noDetected"] = "No game was detected.",
                ["tweaksTitle"] = "MORE OPTIMIZATIONS & TWEAKS",
                ["tweaksSubtitle"] = "Additional Windows and gaming optimizations.",
                ["back"] = "←  BACK",
                ["windowsTweaks"] = "WINDOWS",
                ["gamingTweaks"] = "GAMING",
                ["visualEffects"] = "Visual Effects to best performance",
                ["visualEffectsDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["transparency"] = "Disable Transparency Effects",
                ["transparencyDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["menuDelay"] = "Reduce Menu Show Delay",
                ["menuDelayDescription"] = "Makes Windows menus appear faster - Revertable by unchecking.",
                ["mouseHover"] = "Reduce Mouse Hover Delay",
                ["mouseHoverDescription"] = "Makes hover tooltips appear faster - Revertable by unchecking.",
                ["tweaksGameMode"] = "Windows Game Mode",
                ["tweaksGameModeDescription"] = "Enables Windows Game Mode.",
                ["tweaksGameDvr"] = "Disable Game DVR / Background Capture",
                ["tweaksGameDvrDescription"] = "Reduces background capture activity.",
                ["tweaksHighPerformance"] = "High Performance Power Plan",
                ["tweaksHighPerformanceDescription"] = "Favors performance over power saving.",
                ["hags"] = "Hardware-Accelerated GPU Scheduling",
                ["hagsDescription"] = "Changes GPU scheduling behavior. Requires a restart.",
                ["globalPowerThrottling"] = "Disable Global Power Throttling",
                ["globalPowerThrottlingDescription"] = "Disables Windows power throttling system-wide. Requires administrator rights.",
                ["startupDelay"] = "Disable Windows Startup Delay",
                ["startupDelayDescription"] = "Reduces the delay before desktop applications start.",
                ["windowAnimations"] = "Disable Window Animations",
                ["windowAnimationsDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["taskbarAnimations"] = "Disable Taskbar Animations",
                ["taskbarAnimationsDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["explorerThumbnails"] = "Disable Explorer Thumbnail Previews",
                ["explorerThumbnailsDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["aeroPeek"] = "Disable Aero Peek",
                ["aeroPeekDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["cursorShadow"] = "Disable Cursor Shadow",
                ["cursorShadowDescription"] = "Changes Windows appearance - Revertable by unchecking.",
                ["smoothScroll"] = "Disable Smooth-Scroll Effects",
                ["smoothScrollDescription"] = "No reliable system-wide Windows switch is changed by this option.",
                ["tweaksInfoTitle"] = "ABOUT THESE TWEAKS",
                ["tweaksInfoText"] = "MázliBoost only applies the selected changes. Registry-based tweaks are used only where appropriate and are designed to be reversible.",
                ["saveChangesTitle"] = "Save changes?",
                ["saveChangesMessage"] = "Would you like to save the changes?",
                ["saveAndClose"] = "Yes and close",
                ["discardAndClose"] = "Discard and close",
                ["settingsSaveFailed"] = "MázliBoost could not save settings.json. Check that the application folder is writable.",
                ["restartRequired"] = "Please restart Windows for this change to take effect.",
                ["adminRequired"] = "Administrator rights are required for this tweak.",
                ["error"] = "Error"
            };

        // =========================================================
        // REGISTRY BACKUP / SESSION STATE
        // =========================================================

        private sealed class RegistryBackup
        {
            public bool Existed { get; init; }
            public object? Value { get; init; }
            public RegistryValueKind Kind { get; init; }
        }

        private readonly Dictionary<string, RegistryBackup> currentUserBackups =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, RegistryBackup> localMachineBackups =
            new(StringComparer.OrdinalIgnoreCase);

        private string? previousPowerPlanGuid;

        private readonly Dictionary<int, ProcessPriorityClass> previousGamePriorities = new();

        // =========================================================
        // WINDOWS API STRUCTURES
        // =========================================================

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_POWER_THROTTLING_STATE
        {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessInformation(
            IntPtr processHandle,
            int informationClass,
            ref PROCESS_POWER_THROTTLING_STATE information,
            uint informationSize);

        private const int ProcessPowerThrottlingInformationClass = 4;
        private const uint ProcessPowerThrottlingExecutionSpeed = 0x1;

        // =========================================================
        // CONSTRUCTOR / INITIALIZATION
        // =========================================================

        public MainWindow()
        {
            InitializeComponent();

            translations = new Dictionary<string, string>(
                fallbackStrings,
                StringComparer.OrdinalIgnoreCase);

            LoadScaledSplashImages();
            LoadSettingsIntoControls();
            ApplyLocalization();
            LoadSystemInfo();
            DetectGame();
            UpdateSelectionCounter();

            MainContent.Opacity = 0;
            StartSplashAnimation();
        }

        private void LoadSettingsIntoControls()
        {
            isLoadingSettings = true;

            try
            {
                settings = SettingsLoader.Load();
                settings.MainOptimizations ??= new MainOptimizationSettings();
                settings.MoreTweaks ??= new MoreTweakSettings();

                currentLanguage = supportedLanguages.FirstOrDefault(language =>
                    string.Equals(language, settings.Language, StringComparison.OrdinalIgnoreCase))
                    ?? "English";

                LoadLanguage(currentLanguage);

                int languageIndex = Array.IndexOf(supportedLanguages, currentLanguage);
                LanguageComboBox.SelectedIndex = languageIndex >= 0 ? languageIndex : 0;
                settings.Language = currentLanguage;

                HighPerformanceCheck.IsChecked = settings.MainOptimizations.HighPerformance;
                GameModeCheck.IsChecked = settings.MainOptimizations.GameMode;
                GameDvrCheck.IsChecked = settings.MainOptimizations.GameDvr;
                GamePriorityCheck.IsChecked = settings.MainOptimizations.GamePriority;
                MemoryCleanupCheck.IsChecked = settings.MainOptimizations.MemoryCleanup;
                GamePowerThrottlingCheck.IsChecked = settings.MainOptimizations.GamePowerThrottling;
                GameFullscreenOptimizationCheck.IsChecked = settings.MainOptimizations.FullscreenOptimization;

                VisualEffectsCheck.IsChecked = settings.MoreTweaks.VisualEffects;
                TransparencyCheck.IsChecked = settings.MoreTweaks.Transparency;
                MenuDelayCheck.IsChecked = settings.MoreTweaks.MenuDelay;
                MouseHoverCheck.IsChecked = settings.MoreTweaks.MouseHover;
                TweaksGameModeCheck.IsChecked = settings.MoreTweaks.GameMode;
                TweaksGameDvrCheck.IsChecked = settings.MoreTweaks.GameDvr;
                TweaksHighPerformanceCheck.IsChecked = settings.MoreTweaks.HighPerformance;
                HagsCheck.IsChecked = settings.MoreTweaks.Hags;
                GlobalPowerThrottlingCheck.IsChecked = settings.MoreTweaks.GlobalPowerThrottling;
                StartupDelayCheck.IsChecked = settings.MoreTweaks.StartupDelay;
                WindowAnimationsCheck.IsChecked = settings.MoreTweaks.WindowAnimations;
                TaskbarAnimationsCheck.IsChecked = settings.MoreTweaks.TaskbarAnimations;
                ExplorerThumbnailsCheck.IsChecked = settings.MoreTweaks.ExplorerThumbnails;
                AeroPeekCheck.IsChecked = settings.MoreTweaks.AeroPeek;
                CursorShadowCheck.IsChecked = settings.MoreTweaks.CursorShadow;
                SmoothScrollCheck.IsChecked = settings.MoreTweaks.SmoothScroll;

                settingsChanged = false;
            }
            finally
            {
                isLoadingSettings = false;
            }
        }

        private void CaptureSettingsFromControls()
        {
            settings.Language = currentLanguage;

            settings.MainOptimizations.HighPerformance = HighPerformanceCheck.IsChecked == true;
            settings.MainOptimizations.GameMode = GameModeCheck.IsChecked == true;
            settings.MainOptimizations.GameDvr = GameDvrCheck.IsChecked == true;
            settings.MainOptimizations.GamePriority = GamePriorityCheck.IsChecked == true;
            settings.MainOptimizations.MemoryCleanup = MemoryCleanupCheck.IsChecked == true;
            settings.MainOptimizations.GamePowerThrottling = GamePowerThrottlingCheck.IsChecked == true;
            settings.MainOptimizations.FullscreenOptimization = GameFullscreenOptimizationCheck.IsChecked == true;

            settings.MoreTweaks.VisualEffects = VisualEffectsCheck.IsChecked == true;
            settings.MoreTweaks.Transparency = TransparencyCheck.IsChecked == true;
            settings.MoreTweaks.MenuDelay = MenuDelayCheck.IsChecked == true;
            settings.MoreTweaks.MouseHover = MouseHoverCheck.IsChecked == true;
            settings.MoreTweaks.GameMode = TweaksGameModeCheck.IsChecked == true;
            settings.MoreTweaks.GameDvr = TweaksGameDvrCheck.IsChecked == true;
            settings.MoreTweaks.HighPerformance = TweaksHighPerformanceCheck.IsChecked == true;
            settings.MoreTweaks.Hags = HagsCheck.IsChecked == true;
            settings.MoreTweaks.GlobalPowerThrottling = GlobalPowerThrottlingCheck.IsChecked == true;
            settings.MoreTweaks.StartupDelay = StartupDelayCheck.IsChecked == true;
            settings.MoreTweaks.WindowAnimations = WindowAnimationsCheck.IsChecked == true;
            settings.MoreTweaks.TaskbarAnimations = TaskbarAnimationsCheck.IsChecked == true;
            settings.MoreTweaks.ExplorerThumbnails = ExplorerThumbnailsCheck.IsChecked == true;
            settings.MoreTweaks.AeroPeek = AeroPeekCheck.IsChecked == true;
            settings.MoreTweaks.CursorShadow = CursorShadowCheck.IsChecked == true;
            settings.MoreTweaks.SmoothScroll = SmoothScrollCheck.IsChecked == true;
        }

        private void MarkSettingsChanged()
        {
            if (!isLoadingSettings && !isChangingControlState)
                settingsChanged = true;
        }

        // =========================================================
        // CLOSE / SAVE CHANGES
        // =========================================================

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            if (closingAfterDecision || !settingsChanged)
                return;

            e.Cancel = true;

            SaveChangesWindow dialog = new(
                T("saveChangesTitle"),
                T("saveChangesMessage"),
                T("saveAndClose"),
                T("discardAndClose"))
            {
                Owner = this
            };

            bool? result = dialog.ShowDialog();

            if (result == true)
            {
                CaptureSettingsFromControls();

                if (!SettingsLoader.Save(settings))
                {
                    MessageBox.Show(
                        T("settingsSaveFailed"),
                        T("error"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
            }
            else if (result == false)
            {
                RollBackSessionRegistryChanges();
                RestorePreviousPowerPlan();
                RestorePreviousGamePriorities();
            }
            else
            {
                return;
            }

            settingsChanged = false;
            closingAfterDecision = true;

            Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(Close));
        }

        // =========================================================
        // LOCALIZATION
        // =========================================================

        private string GetLanguageCode(string language)
        {
            return language switch
            {
                "English" => "en",
                "Magyar" => "hu",
                "Deutsch" => "de",
                "Español" => "es",
                "Français" => "fr",
                "Italiano" => "it",
                "Português" => "pt",
                _ => "en"
            };
        }

        private void LoadLanguage(string language)
        {
            string code = GetLanguageCode(language);
            Dictionary<string, string> loadedTranslations =
                new(fallbackStrings, StringComparer.OrdinalIgnoreCase);

            bool loaded = TryLoadEmbeddedLanguage(code, loadedTranslations)
                || TryLoadFileLanguage(code, loadedTranslations);

            translations = loadedTranslations;
            currentLanguage = loaded ? language : "English";

            if (!loaded && !string.Equals(code, "en", StringComparison.OrdinalIgnoreCase))
            {
                translations = new Dictionary<string, string>(
                    fallbackStrings,
                    StringComparer.OrdinalIgnoreCase);
            }
        }

        private bool TryLoadEmbeddedLanguage(
            string languageCode,
            Dictionary<string, string> destination)
        {
            Assembly assembly = typeof(MainWindow).Assembly;
            string[] resourceNames = assembly.GetManifestResourceNames();

            string[] candidates =
            {
                $"MazliBoost.Langs.{languageCode}.json",
                $"MazliBoost.{languageCode}.json",
                $"Langs.{languageCode}.json",
                $"{languageCode}.json"
            };

            foreach (string candidate in candidates)
            {
                string? match = resourceNames.FirstOrDefault(name =>
                    string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase));

                if (match == null)
                    continue;

                using Stream? stream = assembly.GetManifestResourceStream(match);
                if (stream != null)
                {
                    try
                    {
                        if (MergeTranslationStream(stream, destination))
                            return true;
                    }
                    catch
                    {
                        // Continue to other possible resource names or file locations.
                    }
                }
            }

            string? suffixMatch = resourceNames.FirstOrDefault(name =>
                name.EndsWith($".{languageCode}.json", StringComparison.OrdinalIgnoreCase));

            if (suffixMatch != null)
            {
                using Stream? stream = assembly.GetManifestResourceStream(suffixMatch);
                if (stream != null)
                {
                    try
                    {
                        if (MergeTranslationStream(stream, destination))
                            return true;
                    }
                    catch
                    {
                        // Continue to other possible resource names or file locations.
                    }
                }
            }

            return false;
        }

        private bool TryLoadFileLanguage(
            string languageCode,
            Dictionary<string, string> destination)
        {
            string baseDirectory = AppContext.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDirectory, $"{languageCode}.json"),
                Path.Combine(baseDirectory, "Langs", $"{languageCode}.json"),
                Path.Combine(baseDirectory, "langs", $"{languageCode}.json")
            };

            foreach (string path in candidates)
            {
                if (!File.Exists(path))
                    continue;

                try
                {
                    using FileStream stream = File.OpenRead(path);
                    if (MergeTranslationStream(stream, destination))
                        return true;
                }
                catch
                {
                    // Try the next supported location.
                }
            }

            return false;
        }

        private static bool MergeTranslationStream(
            Stream stream,
            Dictionary<string, string> destination)
        {
            Dictionary<string, string>? loaded =
                JsonSerializer.Deserialize<Dictionary<string, string>>(
                    stream,
                    TranslationJsonOptions);

            if (loaded == null || loaded.Count == 0)
                return false;

            foreach ((string key, string value) in loaded)
            {
                if (!string.IsNullOrWhiteSpace(key) && value != null)
                    destination[key] = value;
            }

            return true;
        }

        private string T(string key)
        {
            if (translations.TryGetValue(key, out string? value))
                return value;

            if (fallbackStrings.TryGetValue(key, out value))
                return value;

            return key;
        }

        private void ApplyLocalization()
        {
            AppSubtitleText.Text = T("subtitle");
            LanguageLabelText.Text = T("languages");
            ReadyText.Text = T("ready");
            DetectedGameLabelText.Text = T("detectedGame");
            DetectButton.Content = T("detectAgain");

            GamingOptimizationsLabelText.Text = T("gamingOptimizations");
            ChooseText.Text = T("choose");
            IndependentText.Text = T("independent");
            HighPerformanceCheck.Content = T("highPerformance");
            GameModeCheck.Content = T("gameMode");
            GameDvrCheck.Content = T("gameDvr");
            GamePriorityCheck.Content = T("gamePriority");
            MemoryCleanupCheck.Content = T("memoryCleanup");
            GamePowerThrottlingCheck.Content = T("gamePowerThrottling");
            GameFullscreenOptimizationCheck.Content = T("gameFullscreenOptimization");
            BoostButton.Content = T("apply");
            MoreTweaksButton.Content = T("moreTweaks");

            SystemLabelText.Text = T("system");
            CurrentHardwareText.Text = T("currentHardware");
            MemoryLabelText.Text = T("memory");
            PowerPlanLabelText.Text = T("powerPlan");
            AdvancedLabelText.Text = T("advanced");
            FutureText.Text = T("future");
            FutureDescriptionText.Text = T("futureDescription");
            FooterText.Text = T("footer");

            TweaksTitleText.Text = T("tweaksTitle");
            TweaksSubtitleText.Text = T("tweaksSubtitle");
            BackButton.Content = T("back");
            WindowsTweaksHeader.Text = T("windowsTweaks");
            GamingTweaksHeader.Text = T("gamingTweaks");

            VisualEffectsCheck.Content = T("visualEffects");
            VisualEffectsDescription.Text = T("visualEffectsDescription");
            TransparencyCheck.Content = T("transparency");
            TransparencyDescription.Text = T("transparencyDescription");
            MenuDelayCheck.Content = T("menuDelay");
            MenuDelayDescription.Text = T("menuDelayDescription");
            MouseHoverCheck.Content = T("mouseHover");
            MouseHoverDescription.Text = T("mouseHoverDescription");

            TweaksGameModeCheck.Content = T("tweaksGameMode");
            TweaksGameModeDescription.Text = T("tweaksGameModeDescription");
            TweaksGameDvrCheck.Content = T("tweaksGameDvr");
            TweaksGameDvrDescription.Text = T("tweaksGameDvrDescription");
            TweaksHighPerformanceCheck.Content = T("tweaksHighPerformance");
            TweaksHighPerformanceDescription.Text = T("tweaksHighPerformanceDescription");

            HagsCheck.Content = T("hags");
            HagsDescription.Text = T("hagsDescription");
            GlobalPowerThrottlingCheck.Content = T("globalPowerThrottling");
            GlobalPowerThrottlingDescription.Text = T("globalPowerThrottlingDescription");
            StartupDelayCheck.Content = T("startupDelay");
            StartupDelayDescription.Text = T("startupDelayDescription");
            WindowAnimationsCheck.Content = T("windowAnimations");
            WindowAnimationsDescription.Text = T("windowAnimationsDescription");
            TaskbarAnimationsCheck.Content = T("taskbarAnimations");
            TaskbarAnimationsDescription.Text = T("taskbarAnimationsDescription");
            ExplorerThumbnailsCheck.Content = T("explorerThumbnails");
            ExplorerThumbnailsDescription.Text = T("explorerThumbnailsDescription");
            AeroPeekCheck.Content = T("aeroPeek");
            AeroPeekDescription.Text = T("aeroPeekDescription");
            CursorShadowCheck.Content = T("cursorShadow");
            CursorShadowDescription.Text = T("cursorShadowDescription");
            SmoothScrollCheck.Content = T("smoothScroll");
            SmoothScrollDescription.Text = T("smoothScrollDescription");
            TweaksInfoTitle.Text = T("tweaksInfoTitle");
            TweaksInfoText.Text = T("tweaksInfoText");

            UpdateGameUI();
            UpdateSelectionCounter();
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoadingSettings || isChangingControlState ||
                LanguageComboBox.SelectedIndex < 0 ||
                LanguageComboBox.SelectedIndex >= supportedLanguages.Length)
            {
                return;
            }

            string selectedLanguage = supportedLanguages[LanguageComboBox.SelectedIndex];
            LoadLanguage(selectedLanguage);

            if (!string.Equals(currentLanguage, selectedLanguage, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    $"The {selectedLanguage} translation file could not be loaded. English fallback is being used.",
                    "MázliBoost",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                isChangingControlState = true;
                LanguageComboBox.SelectedIndex = 0;
                isChangingControlState = false;
            }

            settings.Language = currentLanguage;
            MarkSettingsChanged();
            ApplyLocalization();
        }

        // =========================================================
        // GAME DETECTION
        // =========================================================

        private void DetectGame()
        {
            detectedGamePid = -1;
            detectedGameName = NoGameName;
            detectedProcessName = string.Empty;
            detectedExecutablePath = string.Empty;

            StatusText.Text = T("statusDetecting");

            Process[] processes;
            try
            {
                processes = Process.GetProcesses();
            }
            catch
            {
                UpdateGameUI();
                return;
            }

            try
            {
                // First prefer known game processes which own a visible window.
                Process? match = processes
                    .Where(process => SafeProcessName(process).Length > 0)
                    .Where(process => knownGames.ContainsKey(SafeProcessName(process)))
                    .OrderByDescending(SafeHasMainWindow)
                    .ThenByDescending(SafeStartTime)
                    .FirstOrDefault();

                if (match != null)
                {
                    SetDetectedGame(match, knownGames[SafeProcessName(match)]);
                }

                // Minecraft Java Edition is the only supported Java-process special case.
                if (detectedGamePid <= 0)
                {
                    Process? javaMatch = processes.FirstOrDefault(process =>
                        string.Equals(SafeProcessName(process), "javaw", StringComparison.OrdinalIgnoreCase)
                        && IsMinecraftJavaProcess(process));

                    if (javaMatch != null)
                        SetDetectedGame(javaMatch, "Minecraft");
                }
            }
            finally
            {
                foreach (Process process in processes)
                {
                    try { process.Dispose(); } catch { }
                }
            }

            UpdateGameUI();
        }

        private static string SafeProcessName(Process process)
        {
            try { return process.ProcessName; }
            catch { return string.Empty; }
        }

        private static bool SafeHasMainWindow(Process process)
        {
            try { return process.MainWindowHandle != IntPtr.Zero; }
            catch { return false; }
        }

        private static DateTime SafeStartTime(Process process)
        {
            try { return process.StartTime; }
            catch { return DateTime.MinValue; }
        }

        private bool IsMinecraftJavaProcess(Process process)
        {
            try
            {
                string title = process.MainWindowTitle ?? string.Empty;
                return title.Contains("Minecraft", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private void SetDetectedGame(Process process, string gameName)
        {
            try
            {
                detectedGamePid = process.Id;
                detectedGameName = gameName;
                detectedProcessName = process.ProcessName;

                try
                {
                    detectedExecutablePath = process.MainModule?.FileName ?? string.Empty;
                }
                catch
                {
                    detectedExecutablePath = string.Empty;
                }
            }
            catch
            {
                detectedGamePid = -1;
                detectedGameName = NoGameName;
                detectedProcessName = string.Empty;
                detectedExecutablePath = string.Empty;
            }
        }

        private void UpdateGameUI()
        {
            if (detectedGamePid > 0)
            {
                GameNameText.Text = detectedGameName;
                GameStatusText.Text = $"{detectedProcessName}.exe • PID {detectedGamePid}";
                StatusText.Text = T("statusDetected");
            }
            else
            {
                GameNameText.Text = T("noGame");
                GameStatusText.Text = T("detectHint");
                StatusText.Text = T("statusReady");
            }
        }

        private void DetectButton_Click(object sender, RoutedEventArgs e)
        {
            DetectGame();
        }

        // =========================================================
        // MAIN OPTIMIZATIONS / BOOST
        // =========================================================

        private CheckBox[] GetMainOptimizationChecks()
        {
            return new[]
            {
                HighPerformanceCheck,
                GameModeCheck,
                GameDvrCheck,
                GamePriorityCheck,
                MemoryCleanupCheck,
                GamePowerThrottlingCheck,
                GameFullscreenOptimizationCheck
            };
        }

        private void OptimizationChanged(object sender, RoutedEventArgs e)
        {
            UpdateSelectionCounter();
            MarkSettingsChanged();
        }

        private void UpdateSelectionCounter()
        {
            if (SelectedCountText == null)
                return;

            CheckBox[] checks = GetMainOptimizationChecks();
            int selected = checks.Count(check => check.IsChecked == true);
            SelectedCountText.Text = $"{T("selected")}: {selected} / {checks.Length}";
        }

        private void BoostButton_Click(object sender, RoutedEventArgs e)
        {
            CheckBox[] selectedChecks = GetMainOptimizationChecks();
            if (!selectedChecks.Any(check => check.IsChecked == true))
            {
                MessageBox.Show(
                    T("nothingSelected"),
                    "MázliBoost",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            BoostButton.IsEnabled = false;
            StatusText.Text = T("statusOptimizing");

            List<string> completed = new();
            List<string> failed = new();

            try
            {
                bool needsGameProcess =
                    GamePriorityCheck.IsChecked == true ||
                    GamePowerThrottlingCheck.IsChecked == true ||
                    GameFullscreenOptimizationCheck.IsChecked == true;

                if (needsGameProcess)
                    DetectGame();

                StatusText.Text = T("statusOptimizing");

                if (HighPerformanceCheck.IsChecked == true)
                    RecordOperation(SetHighPerformance(), T("highPerformance"), completed, failed);

                if (GameModeCheck.IsChecked == true)
                    RecordOperation(EnableGameMode(), T("gameMode"), completed, failed);

                if (GameDvrCheck.IsChecked == true)
                    RecordOperation(DisableGameCapture(), T("gameDvr"), completed, failed);

                if (GamePriorityCheck.IsChecked == true)
                {
                    if (detectedGamePid <= 0)
                    {
                        failed.Add($"{T("gamePriority")}: {T("noDetected")}");
                    }
                    else
                    {
                        bool success = SetGamePriority(detectedGamePid, out string error);
                        RecordOperation(success, T("gamePriority"), completed, failed, error);
                    }
                }

                if (MemoryCleanupCheck.IsChecked == true)
                {
                    // This only collects unused memory owned by MázliBoost itself.
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    completed.Add(T("memoryCleanup"));
                }

                if (GamePowerThrottlingCheck.IsChecked == true)
                {
                    if (detectedGamePid <= 0)
                    {
                        failed.Add($"{T("gamePowerThrottling")}: {T("noDetected")}");
                    }
                    else
                    {
                        bool success = SetGamePowerThrottling(detectedGamePid, out string error);
                        RecordOperation(success, T("gamePowerThrottling"), completed, failed, error);
                    }
                }

                if (GameFullscreenOptimizationCheck.IsChecked == true)
                {
                    if (detectedGamePid <= 0)
                    {
                        failed.Add($"{T("gameFullscreenOptimization")}: {T("noDetected")}");
                    }
                    else
                    {
                        bool success = SetGameFullscreenOptimization(detectedGamePid, true, out string error);
                        RecordOperation(success, T("gameFullscreenOptimization"), completed, failed, error);
                    }
                }

                LoadSystemInfo();
                StatusText.Text = failed.Count == 0 ? T("statusComplete") : T("error");
                ShowOptimizationResult(completed, failed);
            }
            catch (Exception ex)
            {
                StatusText.Text = T("error");
                MessageBox.Show(
                    ex.Message,
                    "MázliBoost",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                BoostButton.IsEnabled = true;
            }
        }

        private static void RecordOperation(
            bool success,
            string operationName,
            List<string> completed,
            List<string> failed,
            string? error = null)
        {
            if (success)
                completed.Add(operationName);
            else
                failed.Add(string.IsNullOrWhiteSpace(error) ? operationName : $"{operationName}: {error}");
        }

        // =========================================================
        // POWER PLAN
        // =========================================================

        private bool SetHighPerformance()
        {
            if (string.IsNullOrWhiteSpace(previousPowerPlanGuid))
                previousPowerPlanGuid = GetActivePowerPlanGuid();

            return RunPowerCfg("/setactive SCHEME_MIN", requireElevation: true);
        }

        private bool RestorePreviousPowerPlan()
        {
            if (string.IsNullOrWhiteSpace(previousPowerPlanGuid))
                return true;

            bool restored = RunPowerCfg($"/setactive {previousPowerPlanGuid}", requireElevation: true);
            if (restored)
                previousPowerPlanGuid = null;

            return restored;
        }

        private bool RunPowerCfg(string arguments, bool requireElevation)
        {
            try
            {
                ProcessStartInfo startInfo = new()
                {
                    FileName = "powercfg.exe",
                    Arguments = arguments,
                    UseShellExecute = requireElevation,
                    CreateNoWindow = true
                };

                if (requireElevation)
                    startInfo.Verb = "runas";
                else
                {
                    startInfo.RedirectStandardOutput = true;
                    startInfo.RedirectStandardError = true;
                }

                using Process? process = Process.Start(startInfo);
                if (process == null)
                    return false;

                process.WaitForExit();
                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private string? GetActivePowerPlanGuid()
        {
            try
            {
                ProcessStartInfo startInfo = new()
                {
                    FileName = "powercfg.exe",
                    Arguments = "/getactivescheme",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using Process? process = Process.Start(startInfo);
                if (process == null)
                    return null;

                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                Match match = Regex.Match(
                    output,
                    @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

                return match.Success ? match.Value : null;
            }
            catch
            {
                return null;
            }
        }

        // =========================================================
        // GAME MODE / GAME DVR
        // =========================================================

        private bool EnableGameMode()
        {
            return ApplyCurrentUserRegistryValue(
                @"Software\Microsoft\GameBar",
                "AutoGameModeEnabled",
                1,
                RegistryValueKind.DWord);
        }

        private bool DisableGameCapture()
        {
            bool first = ApplyCurrentUserRegistryValue(
                @"Software\Microsoft\Windows\CurrentVersion\GameDVR",
                "AppCaptureEnabled",
                0,
                RegistryValueKind.DWord);

            if (!first)
                return false;

            bool second = ApplyCurrentUserRegistryValue(
                @"System\GameConfigStore",
                "GameDVR_Enabled",
                0,
                RegistryValueKind.DWord);

            if (!second)
            {
                RestoreCurrentUserRegistryValue(
                    @"Software\Microsoft\Windows\CurrentVersion\GameDVR",
                    "AppCaptureEnabled");
                return false;
            }

            return true;
        }

        // =========================================================
        // GAME PROCESS OPERATIONS
        // =========================================================

        private bool SetGamePriority(int processId, out string error)
        {
            error = string.Empty;

            try
            {
                using Process process = Process.GetProcessById(processId);
                if (process.HasExited)
                {
                    error = "The game process has already exited.";
                    return false;
                }

                if (!previousGamePriorities.ContainsKey(processId))
                    previousGamePriorities[processId] = process.PriorityClass;

                process.PriorityClass = ProcessPriorityClass.High;
                process.Refresh();

                if (process.PriorityClass != ProcessPriorityClass.High)
                {
                    error = $"Windows returned {process.PriorityClass} instead of High.";
                    return false;
                }

                return true;
            }
            catch (Win32Exception ex)
            {
                error = ex.Message;
                return false;
            }
            catch (InvalidOperationException ex)
            {
                error = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void RestorePreviousGamePriorities()
        {
            foreach ((int processId, ProcessPriorityClass priority) in previousGamePriorities)
            {
                try
                {
                    using Process process = Process.GetProcessById(processId);
                    if (!process.HasExited)
                        process.PriorityClass = priority;
                }
                catch
                {
                    // The game may have exited or Windows may deny access.
                }
            }

            previousGamePriorities.Clear();
        }

        private bool SetGamePowerThrottling(int processId, out string error)
        {
            error = string.Empty;

            try
            {
                using Process process = Process.GetProcessById(processId);
                PROCESS_POWER_THROTTLING_STATE state = new()
                {
                    Version = 1,
                    ControlMask = ProcessPowerThrottlingExecutionSpeed,
                    StateMask = 0
                };

                if (!SetProcessInformation(
                        process.Handle,
                        ProcessPowerThrottlingInformationClass,
                        ref state,
                        (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>()))
                {
                    error = new Win32Exception(Marshal.GetLastWin32Error()).Message;
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private bool SetGameFullscreenOptimization(int processId, bool disable, out string error)
        {
            error = string.Empty;

            try
            {
                string executablePath = detectedExecutablePath;
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    using Process process = Process.GetProcessById(processId);
                    executablePath = process.MainModule?.FileName ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    error = "The executable path could not be read.";
                    return false;
                }

                const string keyPath =
                    @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";

                if (disable)
                {
                    return ApplyCurrentUserRegistryValue(
                        keyPath,
                        executablePath,
                        "~ DISABLEDXMAXIMIZEDWINDOWEDMODE",
                        RegistryValueKind.String);
                }

                return RestoreCurrentUserRegistryValue(keyPath, executablePath);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // =========================================================
        // SYSTEM INFORMATION
        // =========================================================

        private void LoadSystemInfo()
        {
            CpuText.Text = GetCpuName();
            RamText.Text = $"{GetRamGB():0.0} GB";
            PowerText.Text = GetPowerPlan();
        }

        private string GetCpuName()
        {
            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
                    @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");

                string? value = key?.GetValue("ProcessorNameString") as string;
                return string.IsNullOrWhiteSpace(value) ? "Unknown CPU" : value.Trim();
            }
            catch
            {
                return "Unknown CPU";
            }
        }

        private double GetRamGB()
        {
            MEMORYSTATUSEX memory = new()
            {
                dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>()
            };

            if (!GlobalMemoryStatusEx(ref memory))
                return 0;

            return memory.ullTotalPhys / 1024d / 1024d / 1024d;
        }

        private string GetPowerPlan()
        {
            try
            {
                ProcessStartInfo startInfo = new()
                {
                    FileName = "powercfg.exe",
                    Arguments = "/getactivescheme",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using Process? process = Process.Start(startInfo);
                if (process == null)
                    return "Unknown";

                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                Match match = Regex.Match(output, @"\((.*?)\)");
                return match.Success ? match.Groups[1].Value : "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        // =========================================================
        // MORE TWEAKS NAVIGATION
        // =========================================================

        private void MoreTweaksButton_Click(object sender, RoutedEventArgs e)
        {
            HomePage.Visibility = Visibility.Collapsed;
            TweaksPage.Visibility = Visibility.Visible;
            StatusText.Text = T("statusReady");
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            TweaksPage.Visibility = Visibility.Collapsed;
            HomePage.Visibility = Visibility.Visible;
            StatusText.Text = T("statusReady");
        }

        // =========================================================
        // REGISTRY BACKUP HELPERS
        // =========================================================

        private static string MakeRegistryBackupKey(string keyPath, string valueName)
        {
            return keyPath + "|" + valueName;
        }

        private void CaptureCurrentUserRegistryValue(string keyPath, string valueName)
        {
            string backupKey = MakeRegistryBackupKey(keyPath, valueName);
            if (currentUserBackups.ContainsKey(backupKey))
                return;

            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath, writable: false);
            if (key == null || key.GetValue(valueName, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames) == null)
            {
                currentUserBackups[backupKey] = new RegistryBackup { Existed = false };
                return;
            }

            currentUserBackups[backupKey] = new RegistryBackup
            {
                Existed = true,
                Value = key.GetValue(valueName, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames),
                Kind = key.GetValueKind(valueName)
            };
        }

        private void CaptureLocalMachineRegistryValue(string keyPath, string valueName)
        {
            string backupKey = MakeRegistryBackupKey(keyPath, valueName);
            if (localMachineBackups.ContainsKey(backupKey))
                return;

            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(keyPath, writable: false);
            if (key == null || key.GetValue(valueName, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames) == null)
            {
                localMachineBackups[backupKey] = new RegistryBackup { Existed = false };
                return;
            }

            localMachineBackups[backupKey] = new RegistryBackup
            {
                Existed = true,
                Value = key.GetValue(valueName, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames),
                Kind = key.GetValueKind(valueName)
            };
        }

        private bool ApplyCurrentUserRegistryValue(
            string keyPath,
            string valueName,
            object value,
            RegistryValueKind kind)
        {
            CaptureCurrentUserRegistryValue(keyPath, valueName);

            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
            if (key == null)
                return false;

            key.SetValue(valueName, value, kind);
            return true;
        }

        private bool ApplyLocalMachineRegistryValue(
            string keyPath,
            string valueName,
            object value,
            RegistryValueKind kind)
        {
            CaptureLocalMachineRegistryValue(keyPath, valueName);

            using RegistryKey? key = Registry.LocalMachine.CreateSubKey(keyPath, writable: true);
            if (key == null)
                return false;

            key.SetValue(valueName, value, kind);
            return true;
        }

        private bool RestoreCurrentUserRegistryValue(string keyPath, string valueName)
        {
            string backupKey = MakeRegistryBackupKey(keyPath, valueName);
            if (!currentUserBackups.TryGetValue(backupKey, out RegistryBackup? backup))
                return true;

            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
            if (key == null)
                return false;

            if (backup.Existed)
                key.SetValue(valueName, backup.Value!, backup.Kind);
            else
                key.DeleteValue(valueName, throwOnMissingValue: false);

            return true;
        }

        private bool RestoreLocalMachineRegistryValue(string keyPath, string valueName)
        {
            string backupKey = MakeRegistryBackupKey(keyPath, valueName);
            if (!localMachineBackups.TryGetValue(backupKey, out RegistryBackup? backup))
                return true;

            using RegistryKey? key = Registry.LocalMachine.CreateSubKey(keyPath, writable: true);
            if (key == null)
                return false;

            if (backup.Existed)
                key.SetValue(valueName, backup.Value!, backup.Kind);
            else
                key.DeleteValue(valueName, throwOnMissingValue: false);

            return true;
        }

        private void RollBackSessionRegistryChanges()
        {
            foreach ((string backupKey, RegistryBackup backup) in currentUserBackups)
            {
                try { RestoreRegistryBackup(Registry.CurrentUser, backupKey, backup); }
                catch { }
            }

            foreach ((string backupKey, RegistryBackup backup) in localMachineBackups)
            {
                try { RestoreRegistryBackup(Registry.LocalMachine, backupKey, backup); }
                catch { }
            }
        }

        private static void RestoreRegistryBackup(
            RegistryKey root,
            string backupKey,
            RegistryBackup backup)
        {
            int separator = backupKey.LastIndexOf('|');
            if (separator <= 0 || separator >= backupKey.Length - 1)
                return;

            string keyPath = backupKey[..separator];
            string valueName = backupKey[(separator + 1)..];

            using RegistryKey? key = root.CreateSubKey(keyPath, writable: true);
            if (key == null)
                return;

            if (backup.Existed)
                key.SetValue(valueName, backup.Value!, backup.Kind);
            else
                key.DeleteValue(valueName, throwOnMissingValue: false);
        }

        private void HandleCurrentUserTweak(
            CheckBox checkBox,
            string keyPath,
            string valueName,
            object enabledValue,
            RegistryValueKind valueKind,
            bool requiresRestart = false)
        {
            if (isLoadingSettings || isChangingControlState)
                return;

            bool enabled = checkBox.IsChecked == true;

            try
            {
                bool success = enabled
                    ? ApplyCurrentUserRegistryValue(keyPath, valueName, enabledValue, valueKind)
                    : RestoreCurrentUserRegistryValue(keyPath, valueName);

                if (!success)
                    throw new InvalidOperationException("The registry operation could not be completed.");

                MarkSettingsChanged();
                if (requiresRestart)
                    MessageBox.Show(T("restartRequired"), "MázliBoost", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                RevertCheckBox(checkBox, !enabled);
                ShowTweakError(ex);
            }
        }

        private void HandleLocalMachineTweak(
            CheckBox checkBox,
            string keyPath,
            string valueName,
            object enabledValue,
            RegistryValueKind valueKind,
            bool requiresRestart = false)
        {
            if (isLoadingSettings || isChangingControlState)
                return;

            bool enabled = checkBox.IsChecked == true;

            try
            {
                bool success = enabled
                    ? ApplyLocalMachineRegistryValue(keyPath, valueName, enabledValue, valueKind)
                    : RestoreLocalMachineRegistryValue(keyPath, valueName);

                if (!success)
                    throw new InvalidOperationException("The registry operation could not be completed.");

                MarkSettingsChanged();
                if (requiresRestart)
                    MessageBox.Show(T("restartRequired"), "MázliBoost", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                RevertCheckBox(checkBox, !enabled);
                ShowTweakError(ex);
            }
        }

        private void RevertCheckBox(CheckBox checkBox, bool value)
        {
            isChangingControlState = true;
            checkBox.IsChecked = value;
            isChangingControlState = false;
        }

        private void ShowTweakError(Exception exception)
        {
            string message = exception is UnauthorizedAccessException ||
                             exception is System.Security.SecurityException
                ? T("adminRequired")
                : exception.Message;

            MessageBox.Show(
                message,
                T("error"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        // =========================================================
        // WINDOWS TWEAK EVENT HANDLERS
        // =========================================================

        private void VisualEffectsCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                VisualEffectsCheck,
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects",
                "VisualFXSetting",
                3,
                RegistryValueKind.DWord);
        }

        private void TransparencyCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                TransparencyCheck,
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "EnableTransparency",
                0,
                RegistryValueKind.DWord);
        }

        private void MenuDelayCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                MenuDelayCheck,
                @"Control Panel\Desktop",
                "MenuShowDelay",
                "100",
                RegistryValueKind.String);
        }

        private void MouseHoverCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                MouseHoverCheck,
                @"Control Panel\Mouse",
                "MouseHoverTime",
                "100",
                RegistryValueKind.String);
        }

        private void TweaksGameModeCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (isLoadingSettings || isChangingControlState)
                return;

            bool enabled = TweaksGameModeCheck.IsChecked == true;
            try
            {
                bool success = enabled
                    ? EnableGameMode()
                    : RestoreCurrentUserRegistryValue(@"Software\Microsoft\GameBar", "AutoGameModeEnabled");

                if (!success)
                    throw new InvalidOperationException("The Game Mode registry setting could not be changed.");

                MarkSettingsChanged();
            }
            catch (Exception ex)
            {
                RevertCheckBox(TweaksGameModeCheck, !enabled);
                ShowTweakError(ex);
            }
        }

        private void TweaksGameDvrCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (isLoadingSettings || isChangingControlState)
                return;

            bool enabled = TweaksGameDvrCheck.IsChecked == true;
            try
            {
                bool success;
                if (enabled)
                {
                    success = DisableGameCapture();
                }
                else
                {
                    bool first = RestoreCurrentUserRegistryValue(
                        @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled");
                    bool second = RestoreCurrentUserRegistryValue(
                        @"System\GameConfigStore", "GameDVR_Enabled");
                    success = first && second;
                }

                if (!success)
                    throw new InvalidOperationException("The Game DVR registry settings could not be changed.");

                MarkSettingsChanged();
            }
            catch (Exception ex)
            {
                RevertCheckBox(TweaksGameDvrCheck, !enabled);
                ShowTweakError(ex);
            }
        }

        private void TweaksHighPerformanceCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (isLoadingSettings || isChangingControlState)
                return;

            bool enabled = TweaksHighPerformanceCheck.IsChecked == true;
            bool success = enabled ? SetHighPerformance() : RestorePreviousPowerPlan();

            if (!success)
            {
                RevertCheckBox(TweaksHighPerformanceCheck, !enabled);
                MessageBox.Show(T("adminRequired"), T("error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MarkSettingsChanged();
            LoadSystemInfo();
        }

        private void HagsCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleLocalMachineTweak(
                HagsCheck,
                @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers",
                "HwSchMode",
                2,
                RegistryValueKind.DWord,
                requiresRestart: true);
        }

        private void GlobalPowerThrottlingCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleLocalMachineTweak(
                GlobalPowerThrottlingCheck,
                @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling",
                "PowerThrottlingOff",
                1,
                RegistryValueKind.DWord);
        }

        private void StartupDelayCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                StartupDelayCheck,
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize",
                "StartupDelayInMSec",
                0,
                RegistryValueKind.DWord);
        }

        private void WindowAnimationsCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                WindowAnimationsCheck,
                @"Control Panel\Desktop\WindowMetrics",
                "MinAnimate",
                "0",
                RegistryValueKind.String);
        }

        private void TaskbarAnimationsCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                TaskbarAnimationsCheck,
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                "TaskbarAnimations",
                0,
                RegistryValueKind.DWord);
        }

        private void ExplorerThumbnailsCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                ExplorerThumbnailsCheck,
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                "DisableThumbnails",
                1,
                RegistryValueKind.DWord);
        }

        private void AeroPeekCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                AeroPeekCheck,
                @"Software\Microsoft\Windows\DWM",
                "EnableAeroPeek",
                0,
                RegistryValueKind.DWord);
        }

        private void CursorShadowCheck_Changed(object sender, RoutedEventArgs e)
        {
            HandleCurrentUserTweak(
                CursorShadowCheck,
                @"Control Panel\Cursors",
                "CursorShadow",
                0,
                RegistryValueKind.DWord);
        }

        private void SmoothScrollCheck_Changed(object sender, RoutedEventArgs e)
        {
            // This option currently stores the user's preference only. No unsupported
            // system-wide registry bit is modified behind the user's back.
            if (isLoadingSettings || isChangingControlState)
                return;

            MarkSettingsChanged();
        }

        // =========================================================
        // RESULT DIALOG
        // =========================================================

        private void ShowOptimizationResult(List<string> completed, List<string> failed)
        {
            StringBuilder builder = new();
            builder.AppendLine(T("optimizationComplete"));
            builder.AppendLine();

            if (completed.Count == 0 && failed.Count == 0)
                builder.AppendLine(T("noOptimization"));

            foreach (string item in completed)
                builder.AppendLine("✓ " + item);

            if (failed.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine(T("error") + ":");
                foreach (string item in failed)
                    builder.AppendLine("✗ " + item);
            }

            builder.AppendLine();
            builder.AppendLine(detectedGamePid > 0
                ? $"{T("detected")}: {detectedGameName} ({detectedProcessName}.exe, PID {detectedGamePid})"
                : T("noDetected"));

            MessageBox.Show(
                builder.ToString(),
                "MázliBoost",
                MessageBoxButton.OK,
                failed.Count == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        // =========================================================
        // SPLASH SCREEN
        // =========================================================

        private void LoadScaledSplashImages()
        {
            ConfigureSplashImage(EngineSplashImage, "Splash/engine.png", 900);
            ConfigureSplashImage(StudioSplashImage, "Splash/studio.png", 700);
        }

        private static void ConfigureSplashImage(Image image, string resourcePath, int decodePixelWidth)
        {
            try
            {
                BitmapImage bitmap = new();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(
                    "pack://application:,,,/" + resourcePath,
                    UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = decodePixelWidth;
                bitmap.EndInit();
                bitmap.Freeze();
                image.Source = bitmap;
            }
            catch
            {
                // The application remains usable if a splash image is missing.
            }
        }

        private void StartSplashAnimation()
        {
            SplashOverlay.Visibility = Visibility.Visible;
            EngineSplashImage.Visibility = Visibility.Visible;
            StudioSplashImage.Visibility = Visibility.Hidden;
            EngineSplashImage.Opacity = 0;
            StudioSplashImage.Opacity = 0;

            DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(650));
            fadeIn.Completed += (_, _) => HoldEngineSplash();
            EngineSplashImage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void HoldEngineSplash()
        {
            DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(650) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                FadeOutEngineSplash();
            };
            timer.Start();
        }

        private void FadeOutEngineSplash()
        {
            DoubleAnimation fadeOut = new(1, 0, TimeSpan.FromMilliseconds(500));
            fadeOut.Completed += (_, _) =>
            {
                EngineSplashImage.Visibility = Visibility.Hidden;
                StudioSplashImage.Visibility = Visibility.Visible;
                FadeInStudioSplash();
            };
            EngineSplashImage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        private void FadeInStudioSplash()
        {
            DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(650));
            fadeIn.Completed += (_, _) => HoldStudioSplash();
            StudioSplashImage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void HoldStudioSplash()
        {
            DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(650) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                FadeOutStudioSplash();
            };
            timer.Start();
        }

        private void FadeOutStudioSplash()
        {
            DoubleAnimation fadeOut = new(1, 0, TimeSpan.FromMilliseconds(500));
            fadeOut.Completed += (_, _) =>
            {
                SplashOverlay.Visibility = Visibility.Collapsed;
                FadeInMainContent();
            };
            StudioSplashImage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        private void FadeInMainContent()
        {
            DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(450));
            MainContent.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }
    }
}
