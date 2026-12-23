# Middlebury Shelves

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **2200 mm** for near depth and **4700 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1476 × 1000 images here.

## Automatic versus manual depth limits

The v2 engine reconstructed the same pair twice with OpenCV 4.14.0. The manual run used the limits above, derived from the published disparity bounds with a margin. The automatic run used **Use suggested range** without edits. The preview estimator received only the images and calibration.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 2200–4700 | 2336–4112 |
| Image coverage | 58.489% | 59.083% |
| Reconstructed points | 863,303 | 872,067 |
| Points with ground truth | 761,207 | 769,052 |
| Reference coverage | 57.880% | 58.476% |
| Median absolute error (mm) | 5.184 | 5.243 |
| Mean absolute error (mm) | 28.838 | 29.755 |
| Root mean square error (mm) | 97.576 | 96.799 |
| 95th percentile absolute error (mm) | 146.993 | 164.828 |
| Mean absolute relative error | 0.848% | 0.872% |
| Within 5% of reference depth | 95.396% | 95.107% |

**Same-pixel check.** Both runs returned depth at 755,232 pixels with valid reference depth. On those pixels, mean absolute error was 27.3561 mm with manual limits and 27.2898 mm with automatic limits.

## How accuracy was measured

Image coverage uses the entire rectified image. Reference coverage uses the 1,315,156 pixels with valid ground truth. Each column's errors include all predictions with a valid reference, even when the reference falls outside the chosen depth limits.

Each rectified left pixel was mapped to the nearest full-resolution left pixel, accounting for rectification and half-size pixel centers. Reference depth was computed as `baseline × f / (d + doffs)` in millimeters using [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Shelves-perfect/disp0.pfm) and [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Shelves-perfect/calib.txt). Nearest-pixel sampling can affect comparisons at object boundaries. [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/)

## Source and preparation

[Middlebury Stereo 2014, Shelves (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Shelves-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 176.506 mm.
