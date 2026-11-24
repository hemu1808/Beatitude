# Beatitude

Gyroscope tilt-to-roll maze game for iOS/Android (Unity 6000.6, URP, VContainer, MessagePipe, UniTask).

## First-time setup

1. Install **Unity 6000.6.10f1** via Unity Hub with the **Android Build Support** and **iOS Build Support** modules.
2. Install Git LFS (`git lfs install`), then clone.
3. Unity Hub → **Add → Add project from disk** → select this folder. The first import resolves packages (including git-URL packages, so git must be on PATH).
4. Open `Assets/_Project/Scenes/Main.unity` and press **Play** — arrow keys/WASD tilt the orb in the editor. (To re-run or repair project setup at any time, use **Beatitude → Setup → Run Project Setup**.)

Headless alternative for step 4:

```
Unity -batchmode -projectPath . -executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.RunFromCommandLine -logFile -
```

## CI secrets (GitHub → Settings → Secrets → Actions)

| Secret | Used by |
|---|---|
| `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | all Unity jobs ([activation guide](https://game.ci/docs/github/activation)) |
| `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Android build |

## Adding assets outside the editor

Unity creates `.meta` files automatically. If you add files under `Assets/` without opening Unity, run
`pwsh Tools/generate-meta-files.ps1 -ProjectRoot .` — CI rejects missing or orphaned `.meta` files.

## Docs

- [Documentation/Architecture.md](Documentation/Architecture.md) — layers, dependency rules, phase decisions
- [codex.md](codex.md) — engineering dossier, roadmap and implementation ledger
