# NettleXRDisplay.Unity

Nettle XR Display добавляет в Unity стереорендер с трекингом глаз для **NettleBox** и **ILLUMETRY IO / NettleDesk**. Пакет предназначен для Unity 6 на Windows x64, поддерживает URP и HDRP и работает с Direct3D 11 и Direct3D 12.

## Установка

1. Создайте проект URP или HDRP и выберите **Windows x64** в **File → Build Profiles**. В настройках Player выберите **Direct3D11** или **Direct3D12**.
2. Откройте **Window → Package Manager → + → Install package from git URL** и вставьте URL:

   ```text
   https://github.com/NettleTechnologies/NettleXRDisplay.Unity.git
   ```

3. Установите SDK для панели по списку ниже. Перезапустите Unity после первой установки нативного провайдера.
4. Откройте **Window → Nettle XR Wizzard**. Окно проверяет графический API, загрузчик, камеру, настройки теней и наличие SDK. Кнопки **Fix** применяют исправления отдельно. В новом Windows-проекте без настроенного XR пакет сам включает **Nettle XR Display** и **Initialize XR on Startup**.

## Зависимости

| Что используется | Что установить |
|---|---|
| Unity XR Plug-in Management 4.6.0 | Package Manager устанавливает зависимость автоматически. |
| NettleBox | Установите [NettleBox Tracking SDK](https://github.com/NettleTechnologies/NettleBox-Tracking-SDK) через Git URL `https://github.com/NettleTechnologies/NettleBox-Tracking-SDK.git`. |
| ILLUMETRY IO / NettleDesk | Установите [Antilatency SDK](https://developers.antilatency.com/) для Unity и Windows x64. Референсная версия — 4.6.2. Нужны Device Network, Alt Tracking, Alt Environment Selector, Stereo Glasses и Illumetry Display. |

Установите SDK для тех панелей, которые использует проект. Для загрузки NettleBox Tracking SDK сейчас нужен доступ к его репозиторию. Для DOTS доступен [мост Nettle XR Display for Entities](Extras~/com.nettle.xr.display.entities), устанавливаемый по URL `https://github.com/NettleTechnologies/NettleXRDisplay.Unity.git?path=/Extras~/com.nettle.xr.display.entities`.

## Принцип работы

Нативный провайдер запрашивает положения глаз, рассчитывает две асимметричные проекции относительно плоскости панели и передаёт их Unity XR Display Subsystem. Unity рендерит сцены для обоих глаз, а провайдер упаковывает кадры для вывода на панель. Для стереокамер пакет автоматически корректирует общий объём отсечения, используемый в том числе для каскадных теней.

Камера с тегом `MainCamera` начинает в режиме **Stereo**. Остальные камеры по умолчанию получают **Mono**. Режим выбирается в компоненте **Nettle XR Camera** и меняется во время работы:

```csharp
using Nettle.XR;

NettleXRCamera.GetOrAdd(camera).Mode = NettleXRCamera.OutputMode.Mono;
```

По умолчанию панель использует `MainCamera`. Чтобы задать положение виртуальной панели или выбрать другую камеру вывода, добавьте **GameObject → NettleXR → Nettle Display** и укажите **Render Camera**. В обоих режимах оставьте **XR Rendering** включённым.

[Исходники нативного провайдера](https://github.com/NettleTechnologies/NettleXRDisplay)
