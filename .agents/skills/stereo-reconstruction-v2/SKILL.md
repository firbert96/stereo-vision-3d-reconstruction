---
name: stereo-reconstruction-v2
description: Design or implement this repository's v2 stereo reconstruction web app for Cloudflare, including dataset image pairs, two-camera capture, manual baseline and calibration, point-cloud export, and experimental validation.
---

# Stereo reconstruction v2.0

Use this design when working on the standalone v2.0 web app. The current app accepts dataset images and live captures, runs manual reconstruction in a browser Web Worker, and displays the result in a WebGL point-cloud viewer. The Flask service implements OpenCV stereo calibration, rectification, and StereoSGBM. Reconstruction export remains planned.

## Historical context and scope

- The C# legacy app uses Harris corners, normalized cross-correlation, RANSAC homography filtering, and automatic selection of eight cuboid vertices. A single homography is insufficient for general non-planar stereo matching.
- The VB.NET legacy app detects colored markers, computes centroids, and lets the operator assign colors to vertices. Both apps use horizontal disparity, a baseline, and an estimated focal length to build a cuboid wireframe.
- Keep both legacy applications, the archived datasets, the original results, and the original archive tag intact. See [original methodology](../../../methodology/legacy/methodology.md) and [2018 results](../../../docs/original-results.md). The review was static and the historical trials were not reproduced.

## Tools and code structure

- Put the responsive browser app in `v2/public/`. Use the assets-only Cloudflare Worker configuration in `v2/wrangler.jsonc`. Keep selected files and camera feeds browser-local during acquisition. Serve over HTTPS or localhost for camera access.
- Keep JavaScript for acquisition, the viewer, and the current browser-local matcher. The current matcher uses bidirectional 5×5 grayscale block matching with integer disparities on already rectified pairs. Use Python, OpenCV, and NumPy in the calibrated engine for checkerboard calibration, lens distortion correction, stereo rectification, StereoSGBM, and metric reprojection. Keep the frontend on Cloudflare. Use Flask for the API, served locally with the app or as a separate compute service for the Cloudflare frontend.
- Limit the first release to single-pair depth and point clouds. Meshes and learned stereo are future extensions.

## Minimal interface

- Use one responsive page for Stereo pair, Camera geometry, and the 3D point cloud. Give left and right previews equal visual weight and stack them on narrow screens. Use visible keyboard focus and concise feedback near controls.
- Present Dataset images and Live cameras as the input-source choices. Present Full stereo calibration and Manual camera values separately. Default to full calibration and label manual geometry as approximate.
- Explain that camera separation is the measured distance between the two optical centers, with 150 mm for 15 cm as an example. Explain that focal lengths and the principal point must use pixels at the rectified image resolution. Describe rectification as putting the same scene point on the same image row. Tell the operator to use full calibration when alignment or camera values are uncertain.

## Guided input rules

- Keep the next action disabled until its required inputs are usable. Show the first missing prerequisite beside the disabled button, and recalculate readiness on file selection, decoded images, camera changes, calibration changes, and form edits. Keep fields editable so users can correct their inputs.
- Enable Start preview only for two distinct camera devices. Enable Capture pair only when both previews produce frames at the same resolution. For dataset input, require two decoded images of matching size.
- Enable Calibrate rig only with 10 to 30 ordered checkerboard pairs, valid inner-corner counts for a rectangular board, and a measured square size. The OpenCV service verifies image size and corner detections. Enable StereoSGBM reconstruction only with a supported calibration JSON, a pair at the calibration resolution, and positive near and far depths in ascending order.
- Enable manual reconstruction only with a usable pair, finite camera values and a feasible depth range, and explicit confirmation of horizontal rectification and a shared principal point. Keep submit-time and server-side validation. Guard against duplicate submissions and cancel superseded results when the input pair or mode changes.

## Choose the stereo pair

1. **Dataset or local files.** Use separate browser file pickers for the left and right images. Decode both and require matching dimensions for a usable pair. The repository has historical samples under `datasets/samples/`. Their contents, pairing, orientation, and calibration suitability are pending user review. Do not ship them as web assets or infer pairs or a universal baseline from filenames or historical results.
2. **Live stereo cameras.** Request permission after the operator selects Find cameras. Enumerate browser camera devices and require two distinct selections. Show labeled previews, capture both frames in the same action, and offer both images as local downloads. Verify frame sizes and release streams after capture, on failure, and when leaving live mode. Use a stationary scene with ordinary webcams, since browser capture does not guarantee hardware synchronization.

