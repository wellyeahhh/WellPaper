using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using WellPaper.Models;

namespace WellPaper.Services
{
    public sealed record InteractiveSceneDefinition(
        string Id,
        string Name,
        string Description,
        string FileName,
        string DefaultTheme,
        int DefaultDensity);

    public sealed class AppStateService
    {
        public const string BuiltInAuroraId = "builtin-aurora-particles";
        public const string BuiltInAsciiEyeId = "builtin-ascii-eye";
        public const string BuiltInAsciiScorpionId = "builtin-ascii-scorpion";
        public const string BuiltInAsciiButterflyId = "builtin-ascii-butterfly";
        public const string BuiltInAsciiSakuraVolcanoId = "builtin-ascii-sakura-volcano";
        public const string BuiltInMatrixId = "builtin-cyber-matrix";

        public static readonly IReadOnlyList<InteractiveSceneDefinition> InteractiveScenes = new[]
        {
            new InteractiveSceneDefinition(
                BuiltInAsciiEyeId,
                "ASCII Eye",
                "Интерактивный ASCII-глаз, следящий за курсором",
                "ascii-eye.html",
                "white",
                50),
            new InteractiveSceneDefinition(
                BuiltInAsciiScorpionId,
                "ASCII Scorpion",
                "Интерактивный ASCII-скорпион, ползущий за курсором и бьющий жалом",
                "ascii-scorpion.html",
                "matrix",
                50),
            new InteractiveSceneDefinition(
                BuiltInAsciiButterflyId,
                "ASCII Butterfly",
                "Интерактивная ASCII-бабочка с переливом палитр и живым терминалом",
                "ascii-butterfly.html",
                "white",
                50),
            new InteractiveSceneDefinition(
                BuiltInAsciiSakuraVolcanoId,
                "ASCII Sakura & Volcano",
                "Японская ночь: сакура с вихрем лепестков и извергающийся вулкан",
                "ascii-sakura-volcano.html",
                "white",
                50)
        };

        public static (string Theme, int Density) GetInteractiveSceneSettings(AppSettings settings, string? wallpaperId)
        {
            string fallbackTheme = "white";
            int fallbackDensity = 50;

            if (!string.IsNullOrWhiteSpace(wallpaperId))
            {
                foreach (InteractiveSceneDefinition def in InteractiveScenes)
                {
                    if (string.Equals(def.Id, wallpaperId, StringComparison.OrdinalIgnoreCase))
                    {
                        fallbackTheme = def.DefaultTheme;
                        fallbackDensity = def.DefaultDensity;
                        break;
                    }
                }

                if (settings.InteractiveSettings != null
                    && settings.InteractiveSettings.TryGetValue(wallpaperId, out InteractiveSceneSettings? sceneSettings)
                    && sceneSettings != null)
                {
                    return (
                        NormalizeInteractiveTheme(sceneSettings.Theme, fallbackTheme),
                        Math.Clamp(sceneSettings.Density, 0, 100));
                }

                if (string.Equals(wallpaperId, BuiltInAsciiEyeId, StringComparison.OrdinalIgnoreCase))
                {
                    return (
                        NormalizeInteractiveTheme(settings.AsciiEyeTheme, fallbackTheme),
                        Math.Clamp(settings.AsciiEyeDensity, 0, 100));
                }
            }

            return (fallbackTheme, fallbackDensity);
        }

        public static void SetInteractiveSceneSettings(
            AppSettings settings,
            string wallpaperId,
            string theme,
            int density)
        {
            if (string.IsNullOrWhiteSpace(wallpaperId))
            {
                return;
            }

            string normalizedTheme = NormalizeInteractiveTheme(theme, "white");
            int clampedDensity = Math.Clamp(density, 0, 100);

            settings.InteractiveSettings ??= new Dictionary<string, InteractiveSceneSettings>(StringComparer.OrdinalIgnoreCase);
            settings.InteractiveSettings[wallpaperId] = new InteractiveSceneSettings
            {
                Theme = normalizedTheme,
                Density = clampedDensity
            };

            if (string.Equals(wallpaperId, BuiltInAsciiEyeId, StringComparison.OrdinalIgnoreCase))
            {
                settings.AsciiEyeTheme = normalizedTheme;
                settings.AsciiEyeDensity = clampedDensity;
            }
        }

