---
name: stereo-reconstruction-workflows
description: Update the legacy Windows Forms input and step-by-step workflows for stereo reconstruction, including removal of the standalone sample metadata file, semi-automatic stereo camera capture, and guided controls in both apps.
---

# Stereo reconstruction workflows

Read repository `AGENTS.md`, then build both projects from `legacy/StereoVision.sln` using Visual Studio 2026 in Debug | x64. Keep the existing reconstruction formulas, thresholds, vertex order, and research results. Limit changes to input, validation, and workflow controls.

## Semi-automatic sample presets

- Remove `datasets/samples/semi-automatic/info.txt` from the repository and the build output. Keep the bundled A–H preset values in the app so sample selection still fills the colors, dimensions, and baseline. Preserve the recorded A–D mappings and the image-derived E–H mappings. No `info.md` replacement is needed.
- Update the VB.NET preset loader, project copy rules, and README. Keep the external image folder workflow available for custom stereo pairs.

## Semi-automatic camera input

- Add **Periksa dengan kamera** alongside the sample selector. Use the automatic app's `Kamera.cs` and its in-memory handoff to `Segmentasi.cs` as a reference for preview, capture validation, cancellation, and disposal.
- Review the existing VB.NET `Kamera.vb` before wiring it up. Return the captured left and right images to the existing semi-automatic segmentation path. Require both frames to be present and have matching dimensions. Release the preview subscription and camera resources on close or cancel.
- Treat a live pair as a new input. Clear the previous sample's color assignments, calibration, dimensions, and results. Keep manual controls available for the real object's inputs.

## Guide both apps through each section

- Keep the input choice at the top. Start with only input selection available and indicate the next action in Indonesian. Enable each section only when the preceding step has produced usable output.
- Automatic app order follows the existing handlers for stereo input, Harris, NCC, and RANSAC. Check the current handler dependencies before deciding which controls to enable.
- Semi-automatic app order is stereo input, point colors and **Hitung Koordinat**, baseline and focal length and **Hitung Koordinat 3D**, then reconstruction and size comparison. Require valid reference dimensions for size comparison. A sample preset can fill the inputs automatically.
- Changing inputs or recalculating an earlier step invalidates dependent results and disables their controls until recalculation succeeds. Cancelled input selection should preserve the last valid state. Keep validation in handlers so a disabled control is never the only guard.

## Verify

- Rebuild both apps. Verify that a clean build omits info.txt, samples A–H still load their expected values, and the first enabled action is clear in each app.
- Exercise success, invalid input, and cancellation. Check switching samples and switching inputs after a completed calculation for stale state. Test camera preview and capture with two cameras when hardware is available. Report any checks that could not run and document discovered issues in `docs/known-issues.md`.
