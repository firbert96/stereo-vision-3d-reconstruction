# Middlebury Playroom

1. In **Image files**, select `left.png` and `right.png` for their respective views.
2. Under **Stereo calibration**, load `calibration.json` from this folder.
3. Enter **2100 mm** for near depth and **5100 mm** for far depth. Select **Reconstruct 3D**.

These starting limits apply to this scene. The JSON matches the 1400 × 954 images here.

## Automatic versus manual depth limits

The v2 engine reconstructed the same pair twice with OpenCV 4.14.0. The manual run used the limits above, derived from the published disparity bounds with a margin. The automatic run used **Use suggested range** without edits. The preview estimator received only the images and calibration.

| Metric | Manual | Automatic |
| --- | ---: | ---: |
| Near–far depth (mm) | 2100–5100 | 2285–4653 |
| Image coverage | 47.148% | 48.312% |
| Reconstructed points | 629,709 | 645,258 |
| Points with ground truth | 584,608 | 599,931 |
| Reference coverage | 46.899% | 48.128% |
| Median absolute error (mm) | 4.015 | 4.082 |
| Mean absolute error (mm) | 20.679 | 17.498 |
| Root mean square error (mm) | 102.588 | 73.599 |
| 95th percentile absolute error (mm) | 41.168 | 43.359 |
| Mean absolute relative error | 0.569% | 0.482% |
| Within 5% of reference depth | 97.831% | 98.110% |

**Same-pixel check.** Both runs returned depth at 572,877 pixels with valid reference depth. On those pixels, mean absolute error was 16.1395 mm with manual limits and 15.8723 mm with automatic limits.

## How accuracy was measured

Image coverage uses the entire rectified image. Reference coverage uses the 1,246,524 pixels with valid ground truth. Each column's errors include all predictions with a valid reference, even when the reference falls outside the chosen depth limits.

Each rectified left pixel was mapped to the nearest full-resolution left pixel, accounting for rectification and half-size pixel centers. Reference depth was computed as `baseline × f / (d + doffs)` in millimeters using [disp0.pfm](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Playroom-perfect/disp0.pfm) and [calib.txt](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Playroom-perfect/calib.txt). Nearest-pixel sampling can affect comparisons at object boundaries. [Middlebury depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/)

## Source and preparation

[Middlebury Stereo 2014, Playroom (perfect rectification)](https://vision.middlebury.edu/stereo/data/scenes2014/datasets/Playroom-perfect/) provides `im0.png`, `im1.png` and `calib.txt`. Both views were reduced to half size with OpenCV area interpolation. Focal lengths were halved and each principal coordinate was converted with `(c + 0.5) / 2 - 0.5`. The rectified pair uses zero distortion, identity rotation and a horizontal baseline of 342.789 mm.