## Choose the geometry

- **Full stereo calibration is the default.** Rigidly mount the cameras and capture a checkerboard in both images at varied poses. Select the paired file lists and enter the inner-corner dimensions and square size in millimeters. Require at least 10 usable same-size pairs. Estimate intrinsics and distortion for each camera, then estimate relative rotation and translation with fixed intrinsics. Report skipped pairs and reprojection RMS. Save versioned calibration JSON and reuse it with the same rig, resolution, and camera settings.
- **Manual reconstruction is available for already rectified pairs.** Enter baseline in millimeters and read `fx`, `fy`, `cx`, and `cy` from `P1[0,0]`, `P1[1,1]`, `P1[0,2]`, and `P1[1,2]` of the rectified left projection matrix at the input resolution. Use horizontal stereo rectification with a shared principal point, such as OpenCV `stereoRectify` with `CALIB_ZERO_DISPARITY`. Require finite values, positive focal lengths and baseline, and user confirmation of rectification. For positive disparity `d`, use `Z = fx * baseline / d`, `X = (u - cx) * Z / fx`, and `Y = (v - cy) * Z / fy`. A known forward depth `Z` and reliable disparity `d` give an approximate `fx = Z * d / baseline` under those assumptions. This estimate does not establish `fy`, the principal point, or lens distortion. Evaluate depth accuracy on independent targets.

## Sample point cloud

Open the local `outputs/cloud.ply` with **Open ASCII PLY** in the 3D viewer. This ASCII PLY 1.0 file contains eight colored cube vertices generated for viewer testing. Keep it local under the existing Git ignore rule and use a separate output directory for reconstruction runs. In-app reconstruction sends the result directly to the viewer.

## OpenCV reconstruction and evaluation

```mermaid
flowchart TD
    A[Choose left and right dataset images] --> C[Validate the stereo pair]
    B[Select and capture from two cameras] --> C
    D[Calibrate the rig with checkerboard pairs] --> E[Undistort and rectify the stereo pair]
    C --> F{Choose geometry}
    F -->|Saved calibration| E
    F -->|Manual baseline and intrinsics| G[Use already rectified pair]
    E --> H[SGBM disparity in both directions]
    G --> H
    H --> I[Reject invalid and inconsistent matches]
    I --> J[Convert disparity to metric XYZ]
    J --> K[Export depth, colored PLY, and run metadata]
    K --> L[Measure depth error and valid-pixel coverage]
```

- Require minimum and maximum depth in millimeters. Derive the disparity search interval from the chosen geometry. Convert fixed-point SGBM disparity to pixels and reject invalid matches, unavailable pixels, and left-right disagreement over 1 pixel. Reproject calibrated disparity with the rectification matrix `Q`. Filter nonfinite or out-of-range points. Expect gaps on occluded, reflective, or weakly textured surfaces.
- For the planned reconstruction export, write `cloud.ply` with left-image colors, `depth.npy` in millimeters with NaN for invalid pixels, and `run.json` with acquisition mode, input hashes, geometry mode, parameters, dependency versions, and valid-pixel coverage. Use +X right, +Y down, and +Z forward in the rectified left camera frame. Publish a new output directory only after all files are written. Report a clear failure for invalid geometry, mismatched sizes, infeasible disparity search, or zero valid points.
- Test using generated checkerboard observations and a seeded textured pair at known disparity. Verify units, depth, XYZ orientation, color, invalid borders, bad inputs, and file-versus-camera handoff with a simulated capture source. Verify real camera capture separately. Evaluate on a fresh target at measured distances and report median absolute depth error and valid-pixel coverage in a defined region. Keep the measurements with v2.0 rather than editing the original research record.

[OpenCV calibration and reprojection](https://docs.opencv.org/4.x/d9/d0c/group__calib3d.html) · [OpenCV StereoSGBM](https://docs.opencv.org/3.4/d2/d85/classcv_1_1StereoSGBM.html)
