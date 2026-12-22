<div align="center">

<img src="https://github.com/user-attachments/assets/68c41b0f-2298-420b-b847-31165faaa502" alt="QazSmartVision.AI" width="480">

# Vehicle Recognition SDK — .NET MAUI sample

**Vehicle and license plate recognition for .NET MAUI, on Android and iOS.**<br>
Everything runs on the device, with no network connection.

![.NET MAUI 10](https://img.shields.io/badge/.NET%20MAUI-10-512BD4?logo=dotnet&logoColor=white)
![Android 7.0+](https://img.shields.io/badge/Android-7.0%2B%20(API%2024)-3DDC84?logo=android&logoColor=white)
![iOS 16+](https://img.shields.io/badge/iOS-16%2B-000000?logo=apple&logoColor=white)
![On-device](https://img.shields.io/badge/runs-100%25%20on--device-success)

[Sample app](#sample-app) · [.NET binding](#net-binding) · [Requirements](#requirements) · [Build and run](#build-and-run) · [Licenses](#licenses)

</div>

## Sample app

This repository contains the Vehicle Recognition SDK as a .NET binding (`Qsvalpr.Binding`, which wraps the Android AAR and the iOS XCFramework through a Swift bridge) and one sample app, **ALPR Demo** (`alpr_demo`). Use the live camera or choose a photo to detect vehicles and read license plates.

<p align="center">
  <a href="https://github.com/user-attachments/assets/62a6afdd-3490-4a59-b95b-03ffbf43e574"><img src="https://github.com/user-attachments/assets/62a6afdd-3490-4a59-b95b-03ffbf43e574" width="640" alt="Live Camera mode detecting vehicles and reading license plates in highway traffic"></a><br>
  <em>Recorded in the sample app’s Live Camera mode.</em>
</p>

<p align="center">
  <a href="https://github.com/user-attachments/assets/3ea1dfca-6fab-4c61-8358-170954630c66"><img src="https://github.com/user-attachments/assets/3ea1dfca-6fab-4c61-8358-170954630c66" width="24%" alt="ALPR Demo home screen with live camera and gallery options"></a>
  <a href="https://github.com/user-attachments/assets/7126ef1e-97a5-4157-a2dd-5fd7d959c130"><img src="https://github.com/user-attachments/assets/7126ef1e-97a5-4157-a2dd-5fd7d959c130" width="24%" alt="Gallery result showing three vehicles and plate 7497"></a>
  <a href="https://github.com/user-attachments/assets/639e7b2e-a6b6-441c-80f9-9356434dc7e5"><img src="https://github.com/user-attachments/assets/639e7b2e-a6b6-441c-80f9-9356434dc7e5" width="24%" alt="Vehicle and plate settings with confidence thresholds"></a>
  <a href="https://github.com/user-attachments/assets/bbc2896d-34e2-47ff-9ee7-43f50241f29e"><img src="https://github.com/user-attachments/assets/bbc2896d-34e2-47ff-9ee7-43f50241f29e" width="24%" alt="Quickstart guide with integration code"></a><br>
  <em>The sample app’s Home, Gallery, Settings, and Quickstart screens.</em>
</p>

```text
ALPR-Demo-MAUI/
├── Qsvalpr.Binding/   Vehicle Recognition SDK binding: Android AAR binding, iOS XCFramework, Swift bridge
└── alpr_demo/         ALPR Demo app for Android and iOS (uses Qsvalpr.Binding)
```

- **Live camera:** the back camera, in landscape on Android and iOS. Boxes and plate text are drawn over the preview.
- **Gallery:** pick a photo; the boxes and the results are shown.
- **Settings:** which vehicle and plate details to read, and the thresholds.
- **Quickstart:** the steps to add the binding and read a first result.

## .NET binding

`Qsvalpr.Binding` is the same Vehicle Recognition SDK as the native Android and iOS libraries, packaged for .NET MAUI. It uses the same models, the same licence and the same results. On Android it binds the AAR (`AI.Qazsmartvision.Alprsdk`); on iOS a small Swift bridge (`Bridge.swift`, built by `build-bridge.sh`) exposes the SDK to C#. For the options, thresholds, regions and results, see the [SDK README](https://github.com/QazSmartVision-AI/ALPR-SDK-Android-iOS#readme).

### Add the binding

Reference the binding project from your app:

```xml
<ItemGroup Condition="'$(TargetFramework)' == 'net10.0-android'">
  <ProjectReference Include="..\Qsvalpr.Binding\Qsvalpr.Binding.csproj" />
</ItemGroup>
```

On iOS, the binding's `Ios.targets` adds the SDK framework and builds the bridge into your app. Import it from the app project:

```xml
<Import Project="..\Qsvalpr.Binding\Ios.targets" Condition="'$(TargetFramework)' == 'net10.0-ios'" />
```

### Platform setup

- **Android:** minimum SDK 24 (Android 7.0). The app declares the camera permission and asks the user for it when the live camera starts.
- **iOS:** minimum deployment target 16.0. Add a camera and a photo-library usage description to `Info.plist`, and allow landscape orientations (the live camera turns the app to landscape while it runs).

### Use it

Create one engine, keep it, and reuse it. The sample's `AlprService` shows the calls on both platforms: on Android the `Alpr` object from the AAR, and on iOS the bridge's engine handle.

```csharp
await alpr.InitAsync();                           // checks the licence and loads the models

var result = await alpr.RecognizePhotoAsync(path); // a JPEG or PNG file

foreach (var vehicle in result.Vehicles)
    Console.WriteLine(string.Join(" · ", vehicle.Details()));
foreach (var plate in result.Plates)
    Console.WriteLine($"{plate.Text} {plate.Country ?? "-"} {plate.RecognitionScore:0%}");
```

The settings are a plain object, and they apply to every recognition:

```csharp
alpr.UpdateSettings(new AlprSettings
{
    Color = true,
    MakeModel = true,
    InVehicleOnly = true,
    Score = 0.5,
    MinRecognitionScore = 0.1,
});
```

### Live camera

`AlprCameraView` shows the back camera and reports each frame through `ResultReceived`. The frames are converted and read on the device; on Android the YUV planes go to the SDK, which converts them natively.

```xml
<controls:AlprCameraView ResultReceived="OnResult" ErrorReceived="OnError" />
```

Draw the boxes over the view with the same scale the preview uses (a centre crop). The sample's `LivePage` does this.

### Errors

- A licence that is missing, is for another application ID or bundle identifier, or has expired is reported with a message that says which.
- A photo that cannot be read, or an engine that was closed, is reported as an error from `RecognizePhotoAsync`.
- Camera failures are raised through `ErrorReceived`.

## Requirements

**Android**

- .NET 10 SDK with the `maui-android` workload
- Android SDK and an Android 7.0 (API 24) or later device. The emulator's camera shows a test scene, so test the live camera on a device.

**iOS**

- .NET 10 SDK with the `maui-ios` workload, and Xcode 16 or later on a Mac
- An iPhone or iPad with iOS 16 or later, and an Apple developer team for signing

## Build and run

1. Clone the repository.

2. Build the Android app:

   ```sh
   dotnet build alpr_demo/alpr_demo.csproj -f net10.0-android -p:QsvPlatform=android -t:Run
   ```

3. Build and run the iOS app on a connected iPhone. Set your own signing team in the iOS settings, then:

   ```sh
   dotnet build alpr_demo/alpr_demo.csproj -f net10.0-ios -p:QsvPlatform=ios -p:RuntimeIdentifier=ios-arm64 -t:Run
   ```

The SDK is built for ARM devices. The iOS build compiles the Swift bridge with `swiftc` during the build, so Xcode's command-line tools must be installed.

## Licenses

The SDK needs a license to run. Get a license for your app (below), then give it to the SDK as a string that starts with `QSVL1.`. On Android the license is for your app's application ID; on iOS it is for your app's bundle identifier. The sample app includes a development license for its identifiers (`ai.qazsmartvision.alpr.demo` on Android and `ai.qazsmartvision.alpr.demo.ios` on iOS), so it runs as soon as you build it. Set your own in `alpr_demo/Services/Licenses.cs`.

**Free 30-day trial (self-service).** Sign up at [lic.qazsmartvision.com](https://lic.qazsmartvision.com/) with your company name and work email. The sign-in code arrives by email. Then:

1. Choose **ALPR SDK**, and **Android** or **iOS**.
2. Enter your application ID or bundle identifier, for example `com.yourcompany.yourapp`. You can enter several, one per line or separated by commas, or a prefix ending in `.*` to cover every ID under it.
3. Click **Generate trial license**. The key appears in a dialog. Copy it, and it stays under **License history**. Download the `.txt` file if you prefer.

**Perpetual license (paid).** For a license with no expiry date, or for longer terms, email [info@qazsmartvision.com](mailto:info@qazsmartvision.com) with your company, the platforms you need, and your application IDs or bundle identifiers. Our team issues the license after payment.

## Support

Questions about the SDK, licenses or the samples: [info@qazsmartvision.com](mailto:info@qazsmartvision.com).
