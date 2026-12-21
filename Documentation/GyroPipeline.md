# Beatitude Gyro Input Pipeline

## Overview

The Gyro Input Pipeline (`Beatitude.Gameplay.Input`) provides a unified, device-agnostic motion input abstraction that translates hardware sensors (Gyroscope, Accelerometer) or fallback input controls (Touch Virtual Joystick, Keyboard) into a normalized, calibrated, smoothed `Vector2` tilt vector in the range `[-1, 1]`.

## Signal Processing Pipeline

```text
  Raw AttitudeSensor Quaternion
       │
       ▼
  ┌────────────────────────────────────────────────┐
  │ 1. Reference Calibration (GyroCalibrator)      │
  │    q_calibrated = Inverse(q_ref) * q_raw       │
  └──────────────────────┬─────────────────────────┘
                         │
                         ▼
  ┌────────────────────────────────────────────────┐
  │ 2. Screen normal n = q_calibrated * forward   │
  │    X = atan2(n.x, n.z) / MaxTiltAngle          │
  │    Y = atan2(-n.y, n.z) / MaxTiltAngle         │
  └──────────────────────┬─────────────────────────┘
                         │
                         ▼
  ┌────────────────────────────────────────────────┐
  │ 3. Low-Pass EMA Filter (SensorSmoothingFilter) │
  │    y[n] = α · x[n] + (1 - α) · y[n-1]          │
  └──────────────────────┬─────────────────────────┘
                         │
                         ▼
  ┌────────────────────────────────────────────────┐
  │ 4. Radial Dead Zone Remapping                  │
  │    |v| < deadZone -> (0,0)                     │
  │    else remap [deadZone, 1] -> [0, 1]          │
  └──────────────────────┬─────────────────────────┘
                         │
                         ▼
  ┌────────────────────────────────────────────────┐
  │ 5. Precision curve and sensitivity             │
  │    ClampMagnitude(curved * Sensitivity, 1)     │
  └────────────────────────────────────────────────┘
```

## Steering profiles

The Controls screen keeps separate touch and tilt choices. Gyroscope and gravity input share the tilt choice. The keyboard uses the original digital input path. Version 2 saves without these preferences use Classic.

| Profile | Response before sensitivity |
|---|---|
| Classic | Gyroscope uses the existing exponent of 1.35 by default. Touch and gravity stay linear. |
| Precision | Square the magnitude. Half travel produces a quarter of full steering. |
| Short reach | Divide the magnitude by 0.6, clamp to one and raise to 1.65. Full response takes 60% of the usable travel. |

The profiles operate on the input magnitude after tilt dead-zone removal or touch radius normalization. They preserve the direction. Sensitivity still scales the result and the final magnitude stays at or below one. The live tilt preview reads the same provider. Switching profiles leaves the stored neutral orientation intact.

## Provider Priority & Fallback Hierarchy

Managed by `InputRouter`:

| Priority | Provider                     | Hardware / API Source                           | Primary Use Case               |
|----------|------------------------------|-------------------------------------------------|--------------------------------|
| `100`    | `GyroscopeInputProvider`     | `UnityEngine.InputSystem.AttitudeSensor`        | Primary mobile experience      |
| `75`     | `AccelerometerInputProvider` | `GravitySensor` / `Accelerometer`               | Mobile devices lacking a gyro  |
| `50`     | `TouchJoystickInputProvider` | Touch screen / Mouse drag virtual thumbstick    | Accessibility & non-tilt mode  |
| `25`     | `KeyboardInputProvider`      | WASD / Arrow keys                               | Unity Editor & desktop testing |

## Calibration Flow

1. **Multi-Frame Sampling (`StartCalibration` -> `AddCalibrationSample` -> `FinishCalibration`)**
   - Collects `CalibrationFrameCount` (default 30) quaternion samples while the player holds the device in a comfortable neutral posture.
   - Averages the final 10 samples with antipodal hemisphere alignment (`Vector4.Dot(sum, qv) < 0` check) to avoid quaternion sign-flip artifacts.
   - Stores the conjugate of the normalized reference as its inverse. A changed reference resets smoothing on the next sample.
2. **Immediate Calibration (`CalibrateImmediate`)**
   - Captures a single valid reference quaternion immediately for recentering or automated tests.

The input system supplies display-oriented samples. Rotation about local Y steers horizontally and rotation about local X steers vertically. A twist about local Z leaves the screen normal unchanged. Validate the signs on both mobile platforms with the [device checklist](PLAYTEST.md#timing-and-controls).

In Controls, `TiltPreview` reads `CalibrationScreen.LiveTiltPreview` and displays the processed steering vector for gyro and accelerometer. Returning to center should show **Centered**. The preview converts positive vertical input to upward screen movement when drawing the dot.

Boot applies the saved smoothing factor to the live filter. Invalid attitude samples clear steering and filter history. Reentering gameplay resets the active provider. All four providers limit final magnitude to one. Touch steering starts only when a pointer presses the board and ends on release, cancellation, capture loss, focus loss or pause.
