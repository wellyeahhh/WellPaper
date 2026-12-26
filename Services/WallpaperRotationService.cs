using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using WellPaper.Models;

namespace WellPaper.Services
{
    public sealed class WallpaperRotationService : IDisposable
    {
        private readonly DispatcherTimer _timer;
        private bool _disposed;

        public event Action? RotateRequested;

        public WallpaperRotationService()
        {
            _timer = new DispatcherTimer();
            _timer.Tick += (_, _) => RotateRequested?.Invoke();
        }

        public void Configure(bool enabled, RotationInterval interval)
        {
            if (_disposed)
            {
                return;
            }

            _timer.Stop();

            if (!enabled || interval == RotationInterval.OnStartup)
            {
                return;
            }

            _timer.Interval = interval switch
            {
                RotationInterval.Minutes15 => TimeSpan.FromMinutes(15),
                RotationInterval.Minutes30 => TimeSpan.FromMinutes(30),
                RotationInterval.Hour1 => TimeSpan.FromHours(1),
                _ => TimeSpan.FromMinutes(30)
            };
            _timer.Start();
        }

        public static WallpaperItem? PickNextWallpaper(
            IReadOnlyList<WallpaperItem> allWallpapers,
            string currentWallpaperId,
            RotationSource source)
        {
            List<WallpaperItem> eligible = allWallpapers
                .Where(w => w.IsBuiltIn || (!string.IsNullOrWhiteSpace(w.FilePath) && File.Exists(w.FilePath)))
                .Where(w => source != RotationSource.FavoritesOnly || w.IsFavorite)
                .ToList();

            if (eligible.Count == 0)
            {
                return null;
            }

            if (eligible.Count == 1)
            {
                return string.Equals(eligible[0].Id, currentWallpaperId, StringComparison.OrdinalIgnoreCase)
                    ? null
                    : eligible[0];
            }

            int currentIndex = eligible.FindIndex(w =>
                string.Equals(w.Id, currentWallpaperId, StringComparison.OrdinalIgnoreCase));

            int nextIndex = currentIndex >= 0
                ? (currentIndex + 1) % eligible.Count
                : 0;

            return eligible[nextIndex];
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _timer.Stop();
        }
    }
}
