# Stereo Vision-Based 3D Object Reconstruction

[![Web app v2.0.0](https://img.shields.io/badge/web_app-v2.0.0-0c655d)](https://github.com/firbert96/stereo-vision-3d-reconstruction/tree/v2.0.0)
![Desktop](https://img.shields.io/badge/desktop-v1.1.0-blue)
![Research](https://img.shields.io/badge/research-computer_vision-blue)
![Archive](https://img.shields.io/badge/archive-v1.0.0-lightgrey)
![Original Year](https://img.shields.io/badge/original_year-2018-orange)

## Overview

This repository contains the original implementation of my undergraduate thesis, completed in 2018 at Universitas Tarumanagara, Indonesia.

The research focuses on reconstructing three-dimensional objects from stereo images using classical computer vision techniques, including Harris Interest Point, Normalized Cross-Correlation (NCC), and Random Sample Consensus (RANSAC).

The original research consists of two desktop applications implementing automatic and semi-automatic approaches to 3D object reconstruction.

The [v2 web app](v2/README.md) reconstructs a colored 3D point cloud from a stereo pair. The [Windows Forms setup guide](#run-the-110-working-tree-in-visual-studio-2026) covers the two legacy applications. See the [changelog](CHANGELOG.md) for release history.

## Try the v2 web app

Follow the [local setup instructions](v2/README.md#run-locally), then open [localhost:8000](http://localhost:8000). For a first run, use the files in [Motorcycle](datasets/v2/middlebury-motorcycle/README.md).

1. **Images** — Choose `left.png` and `right.png`. You can also capture a stationary scene with two live cameras.
2. **Calibration** — Load `calibration.json` from the same folder. The calibrated workflow sends images to the configured Flask/OpenCV service. Manual camera values use a browser worker for already rectified pairs.
3. **Depth range** — Review the histogram and accept or edit the suggested limits in millimeters. Select **Reconstruct 3D**.
4. **3D result** — Drag to rotate, scroll to zoom and select **Reset view** to recenter. If coverage falls below 20%, the app suggests checking the depth range and camera setup.

You can also select **Open 3D viewer** on the first screen to inspect a local ASCII PLY file.

### Measured v2 results

These runs used the bundled half-resolution pairs, their matching calibration files and automatically estimated depth limits. Coverage counts pixels with accepted depth. Mean absolute error (MAE) uses only reconstructed pixels with valid Middlebury ground truth. Each scene guide compares these results with manually chosen depth limits.

| Scene | Automatic range (mm) | Image coverage | Depth MAE (mm) |
| --- | ---: | ---: | ---: |
| [Motorcycle](datasets/v2/middlebury-motorcycle/README.md) | 1953–5173 | 75.09% | 21.87 |
| [Piano](datasets/v2/middlebury-piano/README.md) | 1541–3137 | 70.91% | 27.76 |
| [Backpack](datasets/v2/middlebury-backpack/README.md) | 2101–3537 | 69.49% | 20.10 |
| [Recycle](datasets/v2/middlebury-recycle/README.md) | 1272–2693 | 68.85% | 11.37 |
| [Shelves](datasets/v2/middlebury-shelves/README.md) | 2336–4112 | 59.08% | 29.76 |
| [Playroom](datasets/v2/middlebury-playroom/README.md) | 2285–4653 | 48.31% | 17.50 |

Motorcycle, Piano and Backpack were used to tune the matcher. Accuracy with physical cameras remains unverified. See the [evaluation methodology](methodology/v2/methodology.md#evaluation) and [Python and Playwright test instructions](v2/README.md#run-regression-tests).

## Frequently asked questions

### Why does v2 need two images?

The same object appears at slightly different horizontal positions in the left and right views. This shift is called disparity. Once the images are aligned, nearby points generally have greater disparity than distant ones. Use a stationary scene and keep the left and right files in camera order.

### Why do I need `calibration.json`?

The file describes each camera’s lens, image resolution and position relative to the other camera. The app uses it to correct lens distortion, align the views and convert pixel shifts into distances in millimeters. The file describes the camera setup. You can photograph different subjects with that setup.

### Where do I get the file, and when can I reuse it?

For a [sample case](datasets/v2/README.md), load the JSON from the same folder as the images. For your own cameras, open **No saved file?** in the calibration step and use 10–30 matching checkerboard pairs. Measure the square size in millimeters and download the resulting JSON. Reuse it while the mounting, resolution, crop, zoom and focus stay fixed. Matching image dimensions alone cannot confirm that a calibration fits your cameras.

### Can I reconstruct without a JSON file?

Choose **Manual values (advanced)** if the two images are already aligned horizontally and share a principal point. You need the camera separation in millimeters, both focal lengths in pixels and the principal point coordinates. If you only know the camera separation, use checkerboard calibration.

### What should I enter for near and far depth?

Start with the suggested range. Near and far are the closest and farthest distances to keep, measured forward from the cameras. For a subject spanning 60–90 cm, try 500–1000 mm. That range would exclude most of the Motorcycle scene, which is several meters away. Use the histogram to check which depths your limits include.

### Why are there holes or only a few points?

Choose **Adjust depth range** and check whether the histogram bars fall inside your limits. Try **Use suggested range**, then verify camera order and calibration. Reflections, blank walls and areas visible to only one camera can leave gaps even with a good calibration.

### Does higher coverage mean better accuracy?

Coverage measures the fraction of pixels that produced a depth. Accuracy measures how close those depths are to a known reference. The [Playroom comparison](datasets/v2/middlebury-playroom/README.md) reports both. A single pair can recover only surfaces visible from both camera positions.

## Original Thesis

**Indonesian Title**

Rekonstruksi Objek 3D Menggunakan Stereo Vision dengan Metode Harris Interest Point dan RANSAC

**English Title**

3D Object Reconstruction Using Stereo Vision with Harris Interest Point and RANSAC Methods

- Author: Firbert Oktariko
- University: Universitas Tarumanagara
- Faculty: Faculty of Information Technology
- Study Program: Informatics Engineering
- Year: 2018

## Research Objectives

- Reconstruct 3D object coordinates from stereo image pairs.
- Implement feature detection using Harris Interest Point.
- Identify corresponding image features using Normalized Cross-Correlation.
- Eliminate incorrect correspondences using RANSAC.
- Compare automatic and semi-automatic reconstruction approaches.
- Visualize reconstructed objects in a three-dimensional environment.

## Original Applications

### Automatic Reconstruction

Location: `legacy/automatic/`

The automatic reconstruction application uses:

- Harris Interest Point
- Normalized Cross-Correlation
- Random Sample Consensus
- Stereo disparity-based reconstruction
- OpenGL-based 3D visualization

Technology:

- C#
- Windows Forms
- .NET Framework 4.5.2
- Emgu CV
- MathNet.Numerics
- OpenTK

### Semi-Automatic Reconstruction

Location: `legacy/semi-automatic/`

The semi-automatic reconstruction application uses:

- Color-based segmentation
- Thresholding
- Centroid calculation
- Manual correspondence assignment
- Stereo disparity-based reconstruction
- OpenGL-based 3D visualization

Technology:

- Visual Basic .NET
- Windows Forms
- .NET Framework 4.5.2
- Emgu CV
- OpenTK

## Original Experimental Results

| Reconstruction method | Number of tests | Reported success rate |
|---|---:|---:|
| Automatic | 40 | 0% |
| Semi-automatic | 8 | 37.5% |

These results are reported in the original 2018 undergraduate thesis and have not yet been independently reproduced in the current environment.

## Repository Structure

- [v2/](v2/README.md) — Browser interface, Flask API, OpenCV engine and regression tests.
- `legacy/automatic/` — Original automatic reconstruction application.
- `legacy/semi-automatic/` — Original semi-automatic reconstruction application.
- `datasets/legacy/` — Automatic and semi-automatic Windows Forms samples.
- [datasets/v2/](datasets/v2/README.md) — Web app cases with matching files and suggested depth ranges.
- [Legacy methodology](methodology/legacy/methodology.md) — Original 2018 cuboid reconstruction.
- [v2 methodology](methodology/v2/methodology.md) — Stereo matching, depth estimation and accuracy evaluation.
- `docs/` — Research background, experimental results and known limitations.

## Compatibility Notice

Version 1.0.0 is a historical source-code archive.

The applications were originally developed using Visual Studio 2015 and .NET Framework 4.5.2.

### Run the 1.1.0 working tree in Visual Studio 2026

1. On x64 Windows, install Visual Studio 2026 with the **.NET desktop development** workload. You can import the repository's [installer configuration](legacy/.vsconfig) in Visual Studio Installer.
2. Open PowerShell in the repository root and run the dependency restore script. Wait for the message **Dependencies ready for the Visual Studio solutions**.

   ```powershell
   .\legacy\Restore-LegacyDependencies.ps1
   ```

3. In Visual Studio, choose **File > Open > Project/Solution** and open [legacy/StereoVision.sln](legacy/StereoVision.sln). Select **Debug | x64** in the toolbar.
4. In **Solution Explorer**, right-click **Automatic Reconstruction** (C#) or **Semi-Automatic Reconstruction** (VB.NET), then select **Set as Startup Project**.
5. Select **Build > Build Solution** to build both apps. Press **F5** to run the selected app. To switch apps, stop debugging and set the other startup project.

To launch both apps together, select **Both StereoVision Apps** in the debug dropdown and press **F5**. The shared profile is defined in [StereoVision.slnLaunch](legacy/StereoVision.slnLaunch).

#### Choose an input

In the automatic app, choose **Kamera Stereo** for live capture. Select **Tangkap Citra** to capture the pair, then **Segmentasi** to process it. To use files, choose **Buka Pasangan Citra** and select the left and right images. The picker starts in `datasets/legacy/automatic`, populated from the repository's `datasets/legacy/automatic` folder. After loading a pair, follow the enabled sections in order: Harris, NCC, RANSAC, and 3D reconstruction.

The semi-automatic app starts with the input choices. Choose **Sampel A–H** to load the sample images and fill in the point colors, baseline, dimensions, and thesis focal length. The E–H color mappings were inferred from the visible markers in the stereo pairs. For live capture, choose **Periksa dengan kamera**, then **Tangkap Citra** and **Segmentasi**. To use your own files, set `STEREO_IMAGE_FOLDER` before starting Visual Studio, place `kiria.jpg` and `kanana.jpg` in that folder, and choose **Citra dari folder**.

After loading a pair, confirm the colors and choose **Hitung Koordinat**. Verify the baseline and focal length, then choose **Hitung Koordinat 3D**. You can then open **Rekonstruksi 3D** or enter the original dimensions and choose **Hitung Kemiripan Ukuran**. Camera and custom images require their own color assignments, calibration, and dimensions.

The Visual Studio 2026 projects target .NET Framework 4.8. The restore script caches the 4.8 reference assemblies, Emgu CV 3.2.0.2682, OpenTK 1.1.1589.5942 and MathNet.Numerics 4.5.1 under the ignored `legacy/obj/compat` directory. Local debugging uses unsigned builds.

If Visual Studio still tries to start `WindowsFormsApplication7.exe` or `WindowsApplication18.exe`, close and reopen `legacy/StereoVision.sln`, select the startup project, then choose **Build > Rebuild Solution**. The rebuilt executables are `StereoVision.Automatic.exe` and `StereoVision.SemiAutomatic.exe`. If the build reports missing reference assemblies or dependencies, rerun the restore script and rebuild. See [known issues](docs/known-issues.md) for the remaining limitations.

## Release history

| Version | Description | Status |
|---|---|---|
| v1.0.0 | Original 2018 research implementation | Historical archive |
| v1.1.0 | Modern development environment compatibility | Released |
| [v2.0.0](CHANGELOG.md#200---2026-12-23) | Web-based stereo reconstruction with OpenCV | Released |

## Research Integrity

The original implementation and experimental results are preserved for historical and research purposes.

Future corrections, compatibility changes, algorithm improvements, and experimental results will be documented separately through version control.

## Author

Firbert Oktariko

Software Engineer and Computer Vision Research Enthusiast

- Website: https://firbert.my.id
- LinkedIn: https://www.linkedin.com/in/firbert-oktariko/

## Citation

If you reference this research, please cite the original 2018 undergraduate thesis. Citation metadata is provided in `CITATION.cff`.

## License

Publication and redistribution rights are subject to review. Third-party dependencies remain subject to their respective licenses.
