using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using WellPaper.Models;
using WellPaper.Services;
using DrawingColor = System.Drawing.Color;
using DrawingPoint = System.Drawing.Point;
using WinForms = System.Windows.Forms;

namespace WellPaper
{
    public partial class WallpaperWindow : Window
    {
        private const string AssetsHost = "wellpaper.assets";
        private const string MediaHost = "wellpaper.media";

        private readonly DesktopWallpaperHost _desktopHost = new DesktopWallpaperHost();
        private readonly TaskCompletionSource<bool> _webViewReadyTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly SemaphoreSlim _stateSyncLock = new SemaphoreSlim(1, 1);
        private readonly DispatcherTimer _parallaxTimer;
        private readonly MouseTrackerService _mouseTracker;
        private DrawingPoint _lastCursorPos = new DrawingPoint(int.MinValue, int.MinValue);
        private IntPtr _hwnd = IntPtr.Zero;
        private bool _isWebViewReady;
        private bool _isDetached;
        private WallpaperItem _currentWallpaper = AppStateService.CreateBuiltInAurora();
        private string? _mappedMediaFolder;

        private string _interactiveTheme = "white";
        private int _interactiveDensity = 50;
        private bool _videoAsciiEnabled;
        private string _videoAsciiColorMode = "original";
        private int _videoAsciiDensity = 50;
        private string _videoAsciiCharset = "classic";
        private int _videoAsciiBgOpacity = 18;
        private bool _videoAsciiCursorGlow = true;

        private bool ShouldTrackMouseForCurrentWallpaper =>
            _currentWallpaper.IsInteractive
            || (_currentWallpaper.Kind == WallpaperKind.Video && _videoAsciiEnabled && _videoAsciiCursorGlow);

        private int _filterBrightness = 100;
        private int _filterContrast = 100;
        private int _filterSaturation = 100;
        private int _filterBlur = 0;

        public bool DeepGameModeSuspend { get; set; } = true;

        public bool IsManuallyPaused { get; private set; }

        public bool IsFullscreenAutoPaused { get; private set; }

        public bool IsSessionLocked { get; private set; }

        public bool IsBatteryPaused { get; private set; }

        public bool IsSuspended { get; private set; }

        public bool IsEffectivelyPaused => IsManuallyPaused || IsFullscreenAutoPaused || IsSessionLocked || IsBatteryPaused;

        private bool ShouldSuspendWebView => IsSessionLocked || (IsFullscreenAutoPaused && DeepGameModeSuspend);

        public int VolumePercent { get; private set; }

        public double PlaybackSpeed { get; private set; } = 1.0;

        public VideoFitMode FitMode { get; private set; } = VideoFitMode.Cover;

        public int BuiltInFpsLimit { get; private set; } = 60;

        public LivePhotoEffect PhotoEffect { get; private set; } = LivePhotoEffect.Particles;

        public WallpaperWindow()
        {
            InitializeComponent();
            _parallaxTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(33)
            };
            _parallaxTimer.Tick += OnParallaxTimerTick;
            _mouseTracker = new MouseTrackerService(
                Dispatcher,
                () => _hwnd,
                json =>
                {
                    if (_isWebViewReady && !_isDetached && !IsSuspended && !IsEffectivelyPaused
                        && ShouldTrackMouseForCurrentWallpaper && WallpaperWebView.CoreWebView2 != null)
                    {
                        WallpaperWebView.CoreWebView2.PostWebMessageAsJson(json);
                    }
                });

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnParallaxTimerTick(object? sender, EventArgs e)
        {
            if (!_isWebViewReady || _isDetached || IsSuspended || IsEffectivelyPaused
                || _currentWallpaper.Kind != WallpaperKind.Photo
                || WallpaperWebView.CoreWebView2 == null)
            {
                _parallaxTimer.Stop();
                return;
            }

            try
            {
                DrawingPoint cursor = WinForms.Cursor.Position;
                if (cursor == _lastCursorPos)
                {
                    return;
                }

                _lastCursorPos = cursor;
                System.Drawing.Rectangle screen = WinForms.SystemInformation.VirtualScreen;
                if (screen.Width <= 0 || screen.Height <= 0)
                {
                    return;
                }

                double nx = Math.Clamp(((double)(cursor.X - screen.Left) / screen.Width) * 2.0 - 1.0, -1.0, 1.0);
                double ny = Math.Clamp(((double)(cursor.Y - screen.Top) / screen.Height) * 2.0 - 1.0, -1.0, 1.0);
                string message = $"mouse:{nx.ToString("0.000", CultureInfo.InvariantCulture)},{ny.ToString("0.000", CultureInfo.InvariantCulture)}";
                WallpaperWebView.CoreWebView2.PostWebMessageAsString(message);
            }
            catch
            {
                // Ignore transient cursor or WebView2 message errors.
            }
        }

