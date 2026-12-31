<div align="center">
  <img src="Assets/logo.png" alt="WellPaper Logo" width="112" />
  <h1>WellPaper v1.3.0</h1>
  <p>
    <strong>Free, lightweight live wallpaper engine for Windows 10 / 11 in Fluent Design</strong><br />
    <em>Бесплатные живые обои для Windows 10 / 11 в стиле Fluent Design — без рекламы и привязки к Steam</em>
  </p>

  <p>
    <a href="https://github.com/wellyeahhh/WellPaper/releases/latest"><img src="https://img.shields.io/badge/release-v1.3.0-00d4ff?style=flat-square&logo=github" alt="Release v1.3.0" /></a>
    <img src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011%20(x64)-0078d4?style=flat-square&logo=windows" alt="Windows 10/11 x64" />
    <img src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square&logo=dotnet" alt=".NET 10" />
    <img src="https://img.shields.io/badge/price-Free%20%2F%20No%20Ads-10b981?style=flat-square" alt="Free and Ad-Free" />
    <a href="https://wellyeahhh.github.io/"><img src="https://img.shields.io/badge/website-wellyeahhh.github.io-18181b?style=flat-square" alt="Website" /></a>
    <a href="https://t.me/wellyeah_dev"><img src="https://img.shields.io/badge/Telegram-@wellyeah__dev-26a5e4?style=flat-square&logo=telegram" alt="Telegram" /></a>
  </p>

  <p>
    <a href="#-english"><strong>🇬🇧 English</strong></a>
    &nbsp;·&nbsp;
    <a href="#-русский"><strong>🇷🇺 Русский</strong></a>
    &nbsp;·&nbsp;
    <a href="https://github.com/wellyeahhh/WellPaper/releases/download/1.3.0/WellPaper_Setup_1.3.0.exe"><strong>⬇ Download v1.3.0</strong></a>
    &nbsp;·&nbsp;
    <a href="https://wellyeahhh.github.io/">Website</a>
    &nbsp;·&nbsp;
    <a href="https://t.me/wellyeah_dev">Telegram</a>
  </p>
</div>

---

## 🇬🇧 English

**WellPaper** is a free, open-source live wallpaper engine for Windows 10 / 11 (x64) built with a dark Fluent Design interface. It renders behind your desktop icons (`Progman` / `WorkerW`) so icons stay fully clickable, with no ads and no Steam required.

### 🆕 What's New in v1.3.0

- **Built-in Workshop 2.0** with 3 sources inside the app: curated **WellPaper Collection (GitHub)**, **MotionBGs**, and **MoeWalls**, plus 1-click auto-import and full browser RAM cleanup on close.
- **8 Live Clock Styles** directly over any wallpaper with 3×3 anchor positioning, X/Y fine-tuning, glow, glass backdrop, and **Auto for ASCII** coloring.
- **Real-time ASCII Engine & Video Filters** — convert any video to ASCII on the fly with Duotone/HEX color options, custom characters, Blur, vignette, Flip X, and fit modes.
- **Per-Wallpaper Profiles & Accent Themes** — every wallpaper remembers its own clock, filter, and ASCII setup, plus one-click clock style sync across your library.

### ✨ Key Features

- **🛒 Built-in Workshop 2.0**
  - 3 integrated sources directly inside the app: curated **WellPaper Collection** (GitHub), **MotionBGs**, and **MoeWalls**.
  - 1-click auto-import for `.mp4`, `.webm`, `.mkv`, `.mov` and automatic `.zip` extraction with generated thumbnails.
  - Built-in popup ad blocker and full browser memory unload when you close the Workshop tab.
- **🕒 8 Live Clock Styles over Wallpapers**
  - Styles: `Minimal / Glass`, `ASCII / Terminal`, `Cyber / Split`, `Retro Digital`, `Flip / Card`, `Outline / Hollow`, `Bold / Poster`, `Analog / Minimal`.
  - 3×3 grid presets + fine X/Y sliders, scale, opacity, glow, soft shadow, glass backdrop, 12/24h format, optional date/seconds, custom color, or **Auto for ASCII** mode.
- **⌨️ Real-time ASCII Engine & Video Filters**
  - 4 built-in interactive ASCII scenes (*Butterfly*, *Eye*, *Sakura Volcano*, *Scorpion*) + real-time video-to-ASCII conversion for any clip.
  - Custom character sets, contrast & grid density controls, Duotone mode, and single-color picker via palette/HEX.
  - Live video filters: brightness, contrast, saturation, **Blur**, vignette, playback speed (`0.25x–2.0x`), horizontal mirror (**Flip X**), and fit modes (**Fill** / **Fit** / **Stretch**).
