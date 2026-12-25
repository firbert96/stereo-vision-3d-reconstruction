# Known Issues

This document describes known limitations identified during the review of the original 2018 implementation.

The issues are intentionally preserved in version 1.0.0 for historical and research reproducibility purposes.

## Environment and Compatibility

- The original projects target .NET Framework 4.5.2.
- The projects were developed using Visual Studio 2015.
- Several archived dependency assemblies are empty or missing.
- Some dependency references point to external directories from the original development environment.
- Camera indices and image file paths are hard-coded.
- The 1.1.0 restore script replaces reliance on empty dependency copies and external development paths. It supplies Microsoft's .NET Framework 4.8 reference assemblies (1.0.3) for the retargeted Visual Studio 2026 projects.
- Visual Studio's Folder View can list `StereoVision.sln` among its debug targets. Open the file through **File > Open > Project/Solution** to load the solution, then select an app or the **Both StereoVision Apps** launch profile.
- A stale zero-byte semi-automatic executable caused a Windows launch error. The renamed projects produce fresh executables. Both clean builds launched from the repository in the Debug x64 configuration.
- The archived ClickOnce key failed to load under Visual Studio 2026. The 1.1.0 projects disable manifest generation and signing for local execution. ClickOnce publishing requires separate signing setup.
- The automatic project's original `HelpSegmentasi.resx` was absent. Version 1.1.0 includes a short notice in the help window in place of the missing text.
- The semi-automatic app originally required `kiria.jpg` and `kanana.jpg` at an absolute path even for startup. Version 1.1.0 loads the pair copied from the repository dataset or from a folder set through `STEREO_IMAGE_FOLDER`.
- Both camera workflows currently use device index 1 for the left image and 0 for the right. The mapping depends on Windows device enumeration. The semi-automatic camera handoff was checked with images in memory. Live capture still requires a test with two cameras.
- Both solutions completed clean Debug builds with Visual Studio 2026 Community MSBuild and opened their main windows from a temporary local copy. Camera capture, 3D output, and numerical comparison with the historical implementation remain unverified. The builds still emit warnings about obsolete APIs and existing source constructs.

## Automatic Reconstruction

- Potentially incorrect assignment of stereo correspondence coordinates.
- Global image means are used in the NCC implementation instead of individual patch means.
- Correlation scores may be reset before being stored.
- Invalid or stale correspondence coordinates may be reused.
- RANSAC sampling and geometric validation require further investigation.
- Homography estimation may be unsuitable for general non-planar stereo reconstruction.
- Reconstruction accuracy depends on manually configured parameters.

## Semi-Automatic Reconstruction

- Color segmentation depends heavily on threshold selection.
- The implemented color calculations differ from conventional HSV.
- Missing color detections may cause division-by-zero errors.
- In the archived semi-automatic app, invalid 3D coordinates or zero reference dimensions can trigger an overflow in the size comparison. The compatibility version rejects those inputs and uses floating-point storage for the rounded measurements and percentages.
- The displayed coordinate table may not represent the calculated 3D coordinates correctly.
- Dimensional evaluation uses individual coordinate differences rather than general Euclidean distances.

## Shared Limitations

- Fixed eight-vertex reconstruction topology.
- Limited camera calibration and rectification handling.
- Limited error handling.
- Limited separation between user interface and algorithm implementation.
- No verified automated test suite.

## Resolution Strategy

Environment and dependency compatibility issues are planned for version 1.1.0.

Mathematical corrections, algorithm improvements, and architectural modernization are planned for version 2.0.0.

The impact of these issues on the original experimental results has not yet been experimentally verified.

## v2 Calibrated Reconstruction

- A canvas larger than its container could crop the lower part of the cloud after reconstruction. The viewer now constrains the canvas to its container and centers the projected points. Isolated outliers may lie outside the initial view.
- Automatic depth limits describe the dominant matches in a preview. Small subjects or surfaces with little texture can be missed. Adjust the limits manually if needed.

- The calibration picker previously cleared the selected filename after upload. It now retains a successfully loaded file.
- Nearer depth ranges can require larger disparity searches. The calibrated matcher now limits the search to usable image overlap and reduces the matching resolution when needed to stay within its processing budget. This can reduce point density and fine depth detail. Coverage describes the fraction of pixels with valid depth at the matching resolution.
- In the v2.1 development build, a request that failed structured cloning could leave an idle worker running. The client now releases the worker and its abort listener on submission or response deserialization failure.
- The v2.1 preview previously suggested manual limits when OpenCV failed to load. It now offers a retry and preserves edited limits. Manual limits cannot bypass an unavailable engine.
- Sparse-scene recovery may suppress small isolated objects. Newly recovered depths can have larger errors than retained depths. See the [v2.1 benchmark](../v2/MIDDLEBURY.md) for the measured tradeoff.
- Mobile preview previously kept videos hidden until both streams played. The v2.1 camera screen now shows the first stream immediately and defaults to sequential capture on touch devices. Moving a single camera requires a stationary scene and known geometry for metric depth. A fixed stereo rig calibration does not apply to arbitrary handheld positions.
- Dual rear cameras checks up to four pairs, then retries the preferred pair at a lower requested resolution. Browser camera IDs can refer to the same physical lens. Verify independent views by covering one lens at a time. Frames are sampled together without hardware synchronization. Use a stationary subject and calibrate the exact pair, order, orientation and resolution.
- The browser checkerboard detector can raise an OpenCV homography assertion. This reproduced with the previous and size-optimized WebAssembly builds. Reconstruction from saved calibration passed all seven Middlebury checks.