        private void UpdateInteractiveInputTimers()
        {
            bool canTrack = _isWebViewReady
                && !_isDetached
                && !IsSuspended
                && !IsEffectivelyPaused;

            bool shouldRunParallax = canTrack && _currentWallpaper.Kind == WallpaperKind.Photo;
            if (shouldRunParallax)
            {
                if (!_parallaxTimer.IsEnabled)
                {
                    _lastCursorPos = new DrawingPoint(int.MinValue, int.MinValue);
                    _parallaxTimer.Start();
                }
            }
            else if (_parallaxTimer.IsEnabled)
            {
                _parallaxTimer.Stop();
            }

            bool shouldRunMouseTracker = canTrack && ShouldTrackMouseForCurrentWallpaper;
            if (shouldRunMouseTracker)
            {
                _mouseTracker.Start();
            }
            else
            {
                _mouseTracker.Stop();
            }
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _desktopHost.Attach(_hwnd);
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (_hwnd != IntPtr.Zero && !_isDetached)
                {
                    _desktopHost.UpdateBounds(_hwnd);
                }
            });
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                string userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WellPaper",
                    "WebView2");
                Directory.CreateDirectory(userDataFolder);

                WallpaperWebView.DefaultBackgroundColor = DrawingColor.FromArgb(255, 8, 12, 24);

                var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: null,
                    userDataFolder: userDataFolder,
                    options: options);
                await WallpaperWebView.EnsureCoreWebView2Async(environment);

                CoreWebView2 core = WallpaperWebView.CoreWebView2;
                CoreWebView2Settings settings = core.Settings;
                settings.AreDefaultContextMenusEnabled = false;
                settings.AreDevToolsEnabled = false;
                settings.IsZoomControlEnabled = false;
                settings.IsStatusBarEnabled = false;
                settings.AreBrowserAcceleratorKeysEnabled = false;

                string assetsFolder = Path.Combine(AppContext.BaseDirectory, "Assets");
                if (Directory.Exists(assetsFolder))
                {
                    core.SetVirtualHostNameToFolderMapping(
                        AssetsHost,
                        assetsFolder,
                        CoreWebView2HostResourceAccessKind.Allow);
                }

                core.NavigationCompleted += OnNavigationCompleted;
                core.IsMuted = (VolumePercent <= 0) || IsEffectivelyPaused;

                _isWebViewReady = true;
                _webViewReadyTcs.TrySetResult(true);

                NavigateToWallpaper(_currentWallpaper);
                await SyncPlaybackAndSuspendStateAsync();
            }
            catch (WebView2RuntimeNotFoundException)
            {
                _webViewReadyTcs.TrySetResult(false);
                MessageBox.Show(
                    "Для работы WellPaper требуется Microsoft Edge WebView2 Runtime.\nУстановите его с официального сайта Microsoft и перезапустите приложение.",
                    "WellPaper — WebView2 не найден",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                _webViewReadyTcs.TrySetResult(false);
                MessageBox.Show(
                    $"Не удалось инициализировать WebView2:\n{ex.Message}",
                    "WellPaper — Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!_isWebViewReady || _isDetached)
            {
                return;
            }

            if (ShouldSuspendWebView)
            {
                await SyncPlaybackAndSuspendStateAsync();
                return;
            }

            await ApplyFitModeAsync();
            await ApplyPlaybackSpeedAsync();
            await ApplyBuiltInFpsLimitAsync();
            ApplyInteractiveSettings();
            ApplyVideoAsciiSettings();
            await ApplyPhotoEffectAsync();
            await ApplyImageFiltersAsync();
            await ApplyVolumeStateAsync();
            await ApplyPauseStateAsync(IsEffectivelyPaused);
            UpdateInteractiveInputTimers();
        }

        public async Task ApplyWallpaperAsync(WallpaperItem item)
        {
            _currentWallpaper = item;

            if (!_isWebViewReady)
            {
                bool ready = await _webViewReadyTcs.Task;
                if (!ready || _isDetached)
                {
                    return;
                }
            }

            if (ReferenceEquals(_currentWallpaper, item))
            {
                NavigateToWallpaper(item);
            }
        }

        private void NavigateToWallpaper(WallpaperItem item)
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            CoreWebView2 core = WallpaperWebView.CoreWebView2;

            try
            {
                if (IsSuspended || WallpaperWebView.Visibility != Visibility.Visible || core.IsSuspended)
                {
                    core.Resume();
                    WallpaperWebView.Visibility = Visibility.Visible;
                    IsSuspended = false;
                }

                if (item.Kind == WallpaperKind.BuiltInHtml)
                {
                    string assetFile = string.IsNullOrWhiteSpace(item.FilePath) ? "wallpaper.html" : item.FilePath;
                    string assetPath = Path.Combine(
                        AppContext.BaseDirectory,
                        "Assets",
                        assetFile.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(assetPath))
                    {
                        string relativeUrl = string.Join(
                            "/",
                            assetFile.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
                        core.Navigate($"https://{AssetsHost}/{relativeUrl}");
                    }
                    else
                    {
                        WallpaperWebView.NavigateToString(GetFallbackHtml());
                    }

                    UpdateInteractiveInputTimers();
                    return;
                }

                if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
                {
                    core.Navigate($"https://{AssetsHost}/wallpaper.html");
                    return;
                }

                string? directory = Path.GetDirectoryName(item.FilePath);
                string fileName = Path.GetFileName(item.FilePath);
                if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName))
                {
                    core.Navigate($"https://{AssetsHost}/wallpaper.html");
                    return;
                }

                if (!string.Equals(_mappedMediaFolder, directory, StringComparison.OrdinalIgnoreCase))
                {
                    if (_mappedMediaFolder != null)
                    {
                        core.ClearVirtualHostNameToFolderMapping(MediaHost);
                    }

                    core.SetVirtualHostNameToFolderMapping(
                        MediaHost,
                        directory,
                        CoreWebView2HostResourceAccessKind.Allow);
                    _mappedMediaFolder = directory;
                }

                string encodedName = Uri.EscapeDataString(fileName);
                if (item.Kind == WallpaperKind.Video)
                {
                    string url = $"https://{AssetsHost}/video-player.html?file={encodedName}&t={DateTime.UtcNow.Ticks}";
                    core.Navigate(url);
                }
                else if (item.Kind == WallpaperKind.Photo)
                {
                    string url = $"https://{AssetsHost}/photo-wallpaper.html?file={encodedName}&t={DateTime.UtcNow.Ticks}";
                    core.Navigate(url);
                }
                else
                {
                    string url = $"https://{MediaHost}/{encodedName}";
                    core.Navigate(url);
                }

                UpdateInteractiveInputTimers();
            }
            catch
            {
                core.Navigate($"https://{AssetsHost}/wallpaper.html");
            }
        }

        public async Task SetManualPauseAsync(bool paused)
        {
            IsManuallyPaused = paused;
            await SyncPlaybackAndSuspendStateAsync();
        }

        public async Task SetFullscreenAutoPauseAsync(bool autoPaused)
        {
            if (IsFullscreenAutoPaused == autoPaused)
            {
                return;
            }

            IsFullscreenAutoPaused = autoPaused;
            await SyncPlaybackAndSuspendStateAsync();
        }

        public async Task SetDeepGameModeSuspendAsync(bool enabled)
        {
            DeepGameModeSuspend = enabled;
            await SyncPlaybackAndSuspendStateAsync();
        }

        public async Task SetSessionLockedAsync(bool locked)
        {
            if (IsSessionLocked == locked)
            {
                return;
            }

            IsSessionLocked = locked;
            await SyncPlaybackAndSuspendStateAsync();
        }

        public async Task SetBatteryPausedAsync(bool batteryPaused)
        {
            if (IsBatteryPaused == batteryPaused)
            {
                return;
            }

            IsBatteryPaused = batteryPaused;
            await SyncPlaybackAndSuspendStateAsync();
        }

        public async Task SetVolumeAsync(int volumePercent)
        {
            VolumePercent = Math.Clamp(volumePercent, 0, 100);
            if (!IsSuspended)
            {
                await ApplyVolumeStateAsync();
            }
        }

        public async Task SetPlaybackSpeedAsync(double speed)
        {
            PlaybackSpeed = Math.Clamp(Math.Round(speed, 2), 0.25, 2.0);
            if (!IsSuspended)
            {
                await ApplyPlaybackSpeedAsync();
            }
        }

        public async Task SetVideoFitModeAsync(VideoFitMode fitMode)
        {
            FitMode = fitMode;
            if (!IsSuspended)
            {
                await ApplyFitModeAsync();
            }
        }

        public async Task SetBuiltInFpsLimitAsync(int fps)
        {
            BuiltInFpsLimit = fps == 30 ? 30 : 60;
            if (!IsSuspended)
            {
                await ApplyBuiltInFpsLimitAsync();
            }
        }

        public void SetInteractiveSettings(string theme, int density)
        {
            _interactiveTheme = theme is "white" or "matrix" or "cyan" or "red" ? theme : "white";
            _interactiveDensity = Math.Clamp(density, 0, 100);

            if (!IsSuspended)
            {
                ApplyInteractiveSettings();
            }
        }

        private void ApplyInteractiveSettings()
        {
            if (!_isWebViewReady || _isDetached || IsSuspended || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            if (!_currentWallpaper.IsInteractive)
            {
                return;
            }

            try
            {
                string json = $"{{\"type\":\"settings\",\"theme\":\"{_interactiveTheme}\",\"density\":{_interactiveDensity}}}";
                WallpaperWebView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch
            {
                // Ignore message errors while navigating or shutting down.
            }
        }

        public void SetVideoAsciiSettings(bool enabled, string colorMode, int density, string charset, int bgOpacity, bool cursorGlow)
        {
            _videoAsciiEnabled = enabled;
            _videoAsciiColorMode = colorMode is "original" or "matrix" or "red" or "cyan" or "bw" ? colorMode : "original";
            _videoAsciiDensity = Math.Clamp(density, 0, 100);
            if (charset == "terminal")
            {
                charset = "full";
            }
            _videoAsciiCharset = charset is "full" or "classic" or "minimal" or "blocks" ? charset : "classic";
            _videoAsciiBgOpacity = Math.Clamp(bgOpacity, 0, 40);
            _videoAsciiCursorGlow = cursorGlow;

            if (!IsSuspended)
            {
                ApplyVideoAsciiSettings();
            }

            UpdateInteractiveInputTimers();
        }

        private void ApplyVideoAsciiSettings()
        {
            if (!_isWebViewReady || _isDetached || IsSuspended || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            if (_currentWallpaper.Kind != WallpaperKind.Video)
            {
                return;
            }

            try
            {
                string enabledJson = _videoAsciiEnabled ? "true" : "false";
                string glowJson = _videoAsciiCursorGlow ? "true" : "false";
                string json = $"{{\"type\":\"videoAscii\",\"enabled\":{enabledJson},\"colorMode\":\"{_videoAsciiColorMode}\",\"density\":{_videoAsciiDensity},\"charset\":\"{_videoAsciiCharset}\",\"bgOpacity\":{_videoAsciiBgOpacity},\"cursorGlow\":{glowJson}}}";
                WallpaperWebView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch
            {
                // Ignore message errors while navigating or shutting down.
            }
        }

        public async Task SetPhotoEffectAsync(LivePhotoEffect effect)
        {
            PhotoEffect = effect;
            if (!IsSuspended)
            {
                await ApplyPhotoEffectAsync();
            }
        }

        public async Task SetImageFiltersAsync(int brightness, int contrast, int saturation, int blur)
        {
            _filterBrightness = Math.Clamp(brightness, 50, 150);
            _filterContrast = Math.Clamp(contrast, 50, 150);
            _filterSaturation = Math.Clamp(saturation, 0, 200);
            _filterBlur = Math.Clamp(blur, 0, 20);

            if (!IsSuspended)
            {
                await ApplyImageFiltersAsync();
            }
        }

        private async Task SyncPlaybackAndSuspendStateAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            await _stateSyncLock.WaitAsync();
            try
            {
                if (_isDetached || WallpaperWebView.CoreWebView2 == null)
                {
                    return;
                }

                CoreWebView2 core = WallpaperWebView.CoreWebView2;

                if (ShouldSuspendWebView)
                {
                    if (!IsSuspended)
                    {
                        try
                        {
                            core.IsMuted = true;
                            await ApplyPauseStateAsync(true);

                            // WebView2 requires the host control to be hidden before TrySuspendAsync succeeds.
                            _parallaxTimer.Stop();
                            _mouseTracker.Stop();
                            WallpaperWebView.Visibility = Visibility.Hidden;
                            bool suspended = await core.TrySuspendAsync();
                            IsSuspended = suspended || core.IsSuspended;
                        }
                        catch
                        {
                            IsSuspended = core.IsSuspended;
                            if (!IsSuspended)
                            {
                                WallpaperWebView.Visibility = Visibility.Visible;
                            }
                        }

                        // Re-check in case user exited fullscreen/unlocked while awaiting TrySuspendAsync.
                        if (!ShouldSuspendWebView && !_isDetached)
                        {
                            await ResumeFromSuspendInternalAsync(core);
                        }
                    }
                }
                else
                {
                    await ResumeFromSuspendInternalAsync(core);
                }
            }
            finally
            {
                _stateSyncLock.Release();
            }
        }

        private async Task ResumeFromSuspendInternalAsync(CoreWebView2 core)
        {
            try
            {
                if (IsSuspended || WallpaperWebView.Visibility != Visibility.Visible || core.IsSuspended)
                {
                    core.Resume();
                    WallpaperWebView.Visibility = Visibility.Visible;
                    IsSuspended = false;
                }
            }
            catch
            {
                WallpaperWebView.Visibility = Visibility.Visible;
                IsSuspended = false;
            }

            await ApplyBuiltInFpsLimitAsync();
            ApplyInteractiveSettings();
            ApplyVideoAsciiSettings();
            await ApplyImageFiltersAsync();
            await ApplyVolumeStateAsync();
            await ApplyPauseStateAsync(IsEffectivelyPaused);
            UpdateInteractiveInputTimers();
        }

        private async Task ApplyImageFiltersAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                bool isDefault = _filterBrightness == 100
                    && _filterContrast == 100
                    && _filterSaturation == 100
                    && _filterBlur == 0;

                string script;
                if (isDefault)
                {
                    script = """
                        (() => {
                          const style = document.getElementById('__wellpaper_filter_style');
                          if (style) style.remove();
                        })();
                        """;
                }
                else
                {
                    string b = (_filterBrightness / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                    string c = (_filterContrast / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                    string s = (_filterSaturation / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                    string bl = _filterBlur.ToString(CultureInfo.InvariantCulture);
                    string cssFilter = $"brightness({b}) contrast({c}) saturate({s}) blur({bl}px)";

                    script = $$"""
                        (() => {
                          let style = document.getElementById('__wellpaper_filter_style');
                          if (!style) {
                            style = document.createElement('style');
                            style.id = '__wellpaper_filter_style';
                            (document.head || document.documentElement).appendChild(style);
                          }
                          style.textContent = 'html { filter: {{cssFilter}} !important; }';
                        })();
                        """;
                }

                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyPhotoEffectAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string effectName = PhotoEffect switch
                {
                    LivePhotoEffect.None => "none",
                    LivePhotoEffect.Snow => "snow",
                    LivePhotoEffect.Rain => "rain",
                    LivePhotoEffect.Sparks => "sparks",
                    _ => "particles"
                };
                string script = $"if (typeof window.setEffect === 'function') {{ window.setEffect('{effectName}'); }}";
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyBuiltInFpsLimitAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string script = $"if (typeof window.setMaxFps === 'function') {{ window.setMaxFps({BuiltInFpsLimit}); }}";
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyPlaybackSpeedAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string rateLiteral = PlaybackSpeed.ToString("0.00", CultureInfo.InvariantCulture);
                string script = $"if (typeof window.setPlaybackRate === 'function') {{ window.setPlaybackRate({rateLiteral}); }} " +
                                $"else {{ document.querySelectorAll('video').forEach(el => {{ el.playbackRate = {rateLiteral}; }}); }}";
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyFitModeAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string mode = FitMode switch
                {
                    VideoFitMode.Contain => "contain",
                    VideoFitMode.Fill => "fill",
                    _ => "cover"
                };
                string script = $"if (typeof window.setFitMode === 'function') {{ window.setFitMode('{mode}'); }}";
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyVolumeStateAsync()
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                bool shouldMute = VolumePercent <= 0 || IsEffectivelyPaused;
                WallpaperWebView.CoreWebView2.IsMuted = shouldMute;

                string volLiteral = (VolumePercent / 100.0).ToString("0.###", CultureInfo.InvariantCulture);
                string script = $"if (typeof window.setVolume === 'function') {{ window.setVolume({volLiteral}); }} " +
                                $"else {{ document.querySelectorAll('video, audio').forEach(el => {{ el.volume = {volLiteral}; el.muted = {(shouldMute ? "true" : "false")}; }}); }}";
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        private async Task ApplyPauseStateAsync(bool paused)
        {
            if (!_isWebViewReady || _isDetached || WallpaperWebView.CoreWebView2 == null)
            {
                return;
            }

            try
            {
                string state = paused ? "true" : "false";
                string script = $$"""
                    (() => {
                      const paused = {{state}};
                      if (typeof window.setPaused === 'function') {
                        window.setPaused(paused);
                      } else {
                        let style = document.getElementById('__wellpaper_pause_style');
                        if (paused) {
                          if (!style) {
                            style = document.createElement('style');
                            style.id = '__wellpaper_pause_style';
                            style.textContent = '* { animation-play-state: paused !important; transition: none !important; }';
                            (document.head || document.documentElement).appendChild(style);
                          }
                          document.querySelectorAll('video, audio').forEach(el => { try { el.pause(); } catch {} });
                        } else {
                          if (style) style.remove();
                          document.querySelectorAll('video').forEach(el => { try { el.play().catch(() => {}); } catch {} });
                        }
                      }
                    })();
                    """;
                await WallpaperWebView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
                // Ignore script errors while navigating or shutting down.
            }
        }

        public void DetachAndClose()
        {
            CleanupDesktop();
            if (IsLoaded || _hwnd != IntPtr.Zero)
            {
                Close();
            }
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            CleanupDesktop();
        }

        private void CleanupDesktop()
        {
            if (_isDetached)
            {
                return;
            }

            _isDetached = true;
            _parallaxTimer.Stop();
            _mouseTracker.Dispose();
            _webViewReadyTcs.TrySetResult(false);
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;

            try
            {
                if (WallpaperWebView.CoreWebView2 != null)
                {
                    WallpaperWebView.CoreWebView2.NavigationCompleted -= OnNavigationCompleted;
                }

                WallpaperWebView.Dispose();
            }
            catch
            {
                // Ignore disposal errors during shutdown.
            }

            _desktopHost.Detach(_hwnd);
        }

        private static string GetFallbackHtml()
        {
            return """
                <!DOCTYPE html>
                <html lang="ru">
                <head>
                  <meta charset="utf-8" />
                  <style>
                    html, body { width: 100%; height: 100%; margin: 0; overflow: hidden; background: #080c18; }
                    body {
                      background: linear-gradient(125deg, #0b132b, #1c2541, #3a0ca3, #0077b6);
                      background-size: 300% 300%;
                      animation: shift 14s ease infinite;
                    }
                    body.paused { animation-play-state: paused; }
                    @keyframes shift {
                      0% { background-position: 0% 50%; }
                      50% { background-position: 100% 50%; }
                      100% { background-position: 0% 50%; }
                    }
                  </style>
                </head>
                <body>
                  <script>
                    window.setPaused = (p) => document.body.classList.toggle('paused', Boolean(p));
                  </script>
                </body>
                </html>
                """;
        }
    }
}
