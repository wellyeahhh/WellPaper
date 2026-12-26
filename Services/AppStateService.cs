using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using WellPaper.Models;

namespace WellPaper.Services
{
    public sealed class AppStateService
    {
        public const string BuiltInAuroraId = "builtin-aurora-particles";
        public const string BuiltInMatrixId = "builtin-cyber-matrix";
        public const string BuiltInNeonWavesId = "builtin-neon-waves";
        public const string BuiltInStarfieldId = "builtin-starfield";
        public const string BuiltInJustClockId = "builtin-just-clock";
        public const string BuiltInSynthwaveId = "builtin-synthwave-sunset";
        public const string BuiltInRainyWindowId = "builtin-rainy-window";
        public const string BuiltInFirefliesId = "builtin-fireflies";
        public const string BuiltInOceanBokehId = "builtin-ocean-bokeh";
        public const string BuiltInGeometricMeshId = "builtin-geometric-mesh";
        public const string BuiltInLavaLampId = "builtin-lava-lamp";
        public const string BuiltInSnowfallId = "builtin-snowfall";
        public const string BuiltInHexagonPulseId = "builtin-hexagon-pulse";
        public const string BuiltInSakuraPetalsId = "builtin-sakura-petals";
        public const string BuiltInSolarSystemId = "builtin-solar-system";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public string AppDataDirectory { get; }

        public string ThumbnailsDirectory { get; }

        public string WorkshopDirectory { get; }

        public string StateFilePath { get; }

        public AppStateService()
        {
            AppDataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WellPaper");
            ThumbnailsDirectory = Path.Combine(AppDataDirectory, "Thumbnails");
            WorkshopDirectory = Path.Combine(AppDataDirectory, "Workshop");
            StateFilePath = Path.Combine(AppDataDirectory, "state.json");
        }

        public static WallpaperItem CreateBuiltInAurora()
        {
            return new WallpaperItem
            {
                Id = BuiltInAuroraId,
                Name = "Aurora Particles",
                Description = "Плавный градиент и летающие частицы",
                FilePath = "wallpaper.html",
                Kind = WallpaperKind.BuiltInHtml,
                IsBuiltIn = true
            };
        }

        public static IReadOnlyList<WallpaperItem> CreateBuiltInWallpapers()
        {
            return new[]
            {
                CreateBuiltInAurora(),
                new WallpaperItem
                {
                    Id = BuiltInMatrixId,
                    Name = "Cyber Matrix",
                    Description = "Мягкий цифровой дождь в стиле «Матрицы»",
                    FilePath = "cyber-matrix.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInNeonWavesId,
                    Name = "Neon Waves",
                    Description = "Плавные переливающиеся неоновые волны",
                    FilePath = "neon-waves.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInStarfieldId,
                    Name = "Starfield",
                    Description = "Спокойный полёт сквозь глубокий космос",
                    FilePath = "starfield.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInJustClockId,
                    Name = "Just Clock",
                    Description = "Живые часы с датой на тёмном фоне",
                    FilePath = "just-clock.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInSynthwaveId,
                    Name = "Synthwave Sunset",
                    Description = "Ретро-сетка и неоновый закат",
                    FilePath = "synthwave-sunset.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInRainyWindowId,
                    Name = "Rainy Window",
                    Description = "Капли дождя на тёмном стекле",
                    FilePath = "rainy-window.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInFirefliesId,
                    Name = "Fireflies",
                    Description = "Тёплые светлячки в ночном тумане",
                    FilePath = "fireflies.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInOceanBokehId,
                    Name = "Ocean Bokeh",
                    Description = "Мягкие световые блики в синих тонах",
                    FilePath = "ocean-bokeh.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInGeometricMeshId,
                    Name = "Geometric Mesh",
                    Description = "Движущаяся сеть точек и линий",
                    FilePath = "geometric-mesh.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInLavaLampId,
                    Name = "Lava Lamp",
                    Description = "Мягкие перетекающие неоновые сферы",
                    FilePath = "lava-lamp.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInSnowfallId,
                    Name = "Snowfall",
                    Description = "Спокойный падающий снег в глубине",
                    FilePath = "snowfall.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInHexagonPulseId,
                    Name = "Hexagon Pulse",
                    Description = "Футуристичные соты с пульсацией света",
                    FilePath = "hexagon-pulse.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInSakuraPetalsId,
                    Name = "Sakura Petals",
                    Description = "Падающие лепестки сакуры на закате",
                    FilePath = "sakura-petals.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                },
                new WallpaperItem
                {
                    Id = BuiltInSolarSystemId,
                    Name = "Solar System",
                    Description = "Минималистичная солнечная система",
                    FilePath = "solar-system.html",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true
                }
            };
        }

        public AppSettings Load()
        {
            try
            {
                if (!File.Exists(StateFilePath))
                {
                    return new AppSettings();
                }

                string json = File.ReadAllText(StateFilePath);
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (settings == null)
                {
                    return new AppSettings();
                }

                settings.Volume = Math.Clamp(settings.Volume, 0, 100);
                settings.PlaybackSpeed = settings.PlaybackSpeed <= 0
                    ? 1.0
                    : Math.Clamp(Math.Round(settings.PlaybackSpeed, 2), 0.25, 2.0);
                if (!Enum.IsDefined(settings.VideoFitMode))
                {
                    settings.VideoFitMode = VideoFitMode.Cover;
                }

                if (!Enum.IsDefined(settings.PhotoEffect))
                {
                    settings.PhotoEffect = LivePhotoEffect.Particles;
                }

                settings.FilterBrightness = settings.FilterBrightness <= 0
                    ? 100
                    : Math.Clamp(settings.FilterBrightness, 50, 150);
                settings.FilterContrast = settings.FilterContrast <= 0
                    ? 100
                    : Math.Clamp(settings.FilterContrast, 50, 150);
                settings.FilterSaturation = Math.Clamp(settings.FilterSaturation, 0, 200);
                settings.FilterBlur = Math.Clamp(settings.FilterBlur, 0, 20);

                if (!Enum.IsDefined(settings.AutoRotateInterval))
                {
                    settings.AutoRotateInterval = RotationInterval.Minutes30;
                }

                if (!Enum.IsDefined(settings.AutoRotateSource))
                {
                    settings.AutoRotateSource = RotationSource.AllLibrary;
                }

                settings.FavoriteWallpaperIds ??= new List<string>();
                settings.BuiltInFpsLimit = settings.BuiltInFpsLimit == 30 ? 30 : 60;
                settings.CustomWallpapers ??= new List<WallpaperItem>();
                if (string.IsNullOrWhiteSpace(settings.SelectedWallpaperId))
                {
                    settings.SelectedWallpaperId = BuiltInAuroraId;
                }

                return settings;
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(AppDataDirectory);
                string tempPath = StateFilePath + ".tmp";
                string json = JsonSerializer.Serialize(settings, JsonOptions);
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, StateFilePath, overwrite: true);
            }
            catch
            {
                // Ignore transient disk write failures to avoid crashing the background app.
            }
        }
    }
}
