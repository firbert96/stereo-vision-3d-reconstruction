# Stereo Vision-Based 3D Object Reconstruction

Turn two photos of the same scene into a 3D point cloud. The v2.1 web app runs OpenCV in your browser. This repository also preserves the two Windows desktop apps from Firbert Oktariko’s 2018 undergraduate thesis at Universitas Tarumanagara.

## Try the web app

Open the [live app](https://stereo-reconstruction-v2.firbert96.workers.dev/) and choose **Try a sample**. The app loads a matching image pair and calibration. Continue through **Calibration** and **Depth range**, then select **Reconstruct 3D**. For more examples, see [datasets/v2](datasets/v2/README.md).

| Input | What to do | Result |
| --- | --- | --- |
| One phone camera | Capture left, slide the phone right without turning, and capture right. Select **Build 3D shape**. | Relative 3D shape |
| Two fixed cameras | Keep the cameras still, capture both views, and load their matching calibration. | Depth in millimeters |
| Image files | Choose left and right images at the same size, then load the calibration for that pair. | Depth in millimeters |

On mobile, **Auto camera** uses two rear lenses if the browser can open them together. Otherwise, it starts the one-camera flow. To inspect an existing ASCII PLY point cloud, select **Open 3D viewer**.

## Frequently asked questions

- **How should I take the photos?** Keep the scene still and well lit. Keep the subject visible in both views and include some background texture. The **Images** step shows where to hold the phone and what to retake.
- **What does calibration do?** It tells the app how the lenses and cameras are arranged so it can align the views and measure depth. Use the JSON from the same sample folder, or calibrate your own fixed camera rig.
- **Why are there gaps?** Reflective surfaces, blank areas, and objects visible in only one photo are hard to match. For calibrated stereo, check that the suggested depth range includes your subject.

The [web app guide](v2/README.md) covers local setup, calibration, tests, and deployment. See the [v2 methodology](methodology/v2/methodology.md) and [Middlebury benchmark](v2/MIDDLEBURY.md) for evaluation details.

## Original thesis and desktop apps

The thesis used Harris Interest Points, normalized cross-correlation, and RANSAC to reconstruct objects from stereo images. The [automatic C# app](legacy/automatic/) and [semi-automatic VB.NET app](legacy/semi-automatic/) preserve the original approaches. See the [thesis materials](docs/thesis), [methodology](methodology/legacy/methodology.md), and [reported results](docs/original-results.md).

### Compatibility notice

Version `v1.0.0` is the historical archive. Version `v1.1.0` adds development environment compatibility. Follow the [Windows setup instructions](https://github.com/firbert96/stereo-vision-3d-reconstruction/blob/af22dc9/README.md#run-the-110-working-tree-in-visual-studio-2026) to run the desktop apps.

See the [changelog](CHANGELOG.md) for releases and [known issues](docs/known-issues.md) for limitations. Use [CITATION.cff](CITATION.cff) to cite the thesis. Publication and redistribution rights are subject to review. Third-party dependencies follow their own licenses.
