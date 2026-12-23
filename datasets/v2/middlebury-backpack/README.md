# Middlebury Backpack

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **1900 mm** for near depth and **3800 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1470 × 1008 images here.

## Automatic versus manual depth limits

The automatic range produced 3,714 more points. The manual range had slightly lower mean absolute error across each run’s evaluated points.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 1900–3800 | 2101–3537 |
| Image coverage | 69.235% | 69.486% |
| Reconstructed points | 1,025,895 | 1,029,609 |
| Points with ground truth | 1,000,210 | 1,003,635 |
| Reference coverage | 69.509% | 69.747% |
| Median absolute error (mm) | 2.490 | 2.495 |
| Mean absolute error (mm) | 20.048 | 20.100 |
| Root mean square error (mm) | 74.743 | 74.742 |
| 95th percentile absolute error (mm) | 106.505 | 106.529 |
| Mean absolute relative error | 0.733% | 0.735% |
| Within 5% of reference depth | 95.955% | 95.945% |

**Same-pixel check.** On the 993,290 pixels with ground truth and predictions from both runs, mean absolute error was 19.6727 mm with manual limits and 19.6734 mm with automatic limits. Most of the overall difference comes from which pixels each run reconstructed.

Both runs used the updated v2 matcher, the same bundled images and calibration, and the Middlebury reference method below. The automatic run used the preview estimator’s limits without edits. Ground truth was used only for scoring. To repeat the automatic run, choose **Use suggested range** in the depth step.

## Original versus updated matcher with manual limits

Both runs used the same half-size images, calibration, 1900–3800 mm limits and OpenCV 4.14.0. The original matcher searched only where the entire disparity range fit. The updated matcher also searches partial overlap at the borders, checks both image coordinates and rejects matches with conflicting disparities or inconsistent local texture.

| Metric | Before | After |
| --- | ---: | ---: |
| Image coverage | 56.70% | 69.23% |
| Reconstructed points | 840,148 | 1,025,895 |
| Points with ground truth | 813,050 | 1,000,210 |
| Reference coverage | 56.50% | 69.51% |
| Median absolute error (mm) | 2.75 | 2.49 |
| Mean absolute error (mm) | 23.29 | 20.05 |
| Root mean square error (mm) | 80.83 | 74.74 |
| 95th percentile absolute error (mm) | 112.33 | 106.51 |
| Mean absolute relative error | 0.86% | 0.73% |
| Within 5% of reference depth | 95.81% | 95.95% |

Image coverage uses the entire rectified image. Reference coverage uses the 1,438,958 pixels with valid ground truth. The error metrics above include each run's own set of comparable points.

**Same-pixel check.** Both runs returned depth at 743,296 pixels with ground truth. Mean absolute error fell from 19.53 to 19.38 mm and RMSE from 71.69 to 71.67 mm. The 95th-percentile error rose from 98.86 to 99.20 mm and the share within 5% fell from 96.43% to 96.41%.

These three Middlebury scenes were used to tune the matcher. Results on other scenes may differ.

For this v2 measurement, each rectified left pixel was mapped back to the nearest full-resolution left pixel, accounting for the half-size pixel centers and OpenCV rectification. Reference depth in millimeters was computed as `baseline × f / (d + doffs)` using raw pixel disparities from [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Backpack-perfect/disp0.pfm) and full-resolution parameters from [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Backpack-perfect/calib.txt). See the [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/).

Errors compare forward depth only where both depths were available. All such matches were included, even when the reference depth fell outside the selected range. Missing predictions reduce reference coverage. Nearest-pixel sampling can affect comparisons at object edges.

## Source and preparation

[Middlebury Stereo 2014, Backpack (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Backpack-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 174.945 mm.
