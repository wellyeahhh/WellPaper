using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using WellPaper.Models;
using WellPaper.Services;
using WinForms = System.Windows.Forms;

namespace WellPaper
{
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = "WellPaper_SingleInstance_Mutex";
        private const string ShowWindowEventName = "WellPaper_ShowMainWindow_Event";

        private readonly AppStateService _stateService = new AppStateService();
        private readonly ObservableCollection<WallpaperItem> _wallpapers = new ObservableCollection<WallpaperItem>();

        private Mutex? _singleInstanceMutex;
        private bool _ownsMutex;
        private EventWaitHandle? _showWindowEvent;
        private ManualResetEventSlim? _shutdownEvent;
        private Thread? _activationListenerThread;

        private AppSettings _settings = new AppSettings();
        private WallpaperWindow? _wallpaperWindow;
        private MainWindow? _mainWindow;
        private TrayIconService? _trayIconService;
        private FullscreenMonitorService? _fullscreenMonitor;
        private WallpaperRotationService? _rotationService;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out _ownsMutex);
            if (!_ownsMutex)
            {
                SignalExistingInstance();
                Shutdown();
                return;
            }

            StartActivationListener();

            _settings = _stateService.Load();
            string resolvedLang = LocalizationService.NormalizeOrDetect(_settings.Language);
            _settings.Language = resolvedLang;
            LocalizationService.ApplyLanguage(resolvedLang);
            LocalizationService.LanguageChanged += OnLanguageChanged;
            _settings.StartWithWindows = StartupService.IsEnabled();

            var favoriteSet = new HashSet<string>(_settings.FavoriteWallpaperIds, StringComparer.OrdinalIgnoreCase);

            foreach (WallpaperItem builtIn in AppStateService.CreateBuiltInWallpapers())
            {
                builtIn.IsFavorite = favoriteSet.Contains(builtIn.Id);
                _wallpapers.Add(builtIn);
            }
            AppStateService.ApplyLocalizedBuiltInDescriptions(_wallpapers);

            WallpaperItem aurora = _wallpapers[0];

            foreach (WallpaperItem custom in _settings.CustomWallpapers.Where(w => !string.IsNullOrWhiteSpace(w.FilePath)))
            {
                custom.IsBuiltIn = false;
                custom.IsFavorite = favoriteSet.Contains(custom.Id);
                _wallpapers.Add(custom);
            }

            WallpaperItem selected = _wallpapers.FirstOrDefault(w =>
                string.Equals(w.Id, _settings.SelectedWallpaperId, StringComparison.OrdinalIgnoreCase))
                ?? aurora;

            // Fall back cleanly if the previously selected file was moved or deleted.
            if (!selected.IsBuiltIn && !File.Exists(selected.FilePath))
            {
                selected = aurora;
                _settings.SelectedWallpaperId = aurora.Id;
                _stateService.Save(_settings);
            }

            // Rotate immediately if auto-rotation is set to "On Startup".
            if (_settings.AutoRotateEnabled && _settings.AutoRotateInterval == RotationInterval.OnStartup)
            {
                WallpaperItem? rotated = WallpaperRotationService.PickNextWallpaper(
                    _wallpapers,
                    selected.Id,
                    _settings.AutoRotateSource);
                if (rotated != null)
                {
                    selected = rotated;
                    _settings.SelectedWallpaperId = selected.Id;
                    _stateService.Save(_settings);
                }
            }

            selected.IsSelected = true;

            _wallpaperWindow = new WallpaperWindow
            {
                DeepGameModeSuspend = _settings.DeepGameModeSuspend
            };
            _wallpaperWindow.Show();
            _ = _wallpaperWindow.SetVolumeAsync(_settings.Volume);
            _ = _wallpaperWindow.SetPlaybackSpeedAsync(_settings.PlaybackSpeed);
            _ = _wallpaperWindow.SetVideoFitModeAsync(_settings.VideoFitMode);
            _ = _wallpaperWindow.SetPhotoEffectAsync(_settings.PhotoEffect);
            _ = _wallpaperWindow.SetBuiltInFpsLimitAsync(_settings.BuiltInFpsLimit);
            (string initialInteractiveTheme, int initialInteractiveDensity) =
                AppStateService.GetInteractiveSceneSettings(_settings, selected.Id);
            _wallpaperWindow.SetInteractiveSettings(initialInteractiveTheme, initialInteractiveDensity);
            _wallpaperWindow.SetVideoAsciiSettings(
                _settings.VideoAsciiEnabled,
                _settings.VideoAsciiColorMode,
                _settings.VideoAsciiDensity,
                _settings.VideoAsciiCharset,
                _settings.VideoAsciiBgOpacity,
                _settings.VideoAsciiCursorGlow);
            _ = _wallpaperWindow.SetImageFiltersAsync(
                _settings.FilterBrightness,
                _settings.FilterContrast,
                _settings.FilterSaturation,
                _settings.FilterBlur);
            _ = _wallpaperWindow.SetBatteryPausedAsync(_settings.PauseOnBattery && IsRunningOnBattery());
            _ = _wallpaperWindow.ApplyWallpaperAsync(selected);

            _fullscreenMonitor = new FullscreenMonitorService(_settings.AutoPauseFullscreen);
            _fullscreenMonitor.FullscreenStateChanged += isFullscreen =>
            {
                _ = Dispatcher.InvokeAsync(async () =>
                {
                    if (_wallpaperWindow == null)
                    {
                        return;
                    }

                    await _wallpaperWindow.SetFullscreenAutoPauseAsync(isFullscreen);
                    SyncPauseIndicators();
                });
            };

            _rotationService = new WallpaperRotationService();
            _rotationService.RotateRequested += OnRotationRequested;
            _rotationService.Configure(_settings.AutoRotateEnabled, _settings.AutoRotateInterval);

            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            _trayIconService = new TrayIconService(
                onOpenMainWindow: () => Dispatcher.InvokeAsync(ShowMainWindow),
                onTogglePause: () => Dispatcher.InvokeAsync(async () => await ToggleManualPauseAsync()),
                onExit: () => Dispatcher.InvokeAsync(ExitApplication));

            _mainWindow = new MainWindow(
                _wallpapers,
                _settings,
                _stateService.StateFilePath,
                _stateService.ThumbnailsDirectory,
                _stateService.WorkshopDirectory,
                onSelectWallpaper: SelectWallpaperAsync,
                onRemoveWallpaper: RemoveWallpaperAsync,
                onRenameWallpaper: RenameWallpaper,
                onToggleFavorite: ToggleFavorite,
                onTogglePause: ToggleManualPauseAsync,
                onVolumeChanged: OnVolumeChangedAsync,
                onPlaybackSpeedChanged: OnPlaybackSpeedChangedAsync,
                onVideoFitModeChanged: OnVideoFitModeChangedAsync,
                onPhotoEffectChanged: OnPhotoEffectChangedAsync,
                onImageFiltersChanged: OnImageFiltersChangedAsync,
                onAutoRotateSettingsChanged: OnAutoRotateSettingsChanged,
                onAutoPauseChanged: enabled => _fullscreenMonitor?.SetEnabled(enabled),
                onDeepGameModeChanged: OnDeepGameModeChangedAsync,
                onBuiltInFpsLimitChanged: OnBuiltInFpsLimitChangedAsync,
                onInteractiveSettingsChanged: (theme, density) => _wallpaperWindow?.SetInteractiveSettings(theme, density),
                onVideoAsciiSettingsChanged: (enabled, mode, density, charset, bgOpacity, cursorGlow) =>
                    _wallpaperWindow?.SetVideoAsciiSettings(enabled, mode, density, charset, bgOpacity, cursorGlow),
                onPauseOnBatteryChanged: OnPauseOnBatteryChangedAsync,
                onStartWithWindowsChanged: StartupService.SetEnabled,
                onSaveSettings: SaveSettings,
                onRequestExit: ExitApplication);

            SyncPauseIndicators();

            bool startMinimized = e.Args.Any(arg =>
                string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase));
            if (startMinimized)
            {
                _mainWindow.EnterTrayMemorySaver();
            }
            else
            {
                _mainWindow.Show();
                _ = LoadCustomThumbnailsAsync();
            }

            _ = _mainWindow.CheckForUpdatesInBackgroundAsync();
        }

        private async void OnRotationRequested()
        {
            if (_wallpaperWindow == null || _wallpaperWindow.IsEffectivelyPaused)
            {
                return;
            }

            WallpaperItem? next = WallpaperRotationService.PickNextWallpaper(
                _wallpapers,
                _settings.SelectedWallpaperId,
                _settings.AutoRotateSource);
            if (next != null)
            {
                await SelectWallpaperAsync(next);
            }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            bool? locked = e.Reason switch
            {
                SessionSwitchReason.SessionLock
                    or SessionSwitchReason.ConsoleDisconnect
                    or SessionSwitchReason.RemoteDisconnect => true,
                SessionSwitchReason.SessionUnlock
                    or SessionSwitchReason.ConsoleConnect
                    or SessionSwitchReason.RemoteConnect => false,
                _ => null
            };

            if (locked == null)
            {
                return;
            }

            _ = Dispatcher.InvokeAsync(async () =>
            {
                if (_wallpaperWindow == null)
                {
                    return;
                }

                await _wallpaperWindow.SetSessionLockedAsync(locked.Value);
                SyncPauseIndicators();
            });
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            _ = Dispatcher.InvokeAsync(async () =>
            {
                if (_wallpaperWindow == null)
                {
                    return;
                }

                switch (e.Mode)
                {
                    case PowerModes.StatusChange:
                        await _wallpaperWindow.SetBatteryPausedAsync(_settings.PauseOnBattery && IsRunningOnBattery());
                        break;
                    case PowerModes.Suspend:
                        await _wallpaperWindow.SetSessionLockedAsync(true);
                        break;
                    case PowerModes.Resume:
                        await _wallpaperWindow.SetBatteryPausedAsync(_settings.PauseOnBattery && IsRunningOnBattery());
                        await _wallpaperWindow.SetSessionLockedAsync(false);
                        break;
                }

                SyncPauseIndicators();
            });
        }

        private static bool IsRunningOnBattery()
        {
            try
            {
                return WinForms.SystemInformation.PowerStatus.PowerLineStatus == WinForms.PowerLineStatus.Offline;
            }
            catch
            {
                return false;
            }
        }

        private async Task LoadCustomThumbnailsAsync()
        {
            bool anyPathUpdated = false;
            foreach (WallpaperItem item in _wallpapers.Where(w => w.Kind == WallpaperKind.Video || w.Kind == WallpaperKind.Photo).ToList())
            {
                (ImageSource? image, string? savedPath) = await ShellThumbnailService.GetOrCreateThumbnailAsync(
                    item.Id,
                    item.FilePath,
                    _stateService.ThumbnailsDirectory,
                    item.ThumbnailPath);

                if (image != null || !string.IsNullOrWhiteSpace(savedPath))
                {
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (image != null)
                        {
                            item.Thumbnail = image;
                        }

                        if (!string.IsNullOrWhiteSpace(savedPath) && item.ThumbnailPath != savedPath)
                        {
                            item.ThumbnailPath = savedPath;
                            anyPathUpdated = true;
                        }
                    });
                }
            }

            if (anyPathUpdated)
            {
                SaveSettings();
            }
        }

        private async Task SelectWallpaperAsync(WallpaperItem item)
        {
            foreach (WallpaperItem wp in _wallpapers)
            {
                wp.IsSelected = ReferenceEquals(wp, item);
            }

            _settings.SelectedWallpaperId = item.Id;
            SaveSettings();

            if (item.IsInteractive)
            {
                (string theme, int density) = AppStateService.GetInteractiveSceneSettings(_settings, item.Id);
                _wallpaperWindow?.SetInteractiveSettings(theme, density);
            }

            _mainWindow?.UpdateInteractiveSettingsPanel();

            if (_wallpaperWindow != null)
            {
                await _wallpaperWindow.ApplyWallpaperAsync(item);
            }
        }

        private void RenameWallpaper(WallpaperItem item, string newName)
        {
            if (item.IsBuiltIn || string.IsNullOrWhiteSpace(newName))
            {
                return;
            }

            item.Name = newName.Trim();
            SaveSettings();
        }

        private async Task OnPhotoEffectChangedAsync(LivePhotoEffect effect)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetPhotoEffectAsync(effect);
        }

        private async Task OnBuiltInFpsLimitChangedAsync(int fps)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetBuiltInFpsLimitAsync(fps);
        }

        private void ToggleFavorite(WallpaperItem item)
        {
            item.IsFavorite = !item.IsFavorite;
            if (item.IsFavorite)
            {
                if (!_settings.FavoriteWallpaperIds.Any(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase)))
                {
                    _settings.FavoriteWallpaperIds.Add(item.Id);
                }
            }
            else
            {
                _settings.FavoriteWallpaperIds.RemoveAll(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase));
            }

            SaveSettings();
        }

        private async Task RemoveWallpaperAsync(WallpaperItem item)
        {
            if (item.IsBuiltIn)
            {
                return;
            }

            bool wasSelected = item.IsSelected;
            string? thumbnailPath = item.ThumbnailPath;

            item.Thumbnail = null;
            _wallpapers.Remove(item);
            _settings.CustomWallpapers.RemoveAll(w => string.Equals(w.Id, item.Id, StringComparison.OrdinalIgnoreCase));
            _settings.FavoriteWallpaperIds.RemoveAll(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase));
            ShellThumbnailService.DeleteThumbnail(thumbnailPath);

            if (wasSelected)
            {
                WallpaperItem? aurora = _wallpapers.FirstOrDefault(w =>
                    string.Equals(w.Id, AppStateService.BuiltInAuroraId, StringComparison.OrdinalIgnoreCase))
                    ?? _wallpapers.FirstOrDefault();
                if (aurora != null)
                {
                    await SelectWallpaperAsync(aurora);
                    return;
                }
            }

            SaveSettings();
        }

        private async Task ToggleManualPauseAsync()
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetManualPauseAsync(!_wallpaperWindow.IsManuallyPaused);
            SyncPauseIndicators();
        }

        private async Task OnVolumeChangedAsync(int volume)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetVolumeAsync(volume);
        }

        private async Task OnPlaybackSpeedChangedAsync(double speed)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetPlaybackSpeedAsync(speed);
        }

        private async Task OnVideoFitModeChangedAsync(VideoFitMode fitMode)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetVideoFitModeAsync(fitMode);
        }

        private async Task OnImageFiltersChangedAsync(int brightness, int contrast, int saturation, int blur)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetImageFiltersAsync(brightness, contrast, saturation, blur);
        }

        private void OnAutoRotateSettingsChanged(bool enabled, RotationInterval interval, RotationSource source)
        {
            _rotationService?.Configure(enabled, interval);
        }

        private async Task OnDeepGameModeChangedAsync(bool enabled)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetDeepGameModeSuspendAsync(enabled);
            SyncPauseIndicators();
        }

        private async Task OnPauseOnBatteryChangedAsync(bool enabled)
        {
            if (_wallpaperWindow == null)
            {
                return;
            }

            await _wallpaperWindow.SetBatteryPausedAsync(enabled && IsRunningOnBattery());
            SyncPauseIndicators();
        }

        private void OnLanguageChanged()
        {
            AppStateService.ApplyLocalizedBuiltInDescriptions(_wallpapers);
            foreach (WallpaperItem item in _wallpapers)
            {
                item.RefreshLocalizedProperties();
            }

            SyncPauseIndicators();
            _trayIconService?.RefreshLocalization();
        }

        private void SyncPauseIndicators()
        {
            bool manual = _wallpaperWindow?.IsManuallyPaused ?? false;
            bool fullscreen = _wallpaperWindow?.IsFullscreenAutoPaused ?? false;
            bool locked = _wallpaperWindow?.IsSessionLocked ?? false;
            bool battery = _wallpaperWindow?.IsBatteryPaused ?? false;
            bool suspended = _wallpaperWindow?.IsSuspended ?? false;
            bool effective = manual || fullscreen || locked || battery;

            string statusLabel;
            if (manual)
            {
                statusLabel = LocalizationService.Get("Str_Status_Paused");
            }
            else if (locked)
            {
                statusLabel = LocalizationService.Get("Str_Status_Locked");
            }
            else if (fullscreen)
            {
                statusLabel = suspended
                    ? LocalizationService.Get("Str_Status_GameRam")
                    : LocalizationService.Get("Str_Status_GamePause");
            }
            else if (battery)
            {
                statusLabel = LocalizationService.Get("Str_Status_Battery");
            }
            else
            {
                statusLabel = LocalizationService.Get("Str_Status_LiveWallpapers");
            }

            string sidebarLabel = effective ? statusLabel : LocalizationService.Get("Str_Status_Active");

            _trayIconService?.UpdateStatus(manual, statusLabel);
            _mainWindow?.UpdatePauseStatus(manual, effective, sidebarLabel);
        }

        private void SaveSettings()
        {
            _stateService.Save(_settings);
        }

        private void ShowMainWindow()
        {
            _mainWindow?.BringToFront();
        }

        private void ExitApplication()
        {
            SaveSettings();
            _mainWindow?.AllowClose();
            Shutdown();
        }

        private void StartActivationListener()
        {
            _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
            _shutdownEvent = new ManualResetEventSlim(false);

            _activationListenerThread = new Thread(() =>
            {
                var waitHandles = new WaitHandle[] { _showWindowEvent, _shutdownEvent.WaitHandle };
                while (true)
                {
                    int index = WaitHandle.WaitAny(waitHandles);
                    if (index == 0)
                    {
                        Dispatcher.InvokeAsync(ShowMainWindow);
                    }
                    else
                    {
                        break;
                    }
                }
            })
            {
                IsBackground = true,
                Name = "WellPaper.ActivationListener"
            };
            _activationListenerThread.Start();
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using EventWaitHandle existingEvent = EventWaitHandle.OpenExisting(ShowWindowEventName);
                existingEvent.Set();
            }
            catch
            {
                // Existing instance may be starting up or shutting down.
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;

            _shutdownEvent?.Set();

            _rotationService?.Dispose();
            _rotationService = null;

            _fullscreenMonitor?.Dispose();
            _fullscreenMonitor = null;

            _trayIconService?.Dispose();
            _trayIconService = null;

            if (_mainWindow != null)
            {
                _mainWindow.AllowClose();
                _mainWindow.Close();
                _mainWindow = null;
            }

            _wallpaperWindow?.DetachAndClose();
            _wallpaperWindow = null;

            _showWindowEvent?.Dispose();
            _showWindowEvent = null;

            _shutdownEvent?.Dispose();
            _shutdownEvent = null;

            if (_singleInstanceMutex != null)
            {
                if (_ownsMutex)
                {
                    _singleInstanceMutex.ReleaseMutex();
                }

                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }

            base.OnExit(e);
        }
    }
}
