using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using WellPaper.Helpers;
using WellPaper.Models;
using WellPaper.Services;

namespace WellPaper
{
    public partial class MainWindow : Window
    {
        public static readonly DependencyProperty CardWidthProperty = DependencyProperty.Register(
            nameof(CardWidth),
            typeof(double),
            typeof(MainWindow),
            new PropertyMetadata(228.0));

        public static readonly DependencyProperty CardPreviewHeightProperty = DependencyProperty.Register(
            nameof(CardPreviewHeight),
            typeof(double),
            typeof(MainWindow),
            new PropertyMetadata(128.0));

        public double CardWidth
        {
            get => (double)GetValue(CardWidthProperty);
            set => SetValue(CardWidthProperty, value);
        }

        public double CardPreviewHeight
        {
            get => (double)GetValue(CardPreviewHeightProperty);
            set => SetValue(CardPreviewHeightProperty, value);
        }

        private static readonly HashSet<string> SupportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4",
            ".webm",
            ".html",
            ".htm",
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        private static readonly CubicEase EaseOut = CreateFrozenEaseOut();

        private static CubicEase CreateFrozenEaseOut()
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            ease.Freeze();
            return ease;
        }

        private readonly ObservableCollection<WallpaperItem> _wallpapers;
        private readonly ObservableCollection<WorkshopItem> _workshopItems = new ObservableCollection<WorkshopItem>();
        private readonly ICollectionView _wallpapersView;
        private readonly ICollectionView _workshopView;
        private readonly WorkshopService _workshopService = new WorkshopService();
        private readonly UpdateService _updateService = new UpdateService();
        private readonly AppSettings _settings;
        private readonly string _configPath;
        private readonly string _thumbnailsDirectory;
        private readonly string _workshopDirectory;
        private readonly Func<WallpaperItem, Task> _onSelectWallpaper;
        private readonly Func<WallpaperItem, Task> _onRemoveWallpaper;
        private readonly Action<WallpaperItem, string> _onRenameWallpaper;
        private readonly Action<WallpaperItem> _onToggleFavorite;
        private readonly Func<Task> _onTogglePause;
        private readonly Func<int, Task> _onVolumeChanged;
        private readonly Func<double, Task> _onPlaybackSpeedChanged;
        private readonly Func<VideoFitMode, Task> _onVideoFitModeChanged;
        private readonly Func<LivePhotoEffect, Task> _onPhotoEffectChanged;
        private readonly Func<int, int, int, int, Task> _onImageFiltersChanged;
        private readonly Action<bool, RotationInterval, RotationSource> _onAutoRotateSettingsChanged;
        private readonly Action<bool> _onAutoPauseChanged;
        private readonly Func<bool, Task> _onDeepGameModeChanged;
        private readonly Func<int, Task> _onBuiltInFpsLimitChanged;
        private readonly Action<string, int> _onInteractiveSettingsChanged;
        private readonly Action<bool, string, int, string, int, bool> _onVideoAsciiSettingsChanged;
        private readonly Func<bool, Task> _onPauseOnBatteryChanged;
        private readonly Func<bool, bool> _onStartWithWindowsChanged;
        private readonly Action _onSaveSettings;
        private readonly Action _onRequestExit;
        private readonly DispatcherTimer _settingsSaveTimer;
        private readonly DispatcherTimer _toastTimer;

        private WallpaperItem? _pendingDeleteItem;
        private WallpaperItem? _pendingRenameItem;
        private string _activeFilter = "All";
        private string _activeWorkshopCategory = "Все";
        private bool _workshopLoaded;
        private bool _workshopLoading;
        private bool? _workshopIsOnline;
        private int _lastNonZeroVolume = 50;
        private bool _isInitializing = true;
        private bool _allowClose;
        private bool _isHiddenInTray;
        private bool _isMaximized;
        private Rect _restoreBounds;
        private bool _isDropOverlayVisible;
        private int _dropOverlayGeneration;
        private int _deleteModalGeneration;
        private int _renameModalGeneration;
        private int _suggestModalGeneration;
        private bool _isSuggestModalOpen;
        private UpdateInfo? _availableUpdate;
        private CancellationTokenSource? _updateDownloadCts;
        private bool _isCheckingUpdates;
        private bool _isDownloadingUpdate;
        private int _updateModalGeneration;
        private bool _isUpdateModalOpen;
        private int _toastGeneration;

