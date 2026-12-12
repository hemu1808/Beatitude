# Beatitude

## Internal playtest

See the [playtest guide](Documentation/PLAYTEST.md) for the five chapters, UTC daily maze, save compatibility, device checks and development builds. In PowerShell, run `./Tools/validate-beatitude.ps1 -PortableOnly` for the checks that work without an Editor license.

Gyroscope tilt-to-roll maze game for iOS/Android (Unity 6000.6, URP, VContainer, MessagePipe, UniTask).

## First-time setup

1. Install **Unity 6000.6.10f1** via Unity Hub with the **Android Build Support** and **iOS Build Support** modules.
2. Install Git LFS (`git lfs install`), then clone.
3. Unity Hub → **Add → Add project from disk** → select this folder. The first import resolves packages (including git-URL packages, so git must be on PATH).
4. Open `Assets/_Project/Scenes/Main.unity` and press **Play** — select **Play** on the title screen and use WASD or the arrow keys to roll the pearl to the golden arch. Open **Controls** from the title or pause screen to choose an input method, calibrate tilt, adjust sensitivity and sound, or turn off haptics and camera shake. Select **Done** to save your preferences. Finishing a maze saves your progress before you choose **Next maze**. (To re-run or repair project setup at any time, use **Beatitude → Setup → Run Project Setup**.)

Headless alternative for step 4:

```
Unity -batchmode -projectPath . -executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.RunFromCommandLine -logFile -
```

## CI secrets (GitHub → Settings → Secrets → Actions)

| Secret | Used by |
|---|---|
| `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | all Unity jobs ([activation guide](https://game.ci/docs/github/activation)) |
| `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Android build |

## Tests

With the .NET 8 SDK, run `dotnet test .github/build/tests/Beatitude.Core.Tests.csproj -c Release` to exercise the portable maze, state, scoring and utility tests. The Unity Test Runner also includes a PlayMode journey through the production Main scene and a relaunch using an isolated save directory.

## Adding assets outside the editor

Unity creates `.meta` files automatically. If you add files under `Assets/` without opening Unity, run
`pwsh Tools/generate-meta-files.ps1 -ProjectRoot .` — CI rejects missing or orphaned `.meta` files.

## Docs

- [Documentation/ROADMAP.md](Documentation/ROADMAP.md) — master Monument Valley visual/UI/audio/engineering plan of action & TODO
- [Documentation/Architecture.md](Documentation/Architecture.md) — layers, dependency rules, phase decisions
- [codex.md](codex.md) — engineering dossier and validation/implementation ledger
