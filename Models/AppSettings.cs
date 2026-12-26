using System.Collections.Generic;

namespace WellPaper.Models
{
    public enum VideoFitMode
    {
        Cover,
        Contain,
        Fill
    }

    public enum RotationInterval
    {
        Minutes15,
        Minutes30,
        Hour1,
        OnStartup
    }

    public enum RotationSource
    {
        AllLibrary,
        FavoritesOnly
    }

    public enum LivePhotoEffect
    {
        None,
        Particles,
        Snow,
        Rain,
        Sparks
    }

    public sealed class AppSettings
    {
        public string SelectedWallpaperId { get; set; } = "builtin-aurora-particles";

        public int Volume { get; set; } = 0;

        public double PlaybackSpeed { get; set; } = 1.0;

        public VideoFitMode VideoFitMode { get; set; } = VideoFitMode.Cover;

        public LivePhotoEffect PhotoEffect { get; set; } = LivePhotoEffect.Particles;

        public bool AutoPauseFullscreen { get; set; } = true;

        public bool DeepGameModeSuspend { get; set; } = true;

        public int BuiltInFpsLimit { get; set; } = 60;

        public bool PauseOnBattery { get; set; } = true;

        public int FilterBrightness { get; set; } = 100;

        public int FilterContrast { get; set; } = 100;

        public int FilterSaturation { get; set; } = 100;

        public int FilterBlur { get; set; } = 0;

        public List<string> FavoriteWallpaperIds { get; set; } = new List<string>();

        public bool AutoRotateEnabled { get; set; } = false;

        public RotationInterval AutoRotateInterval { get; set; } = RotationInterval.Minutes30;

        public RotationSource AutoRotateSource { get; set; } = RotationSource.AllLibrary;

        public bool StartWithWindows { get; set; } = false;

        public List<WallpaperItem> CustomWallpapers { get; set; } = new List<WallpaperItem>();
    }
}
