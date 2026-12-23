# Middlebury Motorcycle

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **1800 mm** for near depth and **5800 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1482 × 1000 images here.

## Automatic versus manual depth limits

The automatic range produced 478 more points. The manual range had slightly lower mean absolute error across each run’s evaluated points.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 1800–5800 | 1953–5173 |
| Image coverage | 75.058% | 75.091% |
| Reconstructed points | 1,112,365 | 1,112,843 |
| Points with ground truth | 1,093,287 | 1,093,659 |
| Reference coverage | 75.931% | 75.957% |
| Median absolute error (mm) | 3.934 | 3.937 |
| Mean absolute error (mm) | 21.785 | 21.868 |
| Root mean square error (mm) | 119.459 | 119.774 |
| 95th percentile absolute error (mm) | 31.252 | 31.438 |
| Mean absolute relative error | 0.626% | 0.628% |
| Within 5% of reference depth | 97.895% | 97.876% |

**Same-pixel check.** On the 1,086,094 pixels with ground truth and predictions from both runs, mean absolute error was 20.8947 mm with manual limits and 20.8963 mm with automatic limits. Most of the overall difference comes from which pixels each run reconstructed.

Both runs used the updated v2 matcher, the same bundled images and calibration, and the Middlebury reference method below. The automatic run used the preview estimator’s limits without edits. Ground truth was used only for scoring. To repeat the automatic run, choose **Use suggested range** in the depth step.

## Original versus updated matcher with manual limits

Both runs used the same half-size images, calibration, 1800–5800 mm limits and OpenCV 4.14.0. The original matcher searched only where the entire disparity range fit. The updated matcher also searches partial overlap at the borders, checks both image coordinates and rejects matches with conflicting disparities or inconsistent local texture.

| Metric | Before | After |
| --- | ---: | ---: |
| Image coverage | 69.14% | 75.06% |
| Reconstructed points | 1,024,618 | 1,112,365 |
| Points with ground truth | 1,003,854 | 1,093,287 |
| Reference coverage | 69.72% | 75.93% |
| Median absolute error (mm) | 4.77 | 3.93 |
| Mean absolute error (mm) | 33.52 | 21.79 |
| Root mean square error (mm) | 167.41 | 119.46 |
| 95th percentile absolute error (mm) | 52.50 | 31.25 |
| Mean absolute relative error | 0.98% | 0.63% |
| Within 5% of reference depth | 96.88% | 97.89% |

Image coverage uses the entire rectified image. Reference coverage uses the 1,439,847 pixels with valid ground truth. The error metrics above include each run's own set of comparable points.

**Same-pixel check.** Both runs returned depth at 917,763 pixels with ground truth. Mean absolute error fell from 21.28 to 20.43 mm, RMSE from 116.30 to 116.08 mm and 95th-percentile error from 29.78 to 28.45 mm.

These three Middlebury scenes were used to tune the matcher. Results on other scenes may differ.

For this v2 measurement, each rectified left pixel was mapped back to the nearest full-resolution left pixel, accounting for the half-size pixel centers and OpenCV rectification. Reference depth in millimeters was computed as `baseline × f / (d + doffs)` using raw pixel disparities from [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Motorcycle-perfect/disp0.pfm) and full-resolution parameters from [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Motorcycle-perfect/calib.txt). See the [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/).

Errors compare forward depth only where both depths were available. All such matches were included, even when the reference depth fell outside the selected range. Missing predictions reduce reference coverage. Nearest-pixel sampling can affect comparisons at object edges.

## Source and preparation

[Middlebury Stereo 2014, Motorcycle (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Motorcycle-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 193.001 mm.
