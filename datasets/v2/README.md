# Try a stereo pair

Start with **synthetic-close**. Its three surfaces have known distances. Use **middlebury-adirondack** next to see how a real scene differs.

1. Choose **Image files** and load both images from one folder.
2. Select **Stereo calibration** and load the JSON from that same folder.
3. Enter the near and far limits below in millimeters, then run reconstruction.

| Folder | Left image | Right image | Calibration | Near | Far |
| --- | --- | --- | --- | ---: | ---: |
| synthetic-close | left.png | right.png | calibration.json | 500 | 1000 |
| synthetic-far | left.png | right.png | calibration.json | 1000 | 2000 |
| middlebury-adirondack | left-half.png | right-half.png | calibration-half.json | 1500 | 3500 |
| [Motorcycle](middlebury-motorcycle/README.md) | left.png | right.png | calibration.json | 1800 | 5800 |
| [Piano](middlebury-piano/README.md) | left.png | right.png | calibration.json | 1300 | 3600 |
| [Backpack](middlebury-backpack/README.md) | left.png | right.png | calibration.json | 1900 | 3800 |
| [Recycle](middlebury-recycle/README.md) | left.png | right.png | calibration.json | 1100 | 2900 |
| [Shelves](middlebury-shelves/README.md) | left.png | right.png | calibration.json | 2200 | 4700 |
| [Playroom](middlebury-playroom/README.md) | left.png | right.png | calibration.json | 2100 | 5100 |

The table lists manual limits in millimeters. Each linked Middlebury guide compares these limits with the automatic estimate using the scene’s reference depth map.

Near and far define the closest and farthest depths to keep, measured forward from the cameras. Estimate the front and back of your subject and allow a little extra space. For a subject spanning 60–90 cm, try 500–1000 mm. Changing these limits filters the scene. It cannot bring a distant subject closer.

The synthetic cases use textured planes, a 60 mm baseline and a 600 px focal length. The close scene has surfaces at 600, 750 and 900 mm. The far scene doubles those depths. These are generated test inputs for v2.

The Adirondack folder includes the original full-size images and calib.txt for reference. The adapted JSON matches only the 1440 × 994 half-size pair. The suggested range is a starting point for this scene.

## Practice creating a calibration

The **opencv-checkerboard** folder contains 13 paired views for the checkerboard workflow. Select all images in each side's folder, keeping matching numbers together. Use the board's measured square size for metric results. Keep this calibration separate from the reconstruction cases above.
