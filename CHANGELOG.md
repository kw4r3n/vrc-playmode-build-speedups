# Changelog

## 1.1.3 — unreleased

- Harden NDMF reflection fallback, plugin discovery warning and timer state validation; skip blocker capture outside play mode; move dev checks to tools~/.
- Warn once per unverified exported NDMF plugin when skipping, without instantiating/configuring plugins or blocking every avatar globally.

## 1.1.2 — unreleased

- Keep AAO mesh-removal components; capture optimizer blockers before NDMF transforms them and cover more known plugins.
- Preserve timer state across Domain Reload and aggregate multiple avatars consistently.
- Include skip cleanup in the optimizing timing interval, avoid duplicate order constants, and report Finish failures explicitly.
- Document preview differences, shared preferences, install migration, SDK requirements and release validation.

## 1.1.1

- Skip NDMF Optimizing In Play Mode: no longer warns on every play-mode entry when NDMF is not installed or did not build the avatar
- README: install from the unitypackage; list which tools help with NDMF, VRCFury, or both

## 1.1.0

- Skip Optimizers In Play Mode: strips AAO Trace and Optimize, Avatar Compressor and fully hidden AAO Remove Mesh By BlendShape from play-mode builds, so avatars using them also get the NDMF optimizing-phase skip
- Log Play Mode Build Time: logs the play-mode entry time with a per-stage breakdown (off by default)
- Menus moved under Tools > Kw4r3n > VRC Play Mode Build Speedups

## 1.0.0

- Skip NDMF Optimizing In Play Mode
- Clear Root Animator Controller On Build
