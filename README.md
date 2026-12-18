> [!NOTE]
> **Unofficial iOS adaptation of Gallean.** This is a fork of the original [Gallean](https://github.com/GalleanDev/Gallean) that runs on the iPad, building on the [Android port](https://github.com/dmitrcher/Gallean/tree/feature/android-port) by dmitrcher. It is not made by the Gallean developers. To build it, see [iPad](#ipad).

<p align="center">
  <a href="https://gallean.org"><img src="https://gallean.org/logo.webp" alt="Gallean" width="160" /></a>
</p>

<p align="center">
  A cross-platform open source Disciples 2 remake.<br />
  <a href="https://gallean.org">Website</a> ·
  <a href="https://gallean.org/blog/remaking-disciples-2-gallean">Remaking Disciples 2</a> ·
  <a href="https://gallean.org/roadmap">Roadmap</a> ·
  <a href="https://github.com/GalleanDev/Gallean/releases/latest">Download</a>
</p>

Gallean is a full remake of Disciples II: Rise of the Elves and Gallean's Return, with every campaign and scenario, the original rules, hotseat multiplayer, and visuals rebuilt for 4K with dynamic lighting. It is localized into eight languages, which you can switch in the middle of a game.

<p align="center">
  <a href="https://gallean.org/media/brand/gallean-path-plan.webp"><img src="https://gallean.org/media/brand/gallean-path-plan-1920px.webp" alt="Overworld" width="49%" /></a>
  <a href="https://gallean.org/media/brand/gallean-battle-fog.webp"><img src="https://gallean.org/media/brand/gallean-battle-fog-1920px.webp" alt="Battle" width="49%" /></a>
  <br />
  <a href="https://gallean.org/media/brand/gallean-city.webp"><img src="https://gallean.org/media/brand/gallean-city-1920px.webp" alt="City" width="49%" /></a>
  <a href="https://gallean.org/media/brand/gallean-buildings.webp"><img src="https://gallean.org/media/brand/gallean-buildings-1920px.webp" alt="Buildings" width="49%" /></a>
</p>

## Localization

Gallean is fully localized into eight languages, which you can switch in the middle of a game. The game starts in your system language.

| | Language | Status |
| --- | --- | --- |
| 🇬🇧 | English | ✅ Supported |
| 🇨🇿 | Czech | ✅ Supported |
| 🇫🇷 | French | ✅ Supported |
| 🇩🇪 | German | ✅ Supported |
| 🇮🇹 | Italian | ✅ Supported |
| 🇵🇱 | Polish | ✅ Supported |
| 🇷🇺 | Russian | ✅ Supported |
| 🇪🇸 | Spanish | ✅ Supported |

## System requirements

- **Operating system:** Windows 10 or newer (x64), Linux (x64), macOS (64-bit Apple Silicon or Intel), Android 8.0 or newer (arm64, x64)
- **Processor:** Any 64-bit dual-core
- **Memory:** 4 GB RAM
- **Graphics:** 1 GB, DirectX 10 or OpenGL 3.0. Integrated graphics work.

## Save games

| Platform | Location |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Gallean\Saves` |
| Linux | `~/.local/share/Gallean/Saves` |
| macOS | `~/Library/Application Support/Gallean/Saves` |
| Android | `Android/data/org.gallean.client/files/Saves` |

## Building

You will need the .NET SDK 11. See [`global.json`](global.json).

```bash
dotnet build
```

Run the client for your platform:

```bash
dotnet run --project src/Gallean.Client.Windows
dotnet run --project src/Gallean.Client.Linux
dotnet run --project src/Gallean.Client.MacOS
```

### Android

The Android client lives in [`src/Gallean.Client.Android`](src/Gallean.Client.Android). It is not part of `Gallean.slnx`, so desktop builds do not need the Android workload. You will need the .NET Android workload and the Android SDK:

```bash
dotnet workload install android
dotnet publish src/Gallean.Client.Android -c Release -p:AndroidSdkDirectory=$ANDROID_HOME
```

The APK will be in `src/Gallean.Client.Android/bin/Release/net11.0-android/publish/`. It needs Android 8.0 or newer with OpenGL ES 3.0, and runs in landscape.

The game data ships inside the APK, but the asset pack does not. On first launch, tap **Open** on the asset pack screen to pick a `.galleanpack` file and import it, or copy it over USB:

```bash
adb push assets-v1.galleanpack /sdcard/Android/data/org.gallean.client/files/Assets/
```

Saves and logs are next to it, in `Android/data/org.gallean.client/files/`.

On a touch screen, tap to click, drag to scroll the map, pinch to zoom, and long-press where you would right-click to see details.

### iPad

The iPad client lives in [`src/Gallean.Client.iOS`](src/Gallean.Client.iOS). Like the Android one, it is not part of `Gallean.slnx`. You will need a Mac with Xcode 27.2, its iOS platform and the .NET iOS workload:

```bash
dotnet workload install ios
dotnet build src/Gallean.Client.iOS -r iossimulator-arm64
```

A device build needs your own signing. Put the bundle ID and the team into `src/Gallean.Client.iOS/Gallean.Client.iOS.csproj.user`, which Git ignores.

The game data ships inside the app, but the asset pack does not. On first launch, tap **Open** on the asset pack screen to pick a `.galleanpack` file, or copy it to `Gallean/Assets` in the Files app. Saves and logs are next to it.

## Tests

```bash
dotnet test
```

Screenshot tests are explicit and need the game assets:

```bash
dotnet test --filter TestCategory=Visual
```

## Publishing

Each client publishes as a Native AOT build for its own platform, so you need the [Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites) installed. On macOS, install Xcode or its Command Line Tools (`xcode-select --install`).

```bash
dotnet publish
```

The release will be in `dist/` at the root, for example `dist/Gallean-0.8.0-linux-x64.zip`.

## Assets

The game needs a `.galleanpack` with assets. [Packer](tools/Packer) can build one from your own copy of the original game and can enhance it with the 4K asset pipeline.

---

<sub>Gallean is an independent fan project, unaffiliated with Strategy First. Disciples is a trademark of its respective owners.</sub>
