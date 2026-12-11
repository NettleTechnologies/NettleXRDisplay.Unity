# NettleXRDisplay.Unity

Nettle XR Display brings tracked stereoscopic rendering to Unity for **NettleBox** and **ILLUMETRY IO / NettleDesk** devices. It supports Unity 6 on Windows x64 with URP or HDRP and Direct3D 11 or Direct3D 12.

## Installation

1. Create a URP or HDRP project. Select **Windows x64** in **File → Build Profiles** and set the Player graphics API to **Direct3D11** or **Direct3D12**.
2. Open **Window → Package Manager → + → Install package from git URL** and enter:

   ```text
   https://github.com/NettleTechnologies/NettleXRDisplay.Unity.git
   ```

3. Install the SDK for your device from the table below. Restart Unity after installing the native provider for the first time.
4. Open **Window → Nettle XR Wizzard** to check the graphics API, XR loader, camera, shadow settings, and SDK installation. Use **Fix** to apply individual changes. In a new Windows project without an XR configuration, the package selects **Nettle XR Display** and enables **Initialize XR on Startup**.

## Dependencies

| Requirement | Installation |
|---|---|
| Unity XR Plug-in Management 4.6.0 | Installed automatically by Package Manager. |
| NettleBox | Install the [NettleBox Tracking SDK](https://github.com/NettleTechnologies/NettleBox-Tracking-SDK) from `https://github.com/NettleTechnologies/NettleBox-Tracking-SDK.git`. Repository access is required. |
| ILLUMETRY IO / NettleDesk | Install the [Antilatency SDK](https://developers.antilatency.com/) for Unity and Windows x64. The reference version is 4.6.2. Include Device Network, Alt Tracking, Alt Environment Selector, Stereo Glasses, and Illumetry Display. |

For DOTS projects, install the optional [Nettle XR Display for Entities bridge](Extras~/com.nettle.xr.display.entities) from `https://github.com/NettleTechnologies/NettleXRDisplay.Unity.git?path=/Extras~/com.nettle.xr.display.entities`.

## How it works

The native provider reads the tracked eye positions and computes an asymmetric projection for each eye relative to the display plane. Unity renders both views through its XR Display Subsystem, then the provider packs the frames for presentation on the device. For stereo rendering, the package adjusts the shared culling frustum that Unity also uses for cascaded shadows.

A camera tagged `MainCamera` starts in **Stereo**. Other cameras default to **Mono**. Change the mode in the **Nettle XR Camera** component or at runtime:

```csharp
using Nettle.XR;

NettleXRCamera.GetOrAdd(camera).Mode = NettleXRCamera.OutputMode.Mono;
```

Nettle XR uses `MainCamera` for device output by default. To place the virtual display or select another camera, add **GameObject → NettleXR → Nettle Display** and assign **Render Camera**. Keep **XR Rendering** enabled in both modes.

[Native provider source](https://github.com/NettleTechnologies/NettleXRDisplay)