- **🎛️ Per-Wallpaper Profiles & Performance**
  - Individual clock, filter, and ASCII profiles saved per wallpaper, plus a one-click button to apply the current clock style to all wallpapers.
  - Custom UI accent color picker, fullscreen **Game Mode** auto-pause (`TrySuspendAsync` / `Resume`), pause on screen lock (`Win+L`) / battery, and low footprint (**~170–200 MB RAM** in the background, **~240 MB** with Workshop open).
  - Completely free, ad-free, and Steam-free (Windows 10 / 11, x64).
- **🖼️ Classic Scenes & Live Photo Mode**
  - 15 built-in lightweight HTML5/Canvas scenes (*Aurora Particles, Cyber Matrix, Neon Waves, Starfield, Just Clock, Synthwave Sunset, Rainy Window, Fireflies, Ocean Bokeh, Geometric Mesh, Lava Lamp, Snowfall, Hexagon Pulse, Sakura Petals, Solar System*).
  - **Live Photo** for `.jpg`, `.jpeg`, `.png`, `.webp` with cursor-driven 2.5D parallax and atmospheric particle overlays.
  - Favorites, search, scheduled rotation, Drag & Drop import, system tray controls, and optional Windows startup.

### 🛠️ Tech Stack

| Layer | Technology |
| :--- | :--- |
| Language & Runtime | `C#`, `.NET 10` (`net10.0-windows`) |
| UI Framework | `WPF` (Windows 11 dark Fluent Design) |
| Rendering Engine | `Microsoft WebView2` |
| OS Integration | `WinAPI` (`Progman`, `WorkerW`, `IShellItemImageFactory`, `SHQueryUserNotificationState`, System Tray) |
| Installer | `Inno Setup` |

### 🚀 Installation & Build

