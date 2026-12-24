# Changelog

## [2.1.0] - 2026-12-24

### Added

- Browser-local OpenCV WebAssembly for calibrated stereo reconstruction, depth previews, and cancellable jobs.
- A built-in stereo sample with matching calibration and editable 500–1000 mm depth limits.
- Automatic dual-rear camera checks with a sequential capture fallback.
- Seven-scene Middlebury depth accuracy and coverage regression tests.

### Changed

- Improve reference coverage from 46.90% to 48.76% on Playroom and from 57.87% to 58.26% on Shelves while reducing mean absolute depth error.
- Tree shake and minify frontend assets, and load OpenCV and sample images on demand.
- Deploy the production build to Cloudflare Workers with a custom domain configuration.

### Fixed

- Show camera previews as streams start and release them on cancellation.
- Allow retries after an OpenCV startup failure and preserve edited depth limits.

Browser checkerboard calibration can fail on some inputs. Physical dual-rear camera capture remains unverified. See [known issues](docs/known-issues.md).

## [2.0.0] - 2026-12-23

### Added

- Standalone v2.0 web app for selecting dataset image pairs or previewing and capturing two live cameras. Guided controls enable each step as its required inputs become valid.
- Browser-only reconstruction for already rectified pairs using manual camera geometry.
- Python/OpenCV checkerboard calibration, reusable calibration JSON, stereo rectification, and metric reconstruction with StereoSGBM.
- Interactive WebGL point-cloud viewer for reconstruction results and local ASCII PLY files.
- OpenCV checkerboard pairs and a Middlebury Adirondack stereo pair with adapted calibration for trying the v2 workflow.
- A four-step wizard for images, calibration, depth range and 3D results. Back navigation preserves the selected pair, calibration and edited limits.
- Automatic depth suggestions from a calibrated stereo preview, a 32-bin histogram, editable limits and a warning below 20% valid depth coverage.
- Two synthetic depth cases and six additional Middlebury scenes with paired images, calibration JSON and [manual versus automatic depth comparisons](datasets/v2/README.md).
- Python regression tests and Playwright checks for calibration, depth estimates, manual overrides, low coverage and point-cloud framing.
- A [calibration and troubleshooting FAQ](README.md#frequently-asked-questions), [v2 methodology](methodology/v2/methodology.md) and stereo-camera favicon.

### Changed

- Show the selected image resolutions and required calibration resolution when they differ.
- Extend StereoSGBM matching into partially overlapping image borders and validate matches using reverse disparity, neighboring depths and local texture.
- Organize web samples under `datasets/v2/` and Windows Forms samples under `datasets/legacy/`. Update both desktop projects and runtime sample paths.
- Move the [2018 methodology](methodology/legacy/methodology.md) into its own directory alongside the v2 documentation.

### Fixed

- Keep the selected calibration filename visible after loading and the calibration picker available with live cameras.
- Reduce matching resolution when the disparity search exceeds the processing budget, preserving metric depth and reporting coverage at the matching resolution.
- Fit the point cloud to the visible canvas and recenter it on reset. Repeated reconstructions previously cropped the lower part of the view.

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

[2.0.0]: https://github.com/firbert96/stereo-vision-3d-reconstruction/compare/v1.1.0...v2.0.0
[1.1.0]: https://github.com/firbert96/stereo-vision-3d-reconstruction/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/firbert96/stereo-vision-3d-reconstruction/tree/v1.0.0