        public MainWindow(
            ObservableCollection<WallpaperItem> wallpapers,
            AppSettings settings,
            string configPath,
            string thumbnailsDirectory,
            string workshopDirectory,
            Func<WallpaperItem, Task> onSelectWallpaper,
            Func<WallpaperItem, Task> onRemoveWallpaper,
            Action<WallpaperItem, string> onRenameWallpaper,
            Action<WallpaperItem> onToggleFavorite,
            Func<Task> onTogglePause,
            Func<int, Task> onVolumeChanged,
            Func<double, Task> onPlaybackSpeedChanged,
            Func<VideoFitMode, Task> onVideoFitModeChanged,
            Func<LivePhotoEffect, Task> onPhotoEffectChanged,
            Func<int, int, int, int, Task> onImageFiltersChanged,
            Action<bool, RotationInterval, RotationSource> onAutoRotateSettingsChanged,
            Action<bool> onAutoPauseChanged,
            Func<bool, Task> onDeepGameModeChanged,
            Func<int, Task> onBuiltInFpsLimitChanged,
            Action<string, int> onInteractiveSettingsChanged,
            Action<bool, string, int, string, int, bool> onVideoAsciiSettingsChanged,
            Func<bool, Task> onPauseOnBatteryChanged,
            Func<bool, bool> onStartWithWindowsChanged,
            Action onSaveSettings,
            Action onRequestExit)
        {
            _wallpapers = wallpapers;
            _settings = settings;
            _configPath = configPath;
            _thumbnailsDirectory = thumbnailsDirectory;
            _workshopDirectory = workshopDirectory;
            _onSelectWallpaper = onSelectWallpaper;
            _onRemoveWallpaper = onRemoveWallpaper;
            _onRenameWallpaper = onRenameWallpaper;
            _onToggleFavorite = onToggleFavorite;
            _onTogglePause = onTogglePause;
            _onVolumeChanged = onVolumeChanged;
            _onPlaybackSpeedChanged = onPlaybackSpeedChanged;
            _onVideoFitModeChanged = onVideoFitModeChanged;
            _onPhotoEffectChanged = onPhotoEffectChanged;
            _onImageFiltersChanged = onImageFiltersChanged;
            _onAutoRotateSettingsChanged = onAutoRotateSettingsChanged;
            _onAutoPauseChanged = onAutoPauseChanged;
            _onDeepGameModeChanged = onDeepGameModeChanged;
            _onBuiltInFpsLimitChanged = onBuiltInFpsLimitChanged;
            _onInteractiveSettingsChanged = onInteractiveSettingsChanged;
            _onVideoAsciiSettingsChanged = onVideoAsciiSettingsChanged;
            _onPauseOnBatteryChanged = onPauseOnBatteryChanged;
            _onStartWithWindowsChanged = onStartWithWindowsChanged;
            _onSaveSettings = onSaveSettings;
            _onRequestExit = onRequestExit;

            InitializeComponent();
            AboutVersionBadgeText.Text = UpdateService.GetCurrentVersionDisplay();

            BuiltInPreviewGenerator.PopulateMissingBuiltInThumbnails(_wallpapers);

            _settingsSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _settingsSaveTimer.Tick += (_, _) =>
            {
                _settingsSaveTimer.Stop();
                _onSaveSettings();
            };

            _toastTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _toastTimer.Tick += OnToastTimerTick;

            SourceInitialized += OnSourceInitialized;
            StateChanged += OnWindowStateChanged;

            _wallpapersView = CollectionViewSource.GetDefaultView(_wallpapers);
            _wallpapersView.Filter = MatchesLibraryFilter;
            WallpapersItemsControl.ItemsSource = _wallpapersView;
            _wallpapers.CollectionChanged += (_, _) =>
            {
                RefreshLibraryView();
                SyncWorkshopInstalledFlags();
            };
            RefreshLibraryView();

            _workshopView = CollectionViewSource.GetDefaultView(_workshopItems);
            _workshopView.Filter = MatchesWorkshopFilter;
            WorkshopItemsControl.ItemsSource = _workshopView;

            int initialVolume = Math.Clamp(_settings.Volume, 0, 100);
            if (initialVolume > 0)
            {
                _lastNonZeroVolume = initialVolume;
            }
            VolumeSlider.Value = initialVolume;
            UpdateVolumeLabel(initialVolume);
            UpdateQuickMuteButton(initialVolume);

            PlaybackSpeedSlider.Value = Math.Clamp(_settings.PlaybackSpeed, 0.25, 2.0);
            UpdateSpeedLabel(PlaybackSpeedSlider.Value);

            FitCoverRadio.IsChecked = _settings.VideoFitMode == VideoFitMode.Cover;
            FitContainRadio.IsChecked = _settings.VideoFitMode == VideoFitMode.Contain;
            FitFillRadio.IsChecked = _settings.VideoFitMode == VideoFitMode.Fill;

            PhotoEffectNoneRadio.IsChecked = _settings.PhotoEffect == LivePhotoEffect.None;
            PhotoEffectParticlesRadio.IsChecked = _settings.PhotoEffect == LivePhotoEffect.Particles;
            PhotoEffectSnowRadio.IsChecked = _settings.PhotoEffect == LivePhotoEffect.Snow;
            PhotoEffectRainRadio.IsChecked = _settings.PhotoEffect == LivePhotoEffect.Rain;
            PhotoEffectSparksRadio.IsChecked = _settings.PhotoEffect == LivePhotoEffect.Sparks;

            BrightnessSlider.Value = Math.Clamp(_settings.FilterBrightness, 50, 150);
            ContrastSlider.Value = Math.Clamp(_settings.FilterContrast, 50, 150);
            SaturationSlider.Value = Math.Clamp(_settings.FilterSaturation, 0, 200);
            BlurSlider.Value = Math.Clamp(_settings.FilterBlur, 0, 20);
            UpdateFilterLabels();

            AutoRotateToggle.IsChecked = _settings.AutoRotateEnabled;
            Rotate15mRadio.IsChecked = _settings.AutoRotateInterval == RotationInterval.Minutes15;
            Rotate30mRadio.IsChecked = _settings.AutoRotateInterval == RotationInterval.Minutes30;
            Rotate1hRadio.IsChecked = _settings.AutoRotateInterval == RotationInterval.Hour1;
            RotateStartupRadio.IsChecked = _settings.AutoRotateInterval == RotationInterval.OnStartup;
            RotateFavoritesRadio.IsChecked = _settings.AutoRotateSource == RotationSource.FavoritesOnly;
            RotateAllRadio.IsChecked = _settings.AutoRotateSource == RotationSource.AllLibrary;
            UpdateAutoRotateOptionsState();

            AutoPauseToggle.IsChecked = _settings.AutoPauseFullscreen;
            DeepGameModeToggle.IsChecked = _settings.DeepGameModeSuspend;
            UpdateDeepGameModeState();

            Fps30Radio.IsChecked = _settings.BuiltInFpsLimit == 30;
            Fps60Radio.IsChecked = _settings.BuiltInFpsLimit != 30;

            PauseOnBatteryToggle.IsChecked = _settings.PauseOnBattery;
            StartWithWindowsToggle.IsChecked = _settings.StartWithWindows;
            LangRuRadio.IsChecked = LocalizationService.CurrentLanguage == LocalizationService.Russian;
            LangEnRadio.IsChecked = LocalizationService.CurrentLanguage == LocalizationService.English;
            ConfigPathText.Text = LocalizationService.Format("Str_About_ConfigPathFmt", _configPath);

            LocalizationService.LanguageChanged += OnUiLanguageChanged;
            UpdateInteractiveSettingsPanel();
            UpdateWindowChromeForState();
            _isInitializing = false;
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            try
            {
                int darkMode = 1;
                NativeMethods.DwmSetWindowAttribute(
                    hwnd,
                    NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE,
                    ref darkMode,
                    sizeof(int));

                int cornerPreference = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(
                    hwnd,
                    NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE,
                    ref cornerPreference,
                    sizeof(int));
            }
            catch
            {
                // Ignore DWM attribute errors on older Windows builds.
            }
        }

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            // Intercept OS-triggered Maximize (e.g., Win+Up) so we always use
            // our taskbar-safe working-area bounds with WindowChrome.
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                MaximizeToWorkArea();
            }
        }

        private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.Handled)
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                ToggleMaximizeRestore();
                e.Handled = true;
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            if (_isMaximized)
            {
                double relativeX = ActualWidth > 0 ? Math.Clamp(e.GetPosition(this).X / ActualWidth, 0.1, 0.9) : 0.5;
                Point screenPos = PointToScreen(e.GetPosition(this));
                double dpiX = 1.0;
                double dpiY = 1.0;
                var source = PresentationSource.FromVisual(this);
                if (source?.CompositionTarget != null)
                {
                    dpiX = source.CompositionTarget.TransformFromDevice.M11;
                    dpiY = source.CompositionTarget.TransformFromDevice.M22;
                }

                RestoreFromMaximized();
                Left = (screenPos.X * dpiX) - (Width * relativeX);
                Top = Math.Max(0, (screenPos.Y * dpiY) - 18);
            }

            try
            {
                DragMove();
            }
            catch
            {
                // Ignore if mouse button was released before DragMove began.
            }
        }

        private void ToggleMaximizeRestore()
        {
            if (_isMaximized)
            {
                RestoreFromMaximized();
            }
            else
            {
                MaximizeToWorkArea();
            }
        }

        private void MaximizeToWorkArea()
        {
            if (_isMaximized)
            {
                return;
            }

            _restoreBounds = new Rect(Left, Top, Width, Height);

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            var screen = hwnd != IntPtr.Zero
                ? System.Windows.Forms.Screen.FromHandle(hwnd)
                : System.Windows.Forms.Screen.PrimaryScreen;
            System.Drawing.Rectangle workArea = screen?.WorkingArea ?? new System.Drawing.Rectangle(0, 0, 1920, 1080);

            double scaleX = 1.0;
            double scaleY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                scaleX = source.CompositionTarget.TransformFromDevice.M11;
                scaleY = source.CompositionTarget.TransformFromDevice.M22;
            }
            else
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(this);
                scaleX = 1.0 / dpi.DpiScaleX;
                scaleY = 1.0 / dpi.DpiScaleY;
            }

            Left = workArea.Left * scaleX;
            Top = workArea.Top * scaleY;
            Width = workArea.Width * scaleX;
            Height = workArea.Height * scaleY;

            _isMaximized = true;
            UpdateWindowChromeForState();
        }

        private void RestoreFromMaximized()
        {
            if (!_isMaximized)
            {
                return;
            }

            if (_restoreBounds.Width > 0 && _restoreBounds.Height > 0)
            {
                Left = _restoreBounds.Left;
                Top = _restoreBounds.Top;
                Width = _restoreBounds.Width;
                Height = _restoreBounds.Height;
            }

            _isMaximized = false;
            UpdateWindowChromeForState();
        }

        private void UpdateWindowChromeForState()
        {
            if (RootBorder == null || SidebarBorder == null || MaximizeButton == null)
            {
                return;
            }

            if (_isMaximized)
            {
                MaximizeButton.Content = "\uE923";
                MaximizeButton.ToolTip = LocalizationService.Get("Str_Win_Restore");
                RootBorder.CornerRadius = new CornerRadius(0);
                RootBorder.BorderThickness = new Thickness(0);
                RootBorder.Margin = new Thickness(0);
                SidebarBorder.CornerRadius = new CornerRadius(0);
            }
            else
            {
                MaximizeButton.Content = "\uE922";
                MaximizeButton.ToolTip = LocalizationService.Get("Str_Win_Maximize");
                RootBorder.CornerRadius = new CornerRadius(12);
                RootBorder.BorderThickness = new Thickness(1);
                RootBorder.Margin = new Thickness(0);
                SidebarBorder.CornerRadius = new CornerRadius(12, 0, 0, 12);
            }
        }

        private void OnLibraryScrollViewerSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ScrollViewer active = (WorkshopView != null && WorkshopView.Visibility == Visibility.Visible)
                ? WorkshopScrollViewer
                : LibraryScrollViewer;
            double available = active.ViewportWidth > 0
                ? active.ViewportWidth
                : active.ActualWidth - 14;
            if (available <= 0)
            {
                return;
            }

            const double gap = 16.0;
            const double minCardWidth = 220.0;
            int columns = Math.Max(2, (int)Math.Floor((available + gap) / (minCardWidth + gap)));
            double width = Math.Clamp(Math.Floor((available - 2.0) / columns) - gap, 196.0, 320.0);
            if (Math.Abs(CardWidth - width) > 0.5)
            {
                CardWidth = width;
                CardPreviewHeight = Math.Round(width * 0.5625);
            }
        }

        public void AllowClose()
        {
            _allowClose = true;
        }

        public void BringToFront()
        {
            RestoreFromTrayMemorySaver();

            if (!IsVisible)
            {
                Show();
            }

            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Activate();

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                NativeMethods.SetForegroundWindow(hwnd);
            }

            bool previousTopmost = Topmost;
            Topmost = true;
            Topmost = previousTopmost;
            InvalidateVisual();
            Focus();
        }

        public void UpdatePauseStatus(bool isManuallyPaused, bool isEffectivelyPaused, string statusLabel)
        {
            StatusText.Text = statusLabel;
            StatusDot.Fill = (Brush)FindResource(isEffectivelyPaused ? "StatusPausedBrush" : "StatusActiveBrush");

            if (isManuallyPaused)
            {
                PauseButtonIcon.Text = "\uE768";
                PauseButtonText.Text = LocalizationService.Get("Str_Btn_Resume");
            }
            else
            {
                PauseButtonIcon.Text = "\uE769";
                PauseButtonText.Text = LocalizationService.Get("Str_Btn_Pause");
            }
        }

        public void EnterTrayMemorySaver()
        {
            _isHiddenInTray = true;

            _toastTimer.Stop();
            ToastHost.BeginAnimation(OpacityProperty, null);
            ToastHost.Opacity = 0;
            ToastHost.Visibility = Visibility.Collapsed;

            if (_settingsSaveTimer.IsEnabled)
            {
                _settingsSaveTimer.Stop();
                _onSaveSettings();
            }

            HideDropOverlay();
            HideDeleteModal(immediate: true);
            HideRenameModal(immediate: true);
            HideSuggestModal(immediate: true);
            HideUpdateModal(immediate: true);

            // Release Workshop cards & preview bitmaps while hidden in tray
            foreach (WorkshopItem ws in _workshopItems)
            {
                ws.Thumbnail = null;
            }
            _workshopItems.Clear();
            _workshopLoaded = false;

            // Detach ItemsControls so WPF drops card visual trees & GPU brushes
            if (SectionAsciiItemsControl != null) SectionAsciiItemsControl.ItemsSource = null;
            if (SectionMyLiveItemsControl != null) SectionMyLiveItemsControl.ItemsSource = null;
            if (SectionMyPhotoItemsControl != null) SectionMyPhotoItemsControl.ItemsSource = null;
            if (SectionBuiltInItemsControl != null) SectionBuiltInItemsControl.ItemsSource = null;
            if (WallpapersItemsControl != null) WallpapersItemsControl.ItemsSource = null;

            foreach (WallpaperItem item in _wallpapers)
            {
                item.Thumbnail = null;
            }
            BuiltInPreviewGenerator.ClearCache();

            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                if (_isHiddenInTray && !IsVisible)
                {
                    MemoryTrimService.TrimProcessMemory();
                }
            }));
        }

        private void RestoreFromTrayMemorySaver()
        {
            if (!_isHiddenInTray)
            {
                return;
            }

            _isHiddenInTray = false;
            BuiltInPreviewGenerator.PopulateMissingBuiltInThumbnails(_wallpapers);
            if (WallpapersItemsControl != null)
            {
                WallpapersItemsControl.ItemsSource = _wallpapersView;
            }
            RefreshLibraryView();
            _ = ReloadMissingCustomThumbnailsAsync();

            if (WorkshopView != null && WorkshopView.Visibility == Visibility.Visible && !_workshopLoaded)
            {
                _ = LoadWorkshopCatalogAsync(showToast: false);
            }
        }

        private async Task ReloadMissingCustomThumbnailsAsync()
        {
            var targets = _wallpapers
                .Where(w => !w.IsBuiltIn && (w.Kind == WallpaperKind.Video || w.Kind == WallpaperKind.Photo) && w.Thumbnail == null)
                .ToList();

            foreach (WallpaperItem item in targets)
            {
                if (_isHiddenInTray || _allowClose)
                {
                    return;
                }

                (ImageSource? image, string? savedPath) = await ShellThumbnailService.GetOrCreateThumbnailAsync(
                    item.Id,
                    item.FilePath,
                    _thumbnailsDirectory,
                    item.ThumbnailPath);

                if (_isHiddenInTray || _allowClose)
                {
                    return;
                }

                if (image != null)
                {
                    item.Thumbnail = image;
                }

                if (!string.IsNullOrWhiteSpace(savedPath) && item.ThumbnailPath != savedPath)
                {
                    item.ThumbnailPath = savedPath;
                }
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
                EnterTrayMemorySaver();
                return;
            }

            LocalizationService.LanguageChanged -= OnUiLanguageChanged;
            _settingsSaveTimer.Stop();
            _toastTimer.Stop();
            base.OnClosing(e);
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (DeleteModalOverlay.Visibility == Visibility.Visible)
                {
                    HideDeleteModal();
                    e.Handled = true;
                }
                else if (RenameModalOverlay.Visibility == Visibility.Visible)
                {
                    HideRenameModal();
                    e.Handled = true;
                }
                else if (SuggestModalOverlay.Visibility == Visibility.Visible)
                {
                    HideSuggestModal();
                    e.Handled = true;
                }
                else if (UpdateModalOverlay.Visibility == Visibility.Visible)
                {
                    HideUpdateModal();
                    e.Handled = true;
                }
            }
        }

        #region Animations & Toast

        private void ShowTab(UIElement activeView)
        {
            UIElement[] views = { LibraryView, WorkshopView, SettingsView, GuideView };
            foreach (UIElement view in views)
            {
                view.BeginAnimation(OpacityProperty, null);
                view.Opacity = 1.0;
                view.RenderTransform = Transform.Identity;
                view.Visibility = ReferenceEquals(view, activeView)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void ShowToast(string message, string iconGlyph = "\uE73E")
        {
            int gen = ++_toastGeneration;
            _toastTimer.Stop();

            ToastText.Text = message;
            ToastIcon.Text = iconGlyph;
            ToastHost.Visibility = Visibility.Visible;

            var duration = TimeSpan.FromMilliseconds(180);
            var fade = new DoubleAnimation(1, duration) { EasingFunction = EaseOut };
            var slide = new DoubleAnimation(14, 0, duration) { EasingFunction = EaseOut };

            ToastHost.BeginAnimation(OpacityProperty, fade);
            ToastTranslate.BeginAnimation(TranslateTransform.YProperty, slide);

            _toastTimer.Start();
            _ = gen;
        }

        private void OnToastTimerTick(object? sender, EventArgs e)
        {
            _toastTimer.Stop();
            int gen = _toastGeneration;

            var duration = TimeSpan.FromMilliseconds(180);
            var fade = new DoubleAnimation(0, duration) { EasingFunction = EaseOut };
            var slide = new DoubleAnimation(10, duration) { EasingFunction = EaseOut };

            fade.Completed += (_, _) =>
            {
                if (gen == _toastGeneration)
                {
                    ToastHost.Visibility = Visibility.Collapsed;
                }
            };

            ToastHost.BeginAnimation(OpacityProperty, fade);
            ToastTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        private void ShowDropOverlay()
        {
            if (_isDropOverlayVisible)
            {
                return;
            }

            _isDropOverlayVisible = true;
            _dropOverlayGeneration++;
            DropOverlay.Visibility = Visibility.Visible;

            var fade = new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = EaseOut };
            DropOverlay.BeginAnimation(OpacityProperty, fade);
        }

        private void HideDropOverlay()
        {
            if (!_isDropOverlayVisible)
            {
                return;
            }

            _isDropOverlayVisible = false;
            int gen = ++_dropOverlayGeneration;

            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(130)) { EasingFunction = EaseOut };
            fade.Completed += (_, _) =>
            {
                if (gen == _dropOverlayGeneration && !_isDropOverlayVisible)
                {
                    DropOverlay.Visibility = Visibility.Collapsed;
                }
            };
            DropOverlay.BeginAnimation(OpacityProperty, fade);
        }

        private void ShowDeleteModal(WallpaperItem item)
        {
            _pendingDeleteItem = item;
            _deleteModalGeneration++;

            DeleteModalItemNameText.Text = item.Name;
            DeleteModalOverlay.Visibility = Visibility.Visible;
            DeleteModalOverlay.Opacity = 0;
            DeleteModalScale.ScaleX = 0.96;
            DeleteModalScale.ScaleY = 0.96;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };

            DeleteModalOverlay.BeginAnimation(OpacityProperty, fade);
            DeleteModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            DeleteModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void ShowRenameModal(WallpaperItem item)
        {
            _pendingRenameItem = item;
            _renameModalGeneration++;

            RenameTextBox.Text = item.Name;
            RenameModalOverlay.Visibility = Visibility.Visible;
            RenameModalOverlay.Opacity = 0;
            RenameModalScale.ScaleX = 0.96;
            RenameModalScale.ScaleY = 0.96;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };

            RenameModalOverlay.BeginAnimation(OpacityProperty, fade);
            RenameModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            RenameModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);

            _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                RenameTextBox.Focus();
                RenameTextBox.SelectAll();
            });
        }

        private void HideRenameModal(bool immediate = false)
        {
            _pendingRenameItem = null;
            int gen = ++_renameModalGeneration;

            if (immediate || RenameModalOverlay.Visibility != Visibility.Visible)
            {
                RenameModalOverlay.BeginAnimation(OpacityProperty, null);
                RenameModalOverlay.Opacity = 0;
                RenameModalOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(0, duration) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };

            fade.Completed += (_, _) =>
            {
                if (gen == _renameModalGeneration && _pendingRenameItem == null)
                {
                    RenameModalOverlay.Visibility = Visibility.Collapsed;
                }
            };

            RenameModalOverlay.BeginAnimation(OpacityProperty, fade);
            RenameModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            RenameModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void HideDeleteModal(bool immediate = false)
        {
            _pendingDeleteItem = null;
            int gen = ++_deleteModalGeneration;

            if (immediate || DeleteModalOverlay.Visibility != Visibility.Visible)
            {
                DeleteModalOverlay.BeginAnimation(OpacityProperty, null);
                DeleteModalOverlay.Opacity = 0;
                DeleteModalOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(0, duration) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };

            fade.Completed += (_, _) =>
            {
                if (gen == _deleteModalGeneration && _pendingDeleteItem == null)
                {
                    DeleteModalOverlay.Visibility = Visibility.Collapsed;
                }
            };

            DeleteModalOverlay.BeginAnimation(OpacityProperty, fade);
            DeleteModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            DeleteModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void ShowSuggestModal()
        {
            _isSuggestModalOpen = true;
            _suggestModalGeneration++;

            SuggestModalOverlay.Visibility = Visibility.Visible;
            SuggestModalOverlay.Opacity = 0;
            SuggestModalScale.ScaleX = 0.96;
            SuggestModalScale.ScaleY = 0.96;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };

            SuggestModalOverlay.BeginAnimation(OpacityProperty, fade);
            SuggestModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            SuggestModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void HideSuggestModal(bool immediate = false)
        {
            _isSuggestModalOpen = false;
            int gen = ++_suggestModalGeneration;

            if (immediate || SuggestModalOverlay.Visibility != Visibility.Visible)
            {
                SuggestModalOverlay.BeginAnimation(OpacityProperty, null);
                SuggestModalOverlay.Opacity = 0;
                SuggestModalOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(0, duration) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };

            fade.Completed += (_, _) =>
            {
                if (gen == _suggestModalGeneration && !_isSuggestModalOpen)
                {
                    SuggestModalOverlay.Visibility = Visibility.Collapsed;
                }
            };

            SuggestModalOverlay.BeginAnimation(OpacityProperty, fade);
            SuggestModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            SuggestModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void ShowUpdateModal(UpdateInfo update)
        {
            _availableUpdate = update;
            _isUpdateModalOpen = true;
            _updateModalGeneration++;

            UpdateModalTitleText.Text = LocalizationService.Format("Str_Update_TitleFmt", update.DisplayVersion);
            string notes = string.IsNullOrWhiteSpace(update.ReleaseNotes)
                ? UpdateService.DefaultReleaseNotes
                : update.ReleaseNotes;
            MarkdownNotesBuilder.Populate(
                UpdateModalNotesPanel,
                notes,
                (Brush)FindResource("TextPrimaryBrush"),
                (Brush)FindResource("TextSecondaryBrush"),
                (Brush)FindResource("AccentBrush"));

            UpdateProgressPanel.Visibility = Visibility.Collapsed;
            UpdateProgressBar.IsIndeterminate = false;
            UpdateProgressBar.Value = 0;
            UpdateProgressText.Text = LocalizationService.Get("Str_Update_ProgressZero");
            UpdateModalErrorText.Visibility = Visibility.Collapsed;
            UpdateModalErrorText.Text = string.Empty;

            UpdateNowButton.IsEnabled = true;
            UpdateNowButtonText.Text = LocalizationService.Get("Str_Update_Now");
            UpdateLaterButton.Content = LocalizationService.Get("Str_Update_Later");
            UpdateGitHubLinkButton.Visibility = string.IsNullOrWhiteSpace(update.HtmlUrl)
                ? Visibility.Collapsed
                : Visibility.Visible;

            UpdateModalOverlay.Visibility = Visibility.Visible;
            UpdateModalOverlay.Opacity = 0;
            UpdateModalScale.ScaleX = 0.96;
            UpdateModalScale.ScaleY = 0.96;

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = EaseOut };

            UpdateModalOverlay.BeginAnimation(OpacityProperty, fade);
            UpdateModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            UpdateModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        private void HideUpdateModal(bool immediate = false)
        {
            if (_updateDownloadCts != null && !_updateDownloadCts.IsCancellationRequested)
            {
                _updateDownloadCts.Cancel();
            }

            _isUpdateModalOpen = false;
            int gen = ++_updateModalGeneration;

            if (immediate || UpdateModalOverlay.Visibility != Visibility.Visible)
            {
                UpdateModalOverlay.BeginAnimation(OpacityProperty, null);
                UpdateModalOverlay.Opacity = 0;
                UpdateModalOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(130);
            var fade = new DoubleAnimation(0, duration) { EasingFunction = EaseOut };
            var scaleX = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };
            var scaleY = new DoubleAnimation(0.96, duration) { EasingFunction = EaseOut };

            fade.Completed += (_, _) =>
            {
                if (gen == _updateModalGeneration && !_isUpdateModalOpen)
                {
                    UpdateModalOverlay.Visibility = Visibility.Collapsed;
                }
            };

            UpdateModalOverlay.BeginAnimation(OpacityProperty, fade);
            UpdateModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
            UpdateModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        }

        public async Task CheckForUpdatesInBackgroundAsync()
        {
            try
            {
                await Task.Delay(3500);

                if (_allowClose || _isCheckingUpdates || _isDownloadingUpdate)
                {
                    return;
                }

                _isCheckingUpdates = true;
                UpdateCheckResult result;
                try
                {
                    result = await _updateService.CheckForUpdatesAsync();
                }
                finally
                {
                    _isCheckingUpdates = false;
                }

                if (_allowClose || !result.IsSuccess || !result.IsUpdateAvailable || result.Update == null)
                {
                    return;
                }

                SetUpdateStatus(
                    LocalizationService.Format("Str_Update_AvailableFmt", result.Update.DisplayVersion),
                    (Brush)FindResource("AccentBrush"));
                BringToFront();
                ShowUpdateModal(result.Update);
            }
            catch
            {
                // Silently ignore any background update check errors.
            }
        }

        private void SetUpdateStatus(string message, Brush brush)
        {
            UpdateStatusText.Text = message;
            UpdateStatusText.Foreground = brush;
            UpdateStatusText.Visibility = Visibility.Visible;
        }

        #endregion

        #region Library Filtering & Search

        private bool MatchesLibraryFilter(object obj)
        {
            if (obj is not WallpaperItem item)
            {
                return false;
            }

            bool matchesChip = _activeFilter switch
            {
                "Favorites" => item.IsFavorite,
                "Ascii" => item.IsBuiltIn && item.IsInteractive,
                "BuiltIn" => item.IsBuiltIn && !item.IsInteractive,
                "Video" => !item.IsBuiltIn && item.Kind == WallpaperKind.Video,
                "Photo" => !item.IsBuiltIn && item.Kind == WallpaperKind.Photo,
                _ => true
            };

            if (!matchesChip)
            {
                return false;
            }

            string query = SearchBox?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }

            return item.Name.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshLibraryView()
        {
            _wallpapersView.Refresh();

            bool showSections = string.Equals(_activeFilter, "All", StringComparison.OrdinalIgnoreCase);
            if (CategorizedLibraryPanel != null && WallpapersItemsControl != null)
            {
                if (showSections)
                {
                    var matching = _wallpapersView.Cast<WallpaperItem>().ToList();
                    var asciiItems = matching.Where(w => w.IsBuiltIn && w.IsInteractive).ToList();
                    var myLiveItems = matching.Where(w => !w.IsBuiltIn && (w.Kind == WallpaperKind.Video || w.Kind == WallpaperKind.Html)).ToList();
                    var myPhotoItems = matching.Where(w => !w.IsBuiltIn && w.Kind == WallpaperKind.Photo).ToList();
                    var builtInItems = matching.Where(w => w.IsBuiltIn && !w.IsInteractive).ToList();

                    BindSection(SectionAsciiPanel, SectionAsciiItemsControl, SectionAsciiCountText, asciiItems);
                    BindSection(SectionMyLivePanel, SectionMyLiveItemsControl, SectionMyLiveCountText, myLiveItems);
                    BindSection(SectionMyPhotoPanel, SectionMyPhotoItemsControl, SectionMyPhotoCountText, myPhotoItems);
                    BindSection(SectionBuiltInPanel, SectionBuiltInItemsControl, SectionBuiltInCountText, builtInItems);

                    CategorizedLibraryPanel.Visibility = Visibility.Visible;
                    WallpapersItemsControl.Visibility = Visibility.Collapsed;
                }
                else
                {
                    CategorizedLibraryPanel.Visibility = Visibility.Collapsed;
                    WallpapersItemsControl.Visibility = Visibility.Visible;
                }
            }

            UpdateEmptyState();
            UpdateLibrarySubtitle();
        }

        private static void BindSection(
            FrameworkElement? panel,
            ItemsControl? itemsControl,
            TextBlock? countText,
            List<WallpaperItem> items)
        {
            if (panel == null || itemsControl == null)
            {
                return;
            }

            itemsControl.ItemsSource = items;
            if (countText != null)
            {
                countText.Text = items.Count.ToString(CultureInfo.InvariantCulture);
            }

            panel.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateEmptyState()
        {
            if (EmptyFilterState == null)
            {
                return;
            }

            bool hasItems = _wallpapersView.Cast<object>().Any();
            EmptyFilterState.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            bool hasText = !string.IsNullOrEmpty(SearchBox.Text);
            SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
            ClearSearchButton.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
            RefreshLibraryView();
        }

        private void OnClearSearchClick(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            SearchBox.Focus();
        }

        private void OnLibraryFilterChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string tag)
            {
                return;
            }

            _activeFilter = tag;
            RefreshLibraryView();
        }

        #endregion

        private void UpdateLibrarySubtitle()
        {
            if (LibrarySubtitleText == null)
            {
                return;
            }

            int total = _wallpapers.Count;
            int visible = _wallpapersView.Cast<object>().Count();
            string word = (total % 10 == 1 && total % 100 != 11)
                ? LocalizationService.Get("Str_Lib_ItemOne")
                : (total % 10 >= 2 && total % 10 <= 4 && (total % 100 < 10 || total % 100 >= 20))
                    ? LocalizationService.Get("Str_Lib_ItemFew")
                    : LocalizationService.Get("Str_Lib_ItemMany");

            if (LibraryCountText != null)
            {
                LibraryCountText.Text = visible == total ? total.ToString(CultureInfo.InvariantCulture) : $"{visible}/{total}";
            }

            LibrarySubtitleText.Text = visible == total
                ? LocalizationService.Format("Str_Lib_SubtitleFmt", total, word)
                : LocalizationService.Format("Str_Lib_SubtitleFilteredFmt", visible, total);
        }

        private void UpdateQuickMuteButton(int volume)
        {
            if (QuickMuteIcon == null || QuickMuteButton == null)
            {
                return;
            }

            bool isMuted = volume <= 0;
            QuickMuteIcon.Text = isMuted ? "\uE74F" : "\uE767";
            QuickMuteButton.ToolTip = isMuted
                ? LocalizationService.Get("Str_Mute_Off")
                : LocalizationService.Format("Str_Mute_OnFmt", volume);
        }

        private void UpdateVolumeLabel(int volume)
        {
            if (VolumeValueText == null)
            {
                return;
            }

            VolumeValueText.Text = volume <= 0
                ? LocalizationService.Get("Str_Set_VolMuted")
                : $"{volume}%";
        }

        private void UpdateSpeedLabel(double speed)
        {
            if (SpeedValueText == null)
            {
                return;
            }

            string formatted = speed.ToString("0.00", CultureInfo.InvariantCulture);
            SpeedValueText.Text = Math.Abs(speed - 1.0) < 0.005
                ? LocalizationService.Format("Str_Set_SpeedNormalFmt", formatted)
                : $"{formatted}×";
        }

        private void UpdateFilterLabels()
        {
            if (BrightnessValueText == null)
            {
                return;
            }

            BrightnessValueText.Text = $"{(int)Math.Round(BrightnessSlider.Value)}%";
            ContrastValueText.Text = $"{(int)Math.Round(ContrastSlider.Value)}%";
            SaturationValueText.Text = $"{(int)Math.Round(SaturationSlider.Value)}%";
            BlurValueText.Text = $"{(int)Math.Round(BlurSlider.Value)} px";
        }

        private void UpdateAutoRotateOptionsState()
        {
            if (AutoRotateOptionsPanel == null)
            {
                return;
            }

            bool enabled = AutoRotateToggle.IsChecked == true;
            AutoRotateOptionsPanel.IsEnabled = enabled;
            AutoRotateOptionsPanel.Opacity = enabled ? 1.0 : 0.45;
        }

        private void UpdateDeepGameModeState()
        {
            if (DeepGameModeRow == null)
            {
                return;
            }

            bool enabled = AutoPauseToggle.IsChecked == true;
            DeepGameModeRow.IsEnabled = enabled;
            DeepGameModeRow.Opacity = enabled ? 1.0 : 0.45;
        }

        private void OnTabChanged(object sender, RoutedEventArgs e)
        {
            if (LibraryView == null || WorkshopView == null || SettingsView == null || GuideView == null)
            {
                return;
            }

            UIElement target =
                ReferenceEquals(sender, WorkshopTabButton) ? WorkshopView :
                ReferenceEquals(sender, SettingsTabButton) ? SettingsView :
                ReferenceEquals(sender, GuideTabButton) ? GuideView :
                LibraryView;

            ShowTab(target);

            if (ReferenceEquals(target, WorkshopView) && !_workshopLoaded && !_workshopLoading)
            {
                _ = LoadWorkshopCatalogAsync(showToast: false);
            }
        }

        #region Workshop

        private bool MatchesWorkshopFilter(object obj)
        {
            if (obj is not WorkshopItem item)
            {
                return false;
            }

            if (_activeWorkshopCategory == "Все")
            {
                return true;
            }

            return string.Equals(item.Category, _activeWorkshopCategory, StringComparison.OrdinalIgnoreCase)
                || item.Tags.Any(t => string.Equals(t, _activeWorkshopCategory, StringComparison.OrdinalIgnoreCase));
        }

        private void SyncWorkshopInstalledFlags()
        {
            foreach (WorkshopItem ws in _workshopItems)
            {
                ws.IsInstalled = _wallpapers.Any(w =>
                    !w.IsBuiltIn && string.Equals(w.Id, ws.Id, StringComparison.OrdinalIgnoreCase));
            }
        }

        private void UpdateWorkshopCounters(bool? isOnline = null)
        {
            int total = _workshopItems.Count;
            int visible = _workshopView.Cast<object>().Count();
            WorkshopCountText.Text = visible == total ? total.ToString(CultureInfo.InvariantCulture) : $"{visible}/{total}";
            if (isOnline.HasValue)
            {
                _workshopIsOnline = isOnline.Value;
                WorkshopSubtitleText.Text = isOnline.Value
                    ? LocalizationService.Get("Str_Ws_SubtitleOnline")
                    : LocalizationService.Get("Str_Ws_SubtitleOffline");
            }
        }

        private async Task LoadWorkshopCatalogAsync(bool showToast)
        {
            if (_workshopLoading)
            {
                return;
            }

            _workshopLoading = true;
            RefreshWorkshopButton.IsEnabled = false;
            WorkshopSubtitleText.Text = LocalizationService.Get("Str_Ws_SubtitleLoading");

            try
            {
                (List<WorkshopItem> items, bool isOnline) = await _workshopService.LoadCatalogAsync();
                _workshopItems.Clear();
                foreach (WorkshopItem item in items)
                {
                    _workshopItems.Add(item);
                }

                SyncWorkshopInstalledFlags();
                _workshopView.Refresh();
                WorkshopEmptyState.Visibility = _workshopView.Cast<object>().Any() ? Visibility.Collapsed : Visibility.Visible;
                UpdateWorkshopCounters(isOnline);
                _workshopLoaded = true;

                if (showToast)
                {
                    ShowToast(
                        isOnline ? LocalizationService.Get("Str_Toast_WsOnline") : LocalizationService.Get("Str_Toast_WsOffline"),
                        "\uE72C");
                }
            }
            catch
            {
                WorkshopSubtitleText.Text = LocalizationService.Get("Str_Ws_SubtitleError");
            }
            finally
            {
                RefreshWorkshopButton.IsEnabled = true;
                _workshopLoading = false;
            }
        }

        private async void OnRefreshWorkshopClick(object sender, RoutedEventArgs e)
        {
            await LoadWorkshopCatalogAsync(showToast: true);
        }

        private void OnWorkshopFilterChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || _workshopView == null || sender is not RadioButton radio || radio.Tag is not string tag)
            {
                return;
            }

            _activeWorkshopCategory = tag;
            _workshopView.Refresh();
            WorkshopEmptyState.Visibility = _workshopView.Cast<object>().Any() ? Visibility.Collapsed : Visibility.Visible;
            UpdateWorkshopCounters();
        }

        private async void OnWorkshopActionClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement element || element.DataContext is not WorkshopItem ws || ws.IsDownloading)
            {
                return;
            }

            if (ws.IsInstalled)
            {
                WallpaperItem? existing = _wallpapers.FirstOrDefault(w =>
                    string.Equals(w.Id, ws.Id, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    await _onSelectWallpaper(existing);
                    ShowToast(LocalizationService.Format("Str_Toast_AppliedFmt", existing.Name), "\uE73E");
                }
                return;
            }

            ws.IsDownloading = true;
            ws.DownloadProgress = 0;

            try
            {
                var progress = new Progress<double>(pct => ws.DownloadProgress = pct);
                (string filePath, string? savedThumb) = await _workshopService.DownloadAndInstallAsync(
                    ws,
                    _workshopDirectory,
                    _thumbnailsDirectory,
                    progress);

                var newItem = new WallpaperItem
                {
                    Id = ws.Id,
                    Name = ws.Name,
                    FilePath = filePath,
                    ThumbnailPath = savedThumb,
                    Thumbnail = ws.Thumbnail,
                    Kind = ws.Kind,
                    IsBuiltIn = false
                };

                if (!_wallpapers.Any(w => string.Equals(w.Id, newItem.Id, StringComparison.OrdinalIgnoreCase)))
                {
                    _wallpapers.Add(newItem);
                    _settings.CustomWallpapers.Add(newItem);
                    _onSaveSettings();
                }

                ws.IsInstalled = true;
                ShowToast(LocalizationService.Format("Str_Toast_WsAddedFmt", ws.Name), "\uE73E");
            }
            catch (Exception ex)
            {
                ShowToast(LocalizationService.Format("Str_Toast_WsErrorFmt", ex.Message), "\uE783");
            }
            finally
            {
                ws.IsDownloading = false;
            }
        }

        #endregion

        private void OnMinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
        {
            ToggleMaximizeRestore();
        }

        private void OnCloseToTrayClick(object sender, RoutedEventArgs e)
        {
            HideDeleteModal(immediate: true);
            HideRenameModal(immediate: true);
            HideSuggestModal(immediate: true);
            HideUpdateModal(immediate: true);
            Hide();
        }

        private async void OnPauseToggleClick(object sender, RoutedEventArgs e)
        {
            await _onTogglePause();
        }

        private async void OnQuickMuteClick(object sender, RoutedEventArgs e)
        {
            int current = Math.Clamp((int)Math.Round(VolumeSlider.Value), 0, 100);
            int target;
            if (current > 0)
            {
                _lastNonZeroVolume = current;
                target = 0;
            }
            else
            {
                target = Math.Clamp(_lastNonZeroVolume, 10, 100);
            }

            VolumeSlider.Value = target;
            ShowToast(
                target == 0 ? LocalizationService.Get("Str_Toast_Muted") : LocalizationService.Format("Str_Toast_VolumeFmt", target),
                target == 0 ? "\uE74F" : "\uE767");
            await Task.CompletedTask;
        }

        private async void OnAddWallpaperClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = LocalizationService.Get("Str_Dialog_SelectTitle"),
                Filter = LocalizationService.Get("Str_Dialog_SelectFilter"),
                Multiselect = true
            };

            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            await ImportFilesAsync(dialog.FileNames);
        }

        private async Task ImportFilesAsync(IEnumerable<string> filePaths)
        {
            WallpaperItem? lastAdded = null;
            int addedCount = 0;

            foreach (string filePath in filePaths)
            {
                if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                {
                    continue;
                }

                string ext = Path.GetExtension(filePath);
                if (!SupportedExtensions.Contains(ext))
                {
                    continue;
                }

                WallpaperItem? existing = _wallpapers.FirstOrDefault(w =>
                    !w.IsBuiltIn && string.Equals(w.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    lastAdded = existing;
                    continue;
                }

                WallpaperKind kind = ext.ToLowerInvariant() switch
                {
                    ".mp4" or ".webm" => WallpaperKind.Video,
                    ".jpg" or ".jpeg" or ".png" or ".webp" => WallpaperKind.Photo,
                    _ => WallpaperKind.Html
                };

                var item = new WallpaperItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = Path.GetFileNameWithoutExtension(filePath),
                    FilePath = filePath,
                    Kind = kind,
                    IsBuiltIn = false
                };

                _wallpapers.Add(item);
                _settings.CustomWallpapers.Add(item);
                lastAdded = item;
                addedCount++;

                if (item.Kind == WallpaperKind.Video || item.Kind == WallpaperKind.Photo)
                {
                    _ = LoadAndPersistThumbnailAsync(item);
                }
            }

            if (addedCount > 0)
            {
                _onSaveSettings();
                ShowToast(
                    addedCount == 1
                        ? LocalizationService.Get("Str_Toast_AddedOne")
                        : LocalizationService.Format("Str_Toast_AddedManyFmt", addedCount),
                    "\uE710");
            }

            if (lastAdded != null)
            {
                await _onSelectWallpaper(lastAdded);
                if (addedCount == 0)
                {
                    ShowToast(LocalizationService.Format("Str_Toast_AppliedFmt", lastAdded.Name), "\uE73E");
                }
            }
        }

        private async Task LoadAndPersistThumbnailAsync(WallpaperItem item)
        {
            (ImageSource? image, string? savedPath) = await ShellThumbnailService.GetOrCreateThumbnailAsync(
                item.Id,
                item.FilePath,
                _thumbnailsDirectory,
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
                        _onSaveSettings();
                    }
                });
            }
        }

        #region Drag & Drop

        private static bool HasSupportedDroppedFiles(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return false;
            }

            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files)
            {
                return false;
            }

            return files.Any(f => File.Exists(f) && SupportedExtensions.Contains(Path.GetExtension(f)));
        }

        private void OnContentDragEnter(object sender, DragEventArgs e)
        {
            if (HasSupportedDroppedFiles(e))
            {
                ShowDropOverlay();
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        }

        private void OnContentDragOver(object sender, DragEventArgs e)
        {
            if (HasSupportedDroppedFiles(e))
            {
                ShowDropOverlay();
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                HideDropOverlay();
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        }

        private void OnContentDragLeave(object sender, DragEventArgs e)
        {
            Point position = e.GetPosition(ContentAreaGrid);
            if (position.X <= 0 || position.Y <= 0
                || position.X >= ContentAreaGrid.ActualWidth
                || position.Y >= ContentAreaGrid.ActualHeight)
            {
                HideDropOverlay();
            }
        }

        private async void OnContentDrop(object sender, DragEventArgs e)
        {
            HideDropOverlay();
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)
                || e.Data.GetData(DataFormats.FileDrop) is not string[] files)
            {
                return;
            }

            string[] supported = files
                .Where(f => File.Exists(f) && SupportedExtensions.Contains(Path.GetExtension(f)))
                .ToArray();
            if (supported.Length == 0)
            {
                return;
            }

            LibraryTabButton.IsChecked = true;
            ShowTab(LibraryView);
            await ImportFilesAsync(supported);
        }

        #endregion

        #region Wallpaper Selection, Favorites & Delete Confirmation Modal

        private async void OnWallpaperCardClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is WallpaperItem item)
            {
                await _onSelectWallpaper(item);
                UpdateInteractiveSettingsPanel();
                ShowToast(LocalizationService.Format("Str_Toast_AppliedFmt", item.Name), "\uE73E");
            }
        }

        public void UpdateInteractiveSettingsPanel()
        {
            WallpaperItem? selected = _wallpapers.FirstOrDefault(w => w.IsSelected);
            if (selected != null && selected.IsInteractive)
            {
                VideoAsciiSettingsPanel.Visibility = Visibility.Collapsed;

                (string theme, int density) = AppStateService.GetInteractiveSceneSettings(_settings, selected.Id);
                InteractiveSettingsTitleText.Text = LocalizationService.Format("Str_Ascii_TitleFmt", selected.Name);

                bool prevInitializing = _isInitializing;
                _isInitializing = true;
                try
                {
                    AsciiThemeWhiteRadio.IsChecked = theme == "white";
                    AsciiThemeMatrixRadio.IsChecked = theme == "matrix";
                    AsciiThemeCyanRadio.IsChecked = theme == "cyan";
                    AsciiThemeRedRadio.IsChecked = theme == "red";
                    AsciiDensitySlider.Value = density;
                    AsciiDensityValueText.Text = $"{density}%";
                }
                finally
                {
                    _isInitializing = prevInitializing;
                }

                AsciiEyeSettingsPanel.Visibility = Visibility.Visible;
                return;
            }

            AsciiEyeSettingsPanel.Visibility = Visibility.Collapsed;

            if (selected != null && selected.Kind == WallpaperKind.Video)
            {
                bool prevInitializing = _isInitializing;
                _isInitializing = true;
                try
                {
                    VideoAsciiToggle.IsChecked = _settings.VideoAsciiEnabled;
                    string mode = _settings.VideoAsciiColorMode;
                    VideoAsciiOriginalRadio.IsChecked = mode == "original";
                    VideoAsciiMatrixRadio.IsChecked = mode == "matrix";
                    VideoAsciiRedRadio.IsChecked = mode == "red";
                    VideoAsciiCyanRadio.IsChecked = mode == "cyan";
                    VideoAsciiBwRadio.IsChecked = mode == "bw";
                    int density = Math.Clamp(_settings.VideoAsciiDensity, 0, 100);
                    VideoAsciiDensitySlider.Value = density;
                    VideoAsciiDensityValueText.Text = $"{density}%";
                    string charset = _settings.VideoAsciiCharset == "terminal" ? "full" : _settings.VideoAsciiCharset;
                    VideoAsciiCharsetFullRadio.IsChecked = charset == "full";
                    VideoAsciiCharsetClassicRadio.IsChecked = charset == "classic";
                    VideoAsciiCharsetMinimalRadio.IsChecked = charset == "minimal";
                    VideoAsciiCharsetBlocksRadio.IsChecked = charset == "blocks";
                    int bgOpacity = Math.Clamp(_settings.VideoAsciiBgOpacity, 0, 40);
                    VideoAsciiBgOpacitySlider.Value = bgOpacity;
                    VideoAsciiBgOpacityValueText.Text = $"{bgOpacity}%";
                    VideoAsciiCursorGlowToggle.IsChecked = _settings.VideoAsciiCursorGlow;
                    VideoAsciiOptionsGrid.Visibility = _settings.VideoAsciiEnabled ? Visibility.Visible : Visibility.Collapsed;
                }
                finally
                {
                    _isInitializing = prevInitializing;
                }

                VideoAsciiSettingsPanel.Visibility = Visibility.Visible;
                return;
            }

            VideoAsciiSettingsPanel.Visibility = Visibility.Collapsed;
        }

        private void NotifyVideoAsciiSettingsChanged()
        {
            _onVideoAsciiSettingsChanged(
                _settings.VideoAsciiEnabled,
                _settings.VideoAsciiColorMode,
                _settings.VideoAsciiDensity,
                _settings.VideoAsciiCharset,
                _settings.VideoAsciiBgOpacity,
                _settings.VideoAsciiCursorGlow);
        }

        private void OnVideoAsciiToggleChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = VideoAsciiToggle.IsChecked == true;
            _settings.VideoAsciiEnabled = enabled;
            VideoAsciiOptionsGrid.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            NotifyVideoAsciiSettingsChanged();
            _onSaveSettings();
        }

        private void OnVideoAsciiColorModeChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string mode)
            {
                return;
            }

            _settings.VideoAsciiColorMode = mode;
            NotifyVideoAsciiSettingsChanged();
            _onSaveSettings();
        }

        private void OnVideoAsciiDensityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            int density = Math.Clamp((int)Math.Round(e.NewValue), 0, 100);
            _settings.VideoAsciiDensity = density;
            VideoAsciiDensityValueText.Text = $"{density}%";
            NotifyVideoAsciiSettingsChanged();

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();
        }

        private void OnVideoAsciiCharsetChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string charset)
            {
                return;
            }

            _settings.VideoAsciiCharset = charset;
            NotifyVideoAsciiSettingsChanged();
            _onSaveSettings();
        }

        private void OnVideoAsciiBgOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            int bgOpacity = Math.Clamp((int)Math.Round(e.NewValue), 0, 40);
            _settings.VideoAsciiBgOpacity = bgOpacity;
            VideoAsciiBgOpacityValueText.Text = $"{bgOpacity}%";
            NotifyVideoAsciiSettingsChanged();

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();
        }

        private void OnVideoAsciiCursorGlowChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            _settings.VideoAsciiCursorGlow = VideoAsciiCursorGlowToggle.IsChecked == true;
            NotifyVideoAsciiSettingsChanged();
            _onSaveSettings();
        }

        private void OnResetVideoAsciiClick(object sender, RoutedEventArgs e)
        {
            bool prevInitializing = _isInitializing;
            _isInitializing = true;
            try
            {
                _settings.VideoAsciiColorMode = "original";
                _settings.VideoAsciiCharset = "classic";
                _settings.VideoAsciiDensity = 50;
                _settings.VideoAsciiBgOpacity = 18;
                _settings.VideoAsciiCursorGlow = true;

                VideoAsciiOriginalRadio.IsChecked = true;
                VideoAsciiCharsetClassicRadio.IsChecked = true;
                VideoAsciiDensitySlider.Value = 50;
                VideoAsciiDensityValueText.Text = "50%";
                VideoAsciiBgOpacitySlider.Value = 18;
                VideoAsciiBgOpacityValueText.Text = "18%";
                VideoAsciiCursorGlowToggle.IsChecked = true;
            }
            finally
            {
                _isInitializing = prevInitializing;
            }

            NotifyVideoAsciiSettingsChanged();
            _onSaveSettings();
            ShowToast(LocalizationService.Get("Str_Toast_AsciiReset"), "\uE72C");
        }

        private void OnAsciiEyeThemeChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string theme)
            {
                return;
            }

            WallpaperItem? selected = _wallpapers.FirstOrDefault(w => w.IsSelected && w.IsInteractive);
            if (selected == null)
            {
                return;
            }

            int density = Math.Clamp((int)Math.Round(AsciiDensitySlider.Value), 0, 100);
            AppStateService.SetInteractiveSceneSettings(_settings, selected.Id, theme, density);
            _onInteractiveSettingsChanged(theme, density);
            _onSaveSettings();
        }

        private void OnAsciiEyeDensityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            WallpaperItem? selected = _wallpapers.FirstOrDefault(w => w.IsSelected && w.IsInteractive);
            if (selected == null)
            {
                return;
            }

            int density = Math.Clamp((int)Math.Round(e.NewValue), 0, 100);
            string theme = GetSelectedInteractiveTheme(selected.Id);
            AsciiDensityValueText.Text = $"{density}%";
            AppStateService.SetInteractiveSceneSettings(_settings, selected.Id, theme, density);
            _onInteractiveSettingsChanged(theme, density);

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();
        }

        private string GetSelectedInteractiveTheme(string wallpaperId)
        {
            if (AsciiThemeMatrixRadio.IsChecked == true) return "matrix";
            if (AsciiThemeCyanRadio.IsChecked == true) return "cyan";
            if (AsciiThemeRedRadio.IsChecked == true) return "red";
            if (AsciiThemeWhiteRadio.IsChecked == true) return "white";
            return AppStateService.GetInteractiveSceneSettings(_settings, wallpaperId).Theme;
        }

        private void OnToggleFavoriteClick(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement element && element.DataContext is WallpaperItem item)
            {
                _onToggleFavorite(item);
                RefreshLibraryView();
                ShowToast(
                    item.IsFavorite
                        ? LocalizationService.Get("Str_Toast_FavAdded")
                        : LocalizationService.Get("Str_Toast_FavRemoved"),
                    item.IsFavorite ? "\uE735" : "\uE734");
            }
        }

        private void OnRenameWallpaperClick(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement element && element.DataContext is WallpaperItem item && !item.IsBuiltIn)
            {
                ShowRenameModal(item);
            }
        }

        private void OnRenameModalBackdropClick(object sender, MouseButtonEventArgs e)
        {
            HideRenameModal();
        }

        private void OnRenameModalCardMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void OnCancelRenameClick(object sender, RoutedEventArgs e)
        {
            HideRenameModal();
        }

        private void OnRenameTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CommitRename();
                e.Handled = true;
            }
        }

        private void OnConfirmRenameClick(object sender, RoutedEventArgs e)
        {
            CommitRename();
        }

        private void CommitRename()
        {
            WallpaperItem? item = _pendingRenameItem;
            string newName = RenameTextBox.Text.Trim();
            if (item == null || item.IsBuiltIn || string.IsNullOrWhiteSpace(newName))
            {
                HideRenameModal();
                return;
            }

            HideRenameModal();
            _onRenameWallpaper(item, newName);
            RefreshLibraryView();
            ShowToast(LocalizationService.Get("Str_Toast_Renamed"), "\uE70F");
        }

        private void OnRemoveWallpaperClick(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement element && element.DataContext is WallpaperItem item && !item.IsBuiltIn)
            {
                ShowDeleteModal(item);
            }
        }

        private void OnDeleteModalBackdropClick(object sender, MouseButtonEventArgs e)
        {
            HideDeleteModal();
        }

        private void OnDeleteModalCardMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void OnCancelDeleteClick(object sender, RoutedEventArgs e)
        {
            HideDeleteModal();
        }

        private async void OnConfirmDeleteClick(object sender, RoutedEventArgs e)
        {
            WallpaperItem? item = _pendingDeleteItem;
            HideDeleteModal();

            if (item != null && !item.IsBuiltIn)
            {
                await _onRemoveWallpaper(item);
                ShowToast(LocalizationService.Get("Str_Toast_Deleted"), "\uE74D");
            }
        }

        private void OnSuggestWallpaperClick(object sender, RoutedEventArgs e)
        {
            ShowSuggestModal();
        }

        private void OnSuggestModalBackdropClick(object sender, MouseButtonEventArgs e)
        {
            HideSuggestModal();
        }

        private void OnSuggestModalCardMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void OnCloseSuggestClick(object sender, RoutedEventArgs e)
        {
            HideSuggestModal();
        }

        private void OnSendTelegramSuggestClick(object sender, RoutedEventArgs e)
        {
            OpenExternalUrl("https://t.me/wellyeah_support/2");
        }

        private void OnCreateGitHubIssueSuggestClick(object sender, RoutedEventArgs e)
        {
            OpenExternalUrl("https://github.com/wellyeahhh/WellPaper-Workshop/issues/new");
        }

        private void OnAboutLinkClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is string url && !string.IsNullOrWhiteSpace(url))
            {
                OpenExternalUrl(url);
            }
        }

        private async void OnCheckUpdatesClick(object sender, RoutedEventArgs e)
        {
            if (_isCheckingUpdates || _isDownloadingUpdate)
            {
                return;
            }

            _isCheckingUpdates = true;
            CheckUpdatesButton.IsEnabled = false;
            SetUpdateStatus(LocalizationService.Get("Str_Update_Checking"), (Brush)FindResource("TextSecondaryBrush"));

            try
            {
                UpdateCheckResult result = await _updateService.CheckForUpdatesAsync();
                if (!result.IsSuccess)
                {
                    SetUpdateStatus(LocalizationService.Get("Str_Update_CheckError"), new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x8A)));
                }
                else if (result.IsUpdateAvailable && result.Update != null)
                {
                    SetUpdateStatus(LocalizationService.Format("Str_Update_AvailableFmt", result.Update.DisplayVersion), (Brush)FindResource("AccentBrush"));
                    ShowUpdateModal(result.Update);
                }
                else
                {
                    SetUpdateStatus(LocalizationService.Get("Str_Update_UpToDate"), (Brush)FindResource("StatusActiveBrush"));
                }
            }
            catch
            {
                SetUpdateStatus(LocalizationService.Get("Str_Update_CheckError"), new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x8A)));
            }
            finally
            {
                CheckUpdatesButton.IsEnabled = true;
                _isCheckingUpdates = false;
            }
        }

        private void OnUpdateModalBackdropClick(object sender, MouseButtonEventArgs e)
        {
            if (_isDownloadingUpdate)
            {
                return;
            }

            HideUpdateModal();
        }

        private void OnUpdateModalCardMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void OnUpdateLaterClick(object sender, RoutedEventArgs e)
        {
            HideUpdateModal();
        }

        private void OnOpenUpdateGitHubClick(object sender, RoutedEventArgs e)
        {
            if (_availableUpdate != null && !string.IsNullOrWhiteSpace(_availableUpdate.HtmlUrl))
            {
                OpenExternalUrl(_availableUpdate.HtmlUrl);
            }
        }

        private async void OnUpdateNowClick(object sender, RoutedEventArgs e)
        {
            if (_isDownloadingUpdate || _availableUpdate == null)
            {
                return;
            }

            UpdateInfo update = _availableUpdate;
            _isDownloadingUpdate = true;
            _updateDownloadCts?.Dispose();
            _updateDownloadCts = new CancellationTokenSource();
            CancellationToken ct = _updateDownloadCts.Token;

            UpdateNowButton.IsEnabled = false;
            UpdateNowButtonText.Text = LocalizationService.Get("Str_Update_Downloading");
            UpdateLaterButton.Content = LocalizationService.Get("Str_Btn_Cancel");
            UpdateModalErrorText.Visibility = Visibility.Collapsed;
            UpdateModalErrorText.Text = string.Empty;
            UpdateProgressPanel.Visibility = Visibility.Visible;
            UpdateProgressBar.IsIndeterminate = false;
            UpdateProgressBar.Value = 0;
            UpdateProgressText.Text = LocalizationService.Get("Str_Update_ProgressZero");

            var progress = new Progress<DownloadProgressInfo>(info =>
            {
                double receivedMb = info.BytesReceived / (1024.0 * 1024.0);
                if (info.TotalBytes.HasValue && info.TotalBytes.Value > 0)
                {
                    double totalMb = info.TotalBytes.Value / (1024.0 * 1024.0);
                    UpdateProgressBar.IsIndeterminate = false;
                    UpdateProgressBar.Value = info.Percentage;
                    UpdateProgressText.Text = LocalizationService.Format(
                        "Str_Update_ProgressFmt",
                        info.Percentage,
                        receivedMb,
                        totalMb);
                }
                else
                {
                    UpdateProgressBar.IsIndeterminate = true;
                    UpdateProgressText.Text = LocalizationService.Format(
                        "Str_Update_ProgressMbFmt",
                        receivedMb);
                }
            });

            try
            {
                string installerPath = await _updateService.DownloadUpdateAsync(update, progress, ct);
                ct.ThrowIfCancellationRequested();

                var fileInfo = new FileInfo(installerPath);
                if (!fileInfo.Exists || fileInfo.Length == 0)
                {
                    throw new IOException(LocalizationService.Get("Str_Update_ErrCorrupt"));
                }

                UpdateProgressText.Text = LocalizationService.Get("Str_Update_Launching");

                Process.Start(new ProcessStartInfo
                {
                    FileName = installerPath,
                    Arguments = "/SILENT /CLOSEAPPLICATIONS /NORESTART",
                    UseShellExecute = true
                });

                _onRequestExit();
            }
            catch (OperationCanceledException)
            {
                UpdateProgressPanel.Visibility = Visibility.Collapsed;
                UpdateNowButton.IsEnabled = true;
                UpdateNowButtonText.Text = LocalizationService.Get("Str_Update_Now");
                UpdateLaterButton.Content = LocalizationService.Get("Str_Update_Later");
            }
            catch (Exception ex)
            {
                UpdateProgressPanel.Visibility = Visibility.Collapsed;
                UpdateModalErrorText.Text = LocalizationService.Format("Str_Update_ErrDownloadFmt", ex.Message);
                UpdateModalErrorText.Visibility = Visibility.Visible;
                UpdateNowButton.IsEnabled = true;
                UpdateNowButtonText.Text = LocalizationService.Get("Str_Update_Retry");
                UpdateLaterButton.Content = LocalizationService.Get("Str_Update_Later");
            }
            finally
            {
                _isDownloadingUpdate = false;
                _updateDownloadCts?.Dispose();
                _updateDownloadCts = null;
            }
        }

        private void OpenExternalUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
                ShowToast(LocalizationService.Get("Str_Toast_LinkError"), "\uE783");
            }
        }

        #endregion

        #region Settings Handlers

        private async void OnVolumeSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            int volume = Math.Clamp((int)Math.Round(e.NewValue), 0, 100);
            if (volume > 0)
            {
                _lastNonZeroVolume = volume;
            }
            _settings.Volume = volume;
            UpdateVolumeLabel(volume);
            UpdateQuickMuteButton(volume);

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();

            await _onVolumeChanged(volume);
        }

        private async void OnPlaybackSpeedSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            double speed = Math.Clamp(Math.Round(e.NewValue, 2), 0.25, 2.0);
            _settings.PlaybackSpeed = speed;
            UpdateSpeedLabel(speed);

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();

            await _onPlaybackSpeedChanged(speed);
        }

        private async void OnFitModeChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string tag)
            {
                return;
            }

            VideoFitMode mode = tag switch
            {
                "Contain" => VideoFitMode.Contain,
                "Fill" => VideoFitMode.Fill,
                _ => VideoFitMode.Cover
            };

            _settings.VideoFitMode = mode;
            _onSaveSettings();
            await _onVideoFitModeChanged(mode);
        }

        private async void OnPhotoEffectChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string tag)
            {
                return;
            }

            LivePhotoEffect effect = tag switch
            {
                "None" => LivePhotoEffect.None,
                "Snow" => LivePhotoEffect.Snow,
                "Rain" => LivePhotoEffect.Rain,
                "Sparks" => LivePhotoEffect.Sparks,
                _ => LivePhotoEffect.Particles
            };

            _settings.PhotoEffect = effect;
            _onSaveSettings();
            await _onPhotoEffectChanged(effect);
        }

        private async void OnImageFilterSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing)
            {
                return;
            }

            int brightness = Math.Clamp((int)Math.Round(BrightnessSlider.Value), 50, 150);
            int contrast = Math.Clamp((int)Math.Round(ContrastSlider.Value), 50, 150);
            int saturation = Math.Clamp((int)Math.Round(SaturationSlider.Value), 0, 200);
            int blur = Math.Clamp((int)Math.Round(BlurSlider.Value), 0, 20);

            _settings.FilterBrightness = brightness;
            _settings.FilterContrast = contrast;
            _settings.FilterSaturation = saturation;
            _settings.FilterBlur = blur;
            UpdateFilterLabels();

            _settingsSaveTimer.Stop();
            _settingsSaveTimer.Start();

            await _onImageFiltersChanged(brightness, contrast, saturation, blur);
        }

        private async void OnResetFiltersClick(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            BrightnessSlider.Value = 100;
            ContrastSlider.Value = 100;
            SaturationSlider.Value = 100;
            BlurSlider.Value = 0;
            _isInitializing = false;

            _settings.FilterBrightness = 100;
            _settings.FilterContrast = 100;
            _settings.FilterSaturation = 100;
            _settings.FilterBlur = 0;
            UpdateFilterLabels();

            _onSaveSettings();
            await _onImageFiltersChanged(100, 100, 100, 0);
            ShowToast(LocalizationService.Get("Str_Toast_FiltersReset"), "\uE72C");
        }

        private void OnAutoRotateSettingsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = AutoRotateToggle.IsChecked == true;
            RotationInterval interval =
                Rotate15mRadio.IsChecked == true ? RotationInterval.Minutes15 :
                Rotate1hRadio.IsChecked == true ? RotationInterval.Hour1 :
                RotateStartupRadio.IsChecked == true ? RotationInterval.OnStartup :
                RotationInterval.Minutes30;
            RotationSource source = RotateFavoritesRadio.IsChecked == true
                ? RotationSource.FavoritesOnly
                : RotationSource.AllLibrary;

            _settings.AutoRotateEnabled = enabled;
            _settings.AutoRotateInterval = interval;
            _settings.AutoRotateSource = source;
            UpdateAutoRotateOptionsState();

            _onAutoRotateSettingsChanged(enabled, interval, source);
            _onSaveSettings();
        }

        private void OnAutoPauseChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = AutoPauseToggle.IsChecked == true;
            _settings.AutoPauseFullscreen = enabled;
            UpdateDeepGameModeState();
            _onAutoPauseChanged(enabled);
            _onSaveSettings();
        }

        private async void OnDeepGameModeChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = DeepGameModeToggle.IsChecked == true;
            _settings.DeepGameModeSuspend = enabled;
            _onSaveSettings();
            await _onDeepGameModeChanged(enabled);
        }

        private async void OnBuiltInFpsLimitChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string tag)
            {
                return;
            }

            int fps = tag == "30" ? 30 : 60;
            _settings.BuiltInFpsLimit = fps;
            _onSaveSettings();
            await _onBuiltInFpsLimitChanged(fps);
            ShowToast(LocalizationService.Format("Str_Toast_FpsFmt", fps), "\uE9D9");
        }

        private async void OnPauseOnBatteryChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = PauseOnBatteryToggle.IsChecked == true;
            _settings.PauseOnBattery = enabled;
            _onSaveSettings();
            await _onPauseOnBatteryChanged(enabled);
        }

        private void OnLanguageChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing || sender is not RadioButton radio || radio.Tag is not string lang)
            {
                return;
            }

            if (string.Equals(_settings.Language, lang, StringComparison.OrdinalIgnoreCase)
                && string.Equals(LocalizationService.CurrentLanguage, lang, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _settings.Language = lang;
            _onSaveSettings();
            LocalizationService.ApplyLanguage(lang);
        }

        private void OnUiLanguageChanged()
        {
            ConfigPathText.Text = LocalizationService.Format("Str_About_ConfigPathFmt", _configPath);
            UpdateLibrarySubtitle();
            UpdateVolumeLabel((int)Math.Round(VolumeSlider.Value));
            UpdateSpeedLabel(PlaybackSpeedSlider.Value);
            UpdateQuickMuteButton((int)Math.Round(VolumeSlider.Value));
            UpdateInteractiveSettingsPanel();
            UpdateWindowChromeForState();
            foreach (WorkshopItem ws in _workshopItems)
            {
                ws.RefreshLocalizedProperties();
            }
            if (_workshopIsOnline.HasValue)
            {
                WorkshopSubtitleText.Text = _workshopIsOnline.Value
                    ? LocalizationService.Get("Str_Ws_SubtitleOnline")
                    : LocalizationService.Get("Str_Ws_SubtitleOffline");
            }
        }

        private void OnStartWithWindowsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool enabled = StartWithWindowsToggle.IsChecked == true;
            bool ok = _onStartWithWindowsChanged(enabled);
            if (!ok)
            {
                _isInitializing = true;
                StartWithWindowsToggle.IsChecked = !enabled;
                _isInitializing = false;
                if (StartupService.IsDebugBuildOrPath())
                {
                    ShowToast(LocalizationService.Get("Str_Toast_DebugStartup"), "\uE72E");
                }
                return;
            }

            _settings.StartWithWindows = enabled;
            _onSaveSettings();
        }

        #endregion
    }
}
