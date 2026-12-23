# Middlebury Piano

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **1300 mm** for near depth and **3600 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1410 × 960 images here.

## Automatic versus manual depth limits

The automatic range produced 4,476 more points. The manual range had slightly lower mean absolute error across each run’s evaluated points.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 1300–3600 | 1541–3137 |
| Image coverage | 70.582% | 70.912% |
| Reconstructed points | 955,392 | 959,868 |
| Points with ground truth | 925,684 | 929,989 |
| Reference coverage | 72.274% | 72.610% |
| Median absolute error (mm) | 4.353 | 4.376 |
| Mean absolute error (mm) | 27.230 | 27.765 |
| Root mean square error (mm) | 83.734 | 84.445 |
| 95th percentile absolute error (mm) | 194.128 | 198.178 |
| Mean absolute relative error | 1.130% | 1.151% |
| Within 5% of reference depth | 92.716% | 92.541% |

**Same-pixel check.** On the 922,527 pixels with ground truth and predictions from both runs, mean absolute error was 27.0038 mm with manual limits and 27.0036 mm with automatic limits. Most of the overall difference comes from which pixels each run reconstructed.

Both runs used the updated v2 matcher, the same bundled images and calibration, and the Middlebury reference method below. The automatic run used the preview estimator’s limits without edits. Ground truth was used only for scoring. To repeat the automatic run, choose **Use suggested range** in the depth step.

## Original versus updated matcher with manual limits

Both runs used the same half-size images, calibration, 1300–3600 mm limits and OpenCV 4.14.0. The original matcher searched only where the entire disparity range fit. The updated matcher also searches partial overlap at the borders, checks both image coordinates and rejects matches with conflicting disparities or inconsistent local texture.

| Metric | Before | After |
| --- | ---: | ---: |
| Image coverage | 65.55% | 70.58% |
| Reconstructed points | 887,319 | 955,392 |
| Points with ground truth | 861,399 | 925,684 |
| Reference coverage | 67.25% | 72.27% |
| Median absolute error (mm) | 6.61 | 4.35 |
| Mean absolute error (mm) | 33.81 | 27.23 |
| Root mean square error (mm) | 96.07 | 83.73 |
| 95th percentile absolute error (mm) | 229.31 | 194.13 |
| Mean absolute relative error | 1.38% | 1.13% |
| Within 5% of reference depth | 91.55% | 92.72% |

Image coverage uses the entire rectified image. Reference coverage uses the 1,280,806 pixels with valid ground truth. The error metrics above include each run's own set of comparable points.

**Same-pixel check.** Both runs returned depth at 796,403 pixels with ground truth. Mean absolute error fell from 24.19 to 22.96 mm, RMSE from 76.62 to 76.46 mm and 95th-percentile error from 144.08 to 142.08 mm.

These three Middlebury scenes were used to tune the matcher. Results on other scenes may differ.

For this v2 measurement, each rectified left pixel was mapped back to the nearest full-resolution left pixel, accounting for the half-size pixel centers and OpenCV rectification. Reference depth in millimeters was computed as `baseline × f / (d + doffs)` using raw pixel disparities from [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Piano-perfect/disp0.pfm) and full-resolution parameters from [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Piano-perfect/calib.txt). See the [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/).

Errors compare forward depth only where both depths were available. All such matches were included, even when the reference depth fell outside the selected range. Missing predictions reduce reference coverage. Nearest-pixel sampling can affect comparisons at object edges.

## Source and preparation

[Middlebury Stereo 2014, Piano (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Piano-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 178.089 mm.
