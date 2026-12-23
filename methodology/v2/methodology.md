# Stereo reconstruction methodology for v2

The web app estimates the 3D positions of visible surfaces from one left and one right image. Each accepted match contributes a point with its color from the left image. The [2018 study](../legacy/methodology.md) describes the earlier eight-vertex cuboid experiments separately.

## Camera geometry

The calibrated workflow accepts a fixed horizontal stereo rig. For a new rig, OpenCV detects inner corners in 10–30 paired checkerboard views and uses the measured square size to set the physical scale. At least ten usable pairs are required. It estimates each camera’s intrinsics and lens distortion, then solves for relative rotation and translation with those intrinsics fixed.

The saved JSON includes the image dimensions, intrinsics, distortion, rotation and translation in millimeters. The [OpenCV engine](../../v2/stereo_engine.py) uses these values to rectify the views so corresponding points lie on the same row and both cameras share a principal point.

## Automatic depth limits

The engine reduces the rectified preview until its longest side is at most 800 pixels. Each halving also halves the focal length in pixels. StereoSGBM searches in both directions. The preview keeps positive disparities with consistent reverse matches inside the valid image regions.

The suggested near limit is 90% of the second depth percentile. The far limit is 110% of the 98th percentile. A 32-bin histogram shows the distribution inside these limits. Users can edit either value. If the preview has too few consistent matches, the app asks for manual limits.

## Matching and 3D coordinates

For a rectified pair with a shared principal point, disparity is `d = u_left − u_right`. Given baseline `B` in millimeters and horizontal focal length `fx` in pixels, forward depth is `Z = fx × B / d`. The chosen depth limits determine the disparity search interval. Nearer surfaces require larger disparities.

The calibrated engine compares a standard StereoSGBM pass with an extended search that allows partial overlap near image borders. It checks reverse matches, neighboring disparities and local texture. For expensive searches it reduces resolution and adjusts the reprojection matrix to preserve metric scale. OpenCV uses that matrix to recover 3D coordinates. The engine discards nonfinite points and depths outside the selected interval.

The [manual browser matcher](../../v2/public/stereo.js) assumes the input pair is already rectified. It compares 5 × 5 grayscale blocks in both directions. With pixel coordinates `(u, v)`, focal lengths `fx, fy` and principal point `(cx, cy)`, it calculates `X = (u − cx) × Z / fx` and `Y = (v − cy) × Z / fy`.

Coordinates use the rectified left camera as the origin, with X right, Y down and Z forward. The viewer centers and scales the cloud for display. Accuracy comparisons use the original metric coordinates.

## Evaluation

Image coverage is the fraction of matching-resolution pixels with accepted depth. The low-coverage warning appears below 20%. Reference coverage is the fraction of valid ground-truth pixels with an accepted prediction.

For the [Middlebury cases](../../datasets/v2/README.md), the evaluation maps each rectified pixel to the nearest original left-image pixel. The original cameras can have different horizontal principal points. Reference depth therefore uses `Z = B × f / (d + doffs)`, where `doffs = cx_right − cx_left` and all pixel values use the original resolution. [Middlebury calibration and depth conversion](https://vision.middlebury.edu/stereo/data/scenes2014/)

Depth errors use pixels with both a prediction and a valid reference. Median absolute error describes a typical error. Root mean square error gives larger errors more weight. The same-pixel comparison restricts both runs to their shared predictions so changes in coverage have less influence on the comparison. The [Motorcycle results](../../datasets/v2/middlebury-motorcycle/README.md) illustrate these measures.
