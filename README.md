<div align="center">
  <img src="Assets/logo.png" alt="WellPaper Logo" width="112" />
  <h1>WellPaper 1.2.1</h1>
  <p>
    <strong>Современные живые обои для Windows 10 / 11 в стиле Fluent Design</strong><br />
    <em>Modern live wallpaper engine for Windows 10 / 11 with a Windows 11 Fluent Design UI</em>
  </p>
  <p>
    <a href="#-русский">Русский</a> ·
    <a href="#-english">English</a>
  </p>
  <p>
    <code>C#</code> · <code>.NET 10</code> · <code>WPF</code> · <code>WebView2</code> · <code>WinAPI</code>
  </p>
</div>

---

## 🇷🇺 Русский

**WellPaper** — лёгкое и производительное десктопное приложение для установки живых обоев на рабочий стол Windows (поверх слоя `Progman` / `WorkerW`, с сохранением кликабельности иконок рабочего стола).

### ✨ Основные возможности

- **🎬 Видео-обои 4K / 1080p** — воспроизведение `.mp4` и `.webm` без рамок в цикле, регулировка громкости, скорости (`0.25x–2.0x`) и режима заполнения (`cover`, `contain`, `fill`), автоматическая генерация превью через Windows Shell.
- **🎨 15 встроенных интерактивных сцен** — лёгкие HTML5/Canvas-обои с поддержкой паузы и лимита FPS (`30 / 60 FPS`): *Aurora Particles, Cyber Matrix, Neon Waves, Starfield, Just Clock, Synthwave Sunset, Rainy Window, Fireflies, Ocean Bokeh, Geometric Mesh, Lava Lamp, Snowfall, Hexagon Pulse, Sakura Petals, Solar System*.
- **🖼️ Режим Live Photo (оживление фото)** — добавление обычных картинок (`.jpg`, `.jpeg`, `.png`, `.webp`) с плавным 2.5D-параллаксом от движения курсора и наложением атмосферных эффектов (частицы, снег, дождь, тёплые искры).
- **🛒 Встроенная Мастерская (Workshop)** — каталог готовых онлайн-сцен с фильтрами по категориям, прогрессом загрузки и установкой в один клик.
- **🎮 Глубокий игровой режим и экономия ОЗУ** — автопауза в полноэкранных приложениях и играх с переводом WebView2 в спящий режим (`TrySuspendAsync` / `Resume`), пауза при блокировке экрана (`Win+L`) и при работе от батареи.
- **🎛️ Удобство и управление** — коррекция картинки на лету (яркость, контраст, насыщенность, размытие), избранное, поиск и фильтры, автосмена обоев по расписанию, Drag & Drop, работа в системном трее и автозапуск с Windows.

### 🛠️ Стек технологий

- **Язык и платформа:** C#, .NET 10 (`net10.0-windows`)
- **UI:** WPF (тёмная тема в стиле Windows 11)
- **Рендеринг обоев:** Microsoft WebView2
- **Системная интеграция:** WinAPI (`Progman`, `WorkerW`, `IShellItemImageFactory`, `SHQueryUserNotificationState`, System Tray)
- **Установщик:** Inno Setup

### 🚀 Установка и сборка

- **Готовый установщик:** скачайте `WellPaper_Setup_1.1.exe` со страницы **Releases**.
- **Сборка из исходников:**
  ```powershell
  dotnet build -c Release
  ```
- **Публикация автономной версии:**
  ```powershell
  dotnet publish -c Release -r win-x64 --self-contained true -o .\Publish
  ```

---

## 🇬🇧 English

**WellPaper** is a lightweight and responsive live wallpaper application for Windows 10 / 11 built with a dark Windows 11 Fluent Design interface. It attaches wallpapers behind desktop icons via `Progman` / `WorkerW` so desktop icons remain interactive.

### ✨ Key Features

- **🎬 4K / 1080p Video Wallpapers** — seamless looping `.mp4` and `.webm` playback with volume control, playback speed (`0.25x–2.0x`), fit modes (`cover`, `contain`, `fill`), and automatic thumbnail generation via Windows Shell.
- **🎨 15 Built-in Interactive Scenes** — lightweight HTML5/Canvas wallpapers with pause support and FPS limiter (`30 / 60 FPS`): *Aurora Particles, Cyber Matrix, Neon Waves, Starfield, Just Clock, Synthwave Sunset, Rainy Window, Fireflies, Ocean Bokeh, Geometric Mesh, Lava Lamp, Snowfall, Hexagon Pulse, Sakura Petals, Solar System*.
- **🖼️ Live Photo Mode** — bring static images (`.jpg`, `.jpeg`, `.png`, `.webp`) to life with smooth cursor-driven 2.5D parallax and atmospheric overlays (floating particles, snow, light rain, warm sparks).
- **🛒 Built-in Workshop** — browse categorized scenes with one-click download and installation directly into your library.
- **🎮 Deep Game Mode & RAM Savings** — automatically pauses and suspends WebView2 (`TrySuspendAsync` / `Resume`) during fullscreen apps/games, screen lock (`Win+L`), and battery power.
- **🎛️ Everyday Polish** — real-time CSS image adjustments (brightness, contrast, saturation, blur), favorites & search filters, scheduled wallpaper rotation, Drag & Drop import, system tray controls, and Windows startup support.

### 🛠️ Tech Stack

- **Language & Runtime:** C#, .NET 10 (`net10.0-windows`)
- **UI Framework:** WPF (Windows 11 dark Fluent styling)
- **Wallpaper Engine:** Microsoft WebView2
- **OS Integration:** WinAPI (`Progman`, `WorkerW`, `IShellItemImageFactory`, `SHQueryUserNotificationState`, System Tray)
- **Installer:** Inno Setup

### 🚀 Installation & Build

- **Installer:** Download `WellPaper_Setup_1.1.exe` from the **Releases** tab.
- **Build from source:**
  ```powershell
  dotnet build -c Release
  ```
- **Publish self-contained build:**
  ```powershell
  dotnet publish -c Release -r win-x64 --self-contained true -o .\Publish
  ```

---

<div align="center">
  Made by <strong>wellyeah</strong>
</div>
