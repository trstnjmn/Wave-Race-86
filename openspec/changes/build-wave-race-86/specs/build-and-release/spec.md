# Spec Delta

## Purpose

Defines how the Unity project is created, verified headlessly, built for Linux and packaged as an AppImage, while keeping a clean platform boundary for later Windows and Android builds.

## ADDED Requirements

### Requirement: Unity project skeleton

The project SHALL be a Unity 6 (6000.3.31f1) URP 3D project with `com.unity.inputsystem`, `com.unity.cinemachine`, `com.unity.test-framework` and `com.unity.pipeline`, and all game files MUST live under `Assets/WaveRace86/`.

#### Scenario: Open project headlessly
- **WHEN** the Unity CLI opens the project in batch mode
- **THEN** no compile errors appear and the Pipeline package is loadable

### Requirement: Headless self-test

An editor entry point `WaveRace86SelfTest.Run` SHALL verify race rules, course validation, scoring and persistence round-trips without entering Play Mode.

#### Scenario: Run self-test
- **WHEN** `unity run . -- -nographics -executeMethod WaveRace86SelfTest.Run` is executed
- **THEN** the log reports 0 failures and the command exits 0

### Requirement: Linux build

The game SHALL build for `StandaloneLinux64` via `unity build` with an output under `Builds/`, and the build MUST include the Boot, Menu and Race scenes.

#### Scenario: Build Linux player
- **WHEN** the Linux build command is run
- **THEN** `Builds/WaveRace86/WaveRace86.x86_64` and its `_Data` folder exist

### Requirement: AppImage packaging

The Linux build SHALL be packaged as an AppImage containing an `AppRun` launcher, a `.desktop` file and an icon, produced by a script in `tools/`.

#### Scenario: Package AppImage
- **WHEN** `tools/build-appimage.sh` is run after the Linux build
- **THEN** `Builds/WaveRace86-x86_64.AppImage` exists and is executable

### Requirement: AppImage smoke test

The packaged AppImage MUST start and reach the title screen, with a clean log file as evidence.

#### Scenario: Launch AppImage
- **WHEN** the AppImage is launched with a timeout and its log is inspected
- **THEN** the log contains the title-screen readiness marker and no unhandled exceptions

### Requirement: Platform boundary

Gameplay code MUST NOT call platform-specific APIs; input and platform services SHALL sit behind `IInputSource` and `IPlatformServices` interfaces so Windows and Android/touch can be added without rewriting gameplay.

#### Scenario: Inspect gameplay code
- **WHEN** a later phase adds an Android touch input source
- **THEN** no file under `Assets/WaveRace86/Scripts/Race/` needs modification

### Requirement: Versioning and git hygiene

The build SHALL carry a semantic version string and integer version code, and generated Unity folders (`Library/`, `Temp/`, `Logs/`, `Builds/`) MUST stay out of git.

#### Scenario: Check tracked files
- **WHEN** `git status --short` is run after a build
- **THEN** no generated Unity folders or build artifacts appear in the output
