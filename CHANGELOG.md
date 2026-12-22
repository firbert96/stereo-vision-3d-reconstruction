# Changelog

## [Unreleased]

### Added

- Standalone v2.0 web app for selecting dataset image pairs or previewing and capturing two live cameras. Guided controls enable each step as its required inputs become valid.
- Browser-only reconstruction for already rectified pairs using manual camera geometry.
- Python/OpenCV checkerboard calibration, reusable calibration JSON, stereo rectification, and metric reconstruction with StereoSGBM.
- Interactive WebGL point-cloud viewer for reconstruction results and local ASCII PLY files.
- OpenCV checkerboard pairs and a Middlebury Adirondack stereo pair with adapted calibration for trying the v2 workflow.
- Guidance for choosing camera geometry, selecting checkerboard inputs, and loading a calibration.

### Changed

- Show the selected image resolutions and required calibration resolution when they differ.

Physical-camera accuracy remains unverified. Point-cloud and depth-map export from reconstruction are pending.

## [1.1.0] - 2026-12-11

### Added

- Shared Visual Studio 2026 solution, launch profile, and setup instructions for both Windows Forms apps.
- Stereo camera capture and built-in dataset presets in the semi-automatic app. The A–H presets replace the standalone metadata file and fill the vertex colors, baseline, and reference dimensions.
- Dataset image selection in the automatic app and step-by-step controls in both apps.

### Fixed

- Restored legacy dependencies and updated both apps to target .NET Framework 4.8 for x64 builds.
- Configured the automatic app to launch its x64 executable under the debugger and gave both executables descriptive names.
- Prevented the semi-automatic size comparison from overflowing on large edge lengths. Invalid disparities and nonpositive reference dimensions now stop the calculation with a message.

Reconstruction formulas and original experimental results are preserved. See [known issues](docs/known-issues.md) for verification limits, including live stereo camera capture.

## [1.0.0]

- Archived the original 2018 undergraduate thesis implementation, including the automatic C# and semi-automatic VB.NET apps and the reported research results.

[1.1.0]: https://github.com/firbert96/stereo-vision-3d-reconstruction/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/firbert96/stereo-vision-3d-reconstruction/tree/v1.0.0