- **Recommended (Installer):** Download **[WellPaper_Setup_1.3.0.exe](https://github.com/wellyeahhh/WellPaper/releases/download/1.3.0/WellPaper_Setup_1.3.0.exe)** or visit **[Releases (latest)](https://github.com/wellyeahhh/WellPaper/releases/latest)**.
- **Build from source:**
  ```powershell
  dotnet build -c Release
  ```
- **Publish self-contained build (`win-x64`):**
  ```powershell
  dotnet publish -c Release -r win-x64 --self-contained true -o .\Publish
  ```

### 🔗 Links

- 🌐 Website: [wellyeahhh.github.io](https://wellyeahhh.github.io/)
- 📣 Telegram: [@wellyeah_dev](https://t.me/wellyeah_dev)
- 📦 Releases: [github.com/wellyeahhh/WellPaper/releases/latest](https://github.com/wellyeahhh/WellPaper/releases/latest)
- 🗂️ Workshop Catalog: [github.com/wellyeahhh/WellPaper-Workshop](https://github.com/wellyeahhh/WellPaper-Workshop)

---

## 🇷🇺 Русский

**WellPaper** — бесплатное и лёгкое приложение с открытым исходным кодом для установки живых обоев на рабочий стол Windows 10 / 11 (x64). Обои отображаются за иконками рабочего стола (`Progman` / `WorkerW`), иконки остаются полностью кликабельными — без рекламы и привязки к Steam.

### 🆕 Что нового в v1.3.0

- **Встроенная Мастерская 2.0** с 3 источниками прямо в приложении: курируемая **Подборка WellPaper (GitHub)**, **MotionBGs** и **MoeWalls**, плюс авто-импорт в 1 клик и полная выгрузка браузера из ОЗУ после закрытия вкладки.
- **8 стилей живых часов** поверх любых обоев с позиционированием по сетке 3×3, ползунками X/Y, glow, стеклянной подложкой и режимом **«Авто под ASCII»**.
- **Продвинутый ASCII-движок и видеофильтры** — конвертация любых видео в ASCII в реальном времени с Duotone/HEX-палитрой, своими символами, размытием (Blur), виньеткой, Flip X и режимами заполнения.
- **Личные профили и акцентные цвета** — индивидуальные настройки часов, фильтров и ASCII для каждых обоев + применение стиля часов ко всем обоям в 1 клик.

### ✨ Ключевые возможности

- **🛒 Встроенная Мастерская 2.0**
  - 3 источника прямо внутри приложения: курируемая **Подборка WellPaper** (GitHub), а также онлайн-каталоги **MotionBGs** и **MoeWalls**.
  - Авто-импорт в 1 клик (`.mp4`, `.webm`, `.mkv`, `.mov` и авто-распаковка `.zip`) с автоматическим созданием превью.
  - Встроенная блокировка рекламных попапов и полная выгрузка браузера из ОЗУ после закрытия вкладки.
- **🕒 8 стилей живых часов поверх обоев**
  - Стили: `Minimal / Glass`, `ASCII / Terminal`, `Cyber / Split`, `Retro Digital`, `Flip / Card`, `Outline / Hollow`, `Bold / Poster`, `Analog / Minimal`.
  - Позиционирование по сетке 3×3 и ползункам X/Y, масштаб, прозрачность, glow, мягкая тень, стеклянная подложка, формат 12/24ч, дата и секунды, выбор своего цвета или режим **«Авто под ASCII»**.
- **⌨️ Продвинутый ASCII-движок и видеофильтры**
  - 4 встроенные интерактивные ASCII-сцены (*Butterfly*, *Eye*, *Sakura Volcano*, *Scorpion*) + конвертация любых видео в ASCII в реальном времени.
  - Выбор своих символов, контраст и плотность сетки, режим Duotone и выбор единого цвета через палитру/HEX.
  - Фильтры для видео: яркость, контраст, насыщенность, размытие (**Blur**), виньетка, скорость (`0.25x–2.0x`), отражение (**Flip X**) и режимы заполнения (**«Заполнить»** / **«Вместить»** / **«Растянуть»**).
- **🎛️ Личные профили и производительность**
  - Индивидуальные настройки часов, фильтров и ASCII для каждых обоев + кнопка применения стиля часов ко всем обоям.
  - Выбор акцентного цвета интерфейса, автопауза в полноэкранных играх (`TrySuspendAsync` / `Resume`), пауза при блокировке экрана (`Win+L`) и на батарее, низкое потребление памяти (**~170–200 МБ ОЗУ** в фоне, **~240 МБ** при открытой Мастерской).
  - Полностью бесплатно, без рекламы и привязки к Steam (Windows 10 / 11, x64).
- **🖼️ Классические сцены и Live Photo**
  - 15 лёгких встроенных HTML5/Canvas-сцен (*Aurora Particles, Cyber Matrix, Neon Waves, Starfield, Just Clock, Synthwave Sunset, Rainy Window, Fireflies, Ocean Bokeh, Geometric Mesh, Lava Lamp, Snowfall, Hexagon Pulse, Sakura Petals, Solar System*).
  - **Live Photo** для `.jpg`, `.jpeg`, `.png`, `.webp` с плавным 2.5D-параллаксом от курсора и атмосферными эффектами.
  - Избранное, поиск, автосмена по расписанию, Drag & Drop, работа в системном трее и автозапуск с Windows.

### 🛠️ Стек технологий

| Слой | Технологии |
| :--- | :--- |
| Язык и платформа | `C#`, `.NET 10` (`net10.0-windows`) |
| UI | `WPF` (тёмная тема в стиле Windows 11) |
| Рендеринг обоев | `Microsoft WebView2` |
| Системная интеграция | `WinAPI` (`Progman`, `WorkerW`, `IShellItemImageFactory`, `SHQueryUserNotificationState`, System Tray) |
| Установщик | `Inno Setup` |

### 🚀 Установка и сборка

- **Готовый установщик:** скачайте **[WellPaper_Setup_1.3.0.exe](https://github.com/wellyeahhh/WellPaper/releases/download/1.3.0/WellPaper_Setup_1.3.0.exe)** или перейдите на страницу **[Releases (latest)](https://github.com/wellyeahhh/WellPaper/releases/latest)**.
- **Сборка из исходников:**
  ```powershell
  dotnet build -c Release
  ```
- **Публикация автономной версии (`win-x64`):**
  ```powershell
  dotnet publish -c Release -r win-x64 --self-contained true -o .\Publish
  ```

### 🔗 Ссылки

- 🌐 Сайт: [wellyeahhh.github.io](https://wellyeahhh.github.io/)
- 📣 Telegram-канал: [@wellyeah_dev](https://t.me/wellyeah_dev)
- 📦 Релизы: [github.com/wellyeahhh/WellPaper/releases/latest](https://github.com/wellyeahhh/WellPaper/releases/latest)
- 🗂️ Каталог Мастерской: [github.com/wellyeahhh/WellPaper-Workshop](https://github.com/wellyeahhh/WellPaper-Workshop)

---

<div align="center">
  Made by <strong>wellyeah</strong>
</div>
