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
  │ 2. Euler Tilt Extraction & Normalization       │
  │    roll  -> X in [-1, 1] via MaxTiltAngle      │
  │    pitch -> Y in [-1, 1] via MaxTiltAngle      │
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
  │ 5. Sensitivity Multiplier & Final Clamp        │
  │    Clamp(v * Sensitivity, [-1, 1])             │
  └────────────────────────────────────────────────┘
```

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
   - Caches `Quaternion.Inverse(_referenceAttitude)` for zero-overhead per-frame multiplication.
2. **Immediate Calibration (`CalibrateImmediate`)**
   - Captures a single reference quaternion immediately for instant re-centering or automated tests.
