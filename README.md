# Ezwall Unity SDK (Android)

Thin Unity UPM wrapper around the official [Ezwall Android Offerwall SDK](https://github.com/ezwall-org/ezwall-android-sdk) (`1.0.0`, `minSdk 24+`).
Opens the hosted Ezwall offerwall (Offers, Surveys, and My account) fullscreen inside your Android game and delivers `OnOpened`, `OnClosed`, and `OnError` callbacks safely on the Unity main thread.

## Requirements

- Unity 2021.3 LTS or newer (Android Build Support)
- Android `minSdk 24` or higher
- [External Dependency Manager for Unity (EDM4U)](https://github.com/googlesamples/unity-jar-resolver) OR Custom Gradle Templates enabled in Unity Player Settings

## Installation (Unity Package Manager)

1. Open **Window -> Package Manager** in Unity.
2. Click **+** -> **Add package from git URL...**
3. Enter:

```text
https://github.com/ezwall-org/ezwall-unity-sdk.git
```

### Android dependency resolution

**Option 1 (Recommended, automatic via EDM4U):**
This package includes `Editor/EzwallDependencies.xml`. If EDM4U is installed in your Unity project, run **Assets -> External Dependency Manager -> Android Resolver -> Resolve**. It automatically adds JitPack and `com.github.ezwall-org:ezwall-android-sdk:1.0.0`.

**Option 2 (Manual Gradle, without EDM4U):**
Enable **Custom Main Gradle Template** and **Custom Gradle Settings Template** in **Project Settings -> Player -> Android -> Publishing Settings**, then add:

In `Assets/Plugins/Android/settingsTemplate.gradle` inside `dependencyResolutionManagement { repositories { ... } }`:

```groovy
maven { url 'https://jitpack.io' }
```

In `Assets/Plugins/Android/mainTemplate.gradle` inside `dependencies { ... }`:

```groovy
implementation 'com.github.ezwall-org:ezwall-android-sdk:1.0.0'
```

### Minification (R8 / ProGuard)

If you enable **Minify** in Unity Android Publishing Settings, keep the bridge classes in `proguard-user.txt`:

```proguard
-keep class gg.ezwall.unity.** { *; }
```

The underlying Android SDK already bundles its own consumer ProGuard rules.

## Quick launch (no extra game server session call)

```csharp
using UnityEngine;
using EzwallSdk;

public class RewardsMenu : MonoBehaviour, IEzwallListener
{
    private void Awake()
    {
        Ezwall.Configure(new EzwallConfig(
            baseUrl: "https://ezwall.org",
            collectGaid: true));
    }

    public void OnEarnGemsClicked(string playerId)
    {
        var options = new EzwallOptions(
            view: EzwallView.All,
            subId1: "shop");

        Ezwall.ShowOfferwall(
            placementId: "11111111-1111-4111-8111-111111111111",
            externalUserId: playerId,
            options: options,
            listener: this);
    }

    public void OnOpened()
    {
        Debug.Log("Offerwall opened");
    }

    public void OnClosed()
    {
        Debug.Log("Offerwall closed, refresh player currency from backend");
    }

    public void OnError(EzwallError error)
    {
        Debug.LogWarning("Offerwall error: " + error);
    }
}
```

Never embed a placement API key inside your Unity build. Quick launch uses the same trust model as Static URL B.

## Secure session launch (recommended for games with a backend)

Request a one-time `iframe_url` from your game server by calling `POST /api/v1/partner/sessions` (omit `embed_origin` for Android App placements), then pass that URL to Unity:

```csharp
Ezwall.Configure(new EzwallConfig("https://ezwall.org"));
Ezwall.ShowOfferwallWithSessionUrl(sessionUrlFromServer, this);
```

You can also subscribe to static events (`Ezwall.OnOpened`, `Ezwall.OnClosed`, `Ezwall.OnError`) instead of passing an `IEzwallListener`. All callbacks are dispatched onto the Unity main thread automatically.

## Rewarding players without a custom VPS

All rewards are delivered to your backend through signed GET postbacks configured in **Postbacks -> Offers** and **Postbacks -> Surveys**. If your game uses Firebase (Firestore) or PlayFab instead of a custom server, see [ezwall-postback-examples](https://github.com/ezwall-org/ezwall-postback-examples) for ready-to-deploy Cloud Functions and Azure Functions.

## Google Play Data Safety

When targeting Android 13+, the underlying Android SDK declares `com.google.android.gms.permission.AD_ID`. For child-directed or Families Policy games, set `collectGaid: false` in `EzwallConfig`. In **Google Play Console -> App content -> Data safety**, disclose:

- Data type: Device or other IDs (Advertising ID)
- Collected and shared: Yes (ephemeral session use, encrypted in transit over HTTPS)
- Purposes: Advertising or marketing; Fraud prevention, security and compliance
- Optional: Yes (users can opt out in Android settings, or disable via `collectGaid: false`)
