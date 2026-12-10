# Stereo Vision-Based 3D Object Reconstruction

![Version](https://img.shields.io/badge/version-1.0.0-blue)
![Status](https://img.shields.io/badge/status-historical_archive-lightgrey)
![Research](https://img.shields.io/badge/research-computer_vision-blue)
![Framework](https://img.shields.io/badge/.NET_Framework-4.5.2-purple)
![Original Year](https://img.shields.io/badge/original_year-2018-orange)

## Overview

This repository contains the original implementation of my undergraduate thesis, completed in 2018 at Universitas Tarumanagara, Indonesia.

The research focuses on reconstructing three-dimensional objects from stereo images using classical computer vision techniques, including Harris Interest Point, Normalized Cross-Correlation (NCC), and Random Sample Consensus (RANSAC).

The original research consists of two desktop applications implementing automatic and semi-automatic approaches to 3D object reconstruction.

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

- `legacy/automatic/` — Original automatic reconstruction application.
- `legacy/semi-automatic/` — Original semi-automatic reconstruction application.
- `datasets/` — Research sample images and dataset documentation.
- `docs/` — Research background, methodology, experimental results, and known limitations.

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

In the automatic app, choose **Kamera Stereo** for live capture. Select **Tangkap Citra** to capture the pair, then **Segmentasi** to process it. To use files, choose **Buka Pasangan Citra** and select the left and right images. The picker starts in `datasets/sample/automatic`, populated from the repository's `datasets/samples/automatic` folder. After loading a pair, follow the enabled sections in order: Harris, NCC, RANSAC, and 3D reconstruction.

The semi-automatic app starts with the input choices. Choose **Sampel A–H** to load the sample images and fill in the point colors, baseline, dimensions, and thesis focal length. The E–H color mappings were inferred from the visible markers in the stereo pairs. For live capture, choose **Periksa dengan kamera**, then **Tangkap Citra** and **Segmentasi**. To use your own files, set `STEREO_IMAGE_FOLDER` before starting Visual Studio, place `kiria.jpg` and `kanana.jpg` in that folder, and choose **Citra dari folder**.

After loading a pair, confirm the colors and choose **Hitung Koordinat**. Verify the baseline and focal length, then choose **Hitung Koordinat 3D**. You can then open **Rekonstruksi 3D** or enter the original dimensions and choose **Hitung Kemiripan Ukuran**. Camera and custom images require their own color assignments, calibration, and dimensions.

The Visual Studio 2026 projects target .NET Framework 4.8. The restore script caches the 4.8 reference assemblies, Emgu CV 3.2.0.2682, OpenTK 1.1.1589.5942 and MathNet.Numerics 4.5.1 under the ignored `legacy/obj/compat` directory. Local debugging uses unsigned builds.

If Visual Studio still tries to start `WindowsFormsApplication7.exe` or `WindowsApplication18.exe`, close and reopen `legacy/StereoVision.sln`, select the startup project, then choose **Build > Rebuild Solution**. The rebuilt executables are `StereoVision.Automatic.exe` and `StereoVision.SemiAutomatic.exe`. If the build reports missing reference assemblies or dependencies, rerun the restore script and rebuild. See [known issues](docs/known-issues.md) for the remaining limitations.

## Project Roadmap

| Version | Description | Status |
|---|---|---|
| v1.0.0 | Original 2018 research implementation | Historical archive |
| v1.1.0 | Modern development environment compatibility | In progress |
| v2.0.0 | Modern computer vision and AI-based reconstruction | Planned |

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