        private static string NormalizeInteractiveTheme(string? theme, string fallback)
        {
            return theme is "white" or "matrix" or "cyan" or "red" ? theme : fallback;
        }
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
            var list = new List<WallpaperItem>
            {
                CreateBuiltInAurora()
            };

            foreach (InteractiveSceneDefinition scene in InteractiveScenes)
            {
                list.Add(new WallpaperItem
                {
                    Id = scene.Id,
                    Name = scene.Name,
                    Description = scene.Description,
                    FilePath = $"Interactive/{scene.FileName}",
                    Kind = WallpaperKind.BuiltInHtml,
                    IsBuiltIn = true,
                    IsInteractive = true
                });
            }

            list.AddRange(new[]
            {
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
            });

            return list;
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
                settings.AsciiEyeTheme = settings.AsciiEyeTheme is "white" or "matrix" or "cyan" or "red"
                    ? settings.AsciiEyeTheme
                    : "white";
                settings.AsciiEyeDensity = Math.Clamp(settings.AsciiEyeDensity, 0, 100);

                var normalizedInteractive = new Dictionary<string, InteractiveSceneSettings>(StringComparer.OrdinalIgnoreCase);
                if (settings.InteractiveSettings != null)
                {
                    foreach ((string key, InteractiveSceneSettings? value) in settings.InteractiveSettings)
                    {
                        if (string.IsNullOrWhiteSpace(key) || value == null)
                        {
                            continue;
                        }

                        normalizedInteractive[key] = new InteractiveSceneSettings
                        {
                            Theme = NormalizeInteractiveTheme(value.Theme, "white"),
                            Density = Math.Clamp(value.Density, 0, 100)
                        };
                    }
                }
                settings.InteractiveSettings = normalizedInteractive;
                settings.VideoAsciiColorMode = settings.VideoAsciiColorMode is "original" or "matrix" or "red" or "cyan" or "bw"
                    ? settings.VideoAsciiColorMode
                    : "original";
                settings.VideoAsciiDensity = Math.Clamp(settings.VideoAsciiDensity, 0, 100);
                if (settings.VideoAsciiCharset == "terminal")
                {
                    settings.VideoAsciiCharset = "full";
                }
                settings.VideoAsciiCharset = settings.VideoAsciiCharset is "full" or "classic" or "minimal" or "blocks"
                    ? settings.VideoAsciiCharset
                    : "classic";
                settings.VideoAsciiBgOpacity = Math.Clamp(settings.VideoAsciiBgOpacity, 0, 40);
                settings.Language = settings.Language is "ru" or "en" ? settings.Language : string.Empty;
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

        public static void ApplyLocalizedBuiltInDescriptions(IEnumerable<WallpaperItem> wallpapers)
        {
            foreach (WallpaperItem item in wallpapers)
            {
                if (!item.IsBuiltIn)
                {
                    continue;
                }

                string? key = item.Id switch
                {
                    BuiltInAuroraId => "Str_Desc_Aurora",
                    BuiltInAsciiEyeId => "Str_Desc_AsciiEye",
                    BuiltInAsciiScorpionId => "Str_Desc_AsciiScorpion",
                    BuiltInAsciiButterflyId => "Str_Desc_AsciiButterfly",
                    BuiltInAsciiSakuraVolcanoId => "Str_Desc_AsciiSakuraVolcano",
                    BuiltInMatrixId => "Str_Desc_Matrix",
                    BuiltInNeonWavesId => "Str_Desc_NeonWaves",
                    BuiltInStarfieldId => "Str_Desc_Starfield",
                    BuiltInJustClockId => "Str_Desc_JustClock",
                    BuiltInSynthwaveId => "Str_Desc_Synthwave",
                    BuiltInRainyWindowId => "Str_Desc_RainyWindow",
                    BuiltInFirefliesId => "Str_Desc_Fireflies",
                    BuiltInOceanBokehId => "Str_Desc_OceanBokeh",
                    BuiltInGeometricMeshId => "Str_Desc_GeometricMesh",
                    BuiltInLavaLampId => "Str_Desc_LavaLamp",
                    BuiltInSnowfallId => "Str_Desc_Snowfall",
                    BuiltInHexagonPulseId => "Str_Desc_HexagonPulse",
                    BuiltInSakuraPetalsId => "Str_Desc_SakuraPetals",
                    BuiltInSolarSystemId => "Str_Desc_SolarSystem",
                    _ => null
                };

                if (key != null)
                {
                    item.Description = LocalizationService.Get(key);
                }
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
