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

The original dependency assemblies are incomplete, and the applications contain environment-specific configurations. Successful compilation and execution on modern development environments are not currently guaranteed.

This release intentionally preserves the original algorithm implementations, including their known limitations.

## Project Roadmap

| Version | Description | Status |
|---|---|---|
| v1.0.0 | Original 2018 research implementation | Historical archive |
| v1.1.0 | Modern development environment compatibility | Planned |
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