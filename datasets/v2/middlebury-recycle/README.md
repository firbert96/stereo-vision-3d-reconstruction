# Middlebury Recycle

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **1100 mm** for near depth and **2900 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1432 × 962 images here.

## Automatic versus manual depth limits

The v2 engine reconstructed the same pair twice with OpenCV 4.14.0. The manual run used the limits above, derived from the published disparity bounds with a margin. The automatic run used **Use suggested range** without edits. The preview estimator received only the images and calibration.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 1100–2900 | 1272–2693 |
| Image coverage | 68.588% | 68.848% |
| Reconstructed points | 944,858 | 948,444 |
| Points with ground truth | 933,123 | 936,582 |
| Reference coverage | 69.165% | 69.421% |
| Median absolute error (mm) | 3.746 | 3.756 |
| Mean absolute error (mm) | 11.264 | 11.370 |
| Root mean square error (mm) | 49.824 | 50.352 |
| 95th percentile absolute error (mm) | 28.232 | 28.512 |
| Mean absolute relative error | 0.554% | 0.559% |
| Within 5% of reference depth | 98.222% | 98.208% |

**Same-pixel check.** Both runs returned depth at 929,819 pixels with valid reference depth. On those pixels, mean absolute error was 11.2071 mm with manual limits and 11.2071 mm with automatic limits.

## How accuracy was measured

Image coverage uses the entire rectified image. Reference coverage uses the 1,349,128 pixels with valid ground truth. Each column's errors include all predictions with a valid reference, even when the reference falls outside the chosen depth limits.

Each rectified left pixel was mapped to the nearest full-resolution left pixel, accounting for rectification and half-size pixel centers. Reference depth was computed as `baseline × f / (d + doffs)` in millimeters using [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Recycle-perfect/disp0.pfm) and [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Recycle-perfect/calib.txt). Nearest-pixel sampling can affect comparisons at object boundaries. [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/)

## Source and preparation

[Middlebury Stereo 2014, Recycle (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Recycle-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 178.232 mm.
