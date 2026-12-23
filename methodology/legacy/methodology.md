# Research Methodology — Original Implementation (2018)

**Version:** `v1.0.0` · Historical research archive  
**Author:** Firbert Oktariko  
**Institution:** Universitas Tarumanagara, Indonesia  
**Original thesis:** *Rekonstruksi Objek 3D Menggunakan Stereo Vision dengan Metode Harris Interest Point dan RANSAC* (July 2018)

## 1. Scope and research objectives

The original research investigates passive, geometry-based 3D object reconstruction using two images captured by cameras with the same specifications. The objective is to recover corresponding image points, calculate their three-dimensional coordinates, and reconstruct a geometric representation of a physical object.

The research compares two approaches:

| Approach | Original application | Main methods |
| --- | --- | --- |
| Automatic segmentation | C# — `WindowsFormsApplication7` | Harris Interest Point, Normalized Cross-Correlation (NCC), Random Sample Consensus (RANSAC) |
| Semi-automatic segmentation | VB.NET — `WindowsApplication18` | Color detection using RGB and HSV as described in the thesis, centroid calculation, manual vertex assignment |

The scope is restricted to cubes and rectangular cuboids represented by eight vertices and twelve edges. The original research does not aim to reconstruct arbitrary surfaces, dense point clouds, or textured meshes.

## 2. System development methodology

Chapter III describes a System Development Life Cycle (SDLC) consisting of four stages:

1. **System planning:** identify the problem and define the objective of recovering 3D coordinates from two images of a stationary object.
2. **System analysis:** select the hardware, programming languages, image-processing libraries, camera calibration procedure, and reconstruction method.
3. **System design:** define the module hierarchy, state transition diagrams (STD), and user interfaces.
4. **System implementation:** implement image acquisition, segmentation and coordinate calculation, and 3D visualization.

The initial design used VB.NET. Chapter III records a later change to C# and the addition of semi-automatic color segmentation for comparison. Both implementations are retained in this historical release.

## 3. Experimental environment

| Component | Original specification |
| --- | --- |
| Cameras | Two Logitech C525 webcams |
| Camera mounting | Metal support platform |
| Processor | Intel Core i7-7700HQ, 2.80 GHz |
| Memory | 8 GB DDR4 |
| Graphics | NVIDIA GeForce GTX 1050, 2 GB |
| Storage | 1 TB hard disk |
| Operating system | Windows 10 Professional, 64-bit |
| IDE | Visual Studio 2015 Enterprise |
| Application framework | Windows Forms, .NET Framework 4.5.2 |
| Computer vision | Emgu CV 3.2.0 |
| Matrix operations | Math.NET Numerics 4.5.1 (C# application) |
| 3D visualization | OpenTK 1.1 |

The hardware and software versions above describe the original experiment, not a verified modern installation. See the [compatibility notice](../../README.md#compatibility-notice) for compatibility information.

## 4. Stereo image acquisition and camera calibration

### 4.1. Experimental setup

The original procedure uses two cameras with matching specifications, positioned parallel to each other at a known separation (baseline). The object is stationary and positioned in front of the midpoint of the baseline. Chapter I specifies sufficient lighting and a black background.

Both cameras capture different views of the same object. The left camera supplies the left image, and the right camera supplies the right image.

### 4.2. Focal length estimation

Autofocus is disabled, and the focus settings are adjusted manually. The original calibration procedure compares known physical line lengths with their measured lengths in pixels at known object distances. Chapter III describes using Microsoft Paint to inspect the pixel positions.

The focal length calculation follows the perspective camera relationship:

$$
f = \frac{Z\,l_{px}}{L_{mm}}
$$

where $Z$ is the known distance to the calibration target in millimeters, $l_{px}$ is the measured image line length in pixels, and $L_{mm}$ is its physical length in millimeters.

Appendix II records 96 measurements and a mean focal length of **1086.349 pixels**, rounded to **1086.35 pixels** in the experimental records. The baseline is measured independently for each setup. For example, the first automatic trial uses a baseline of 200 mm.

This is the original focal-length estimation procedure; it should not be interpreted as a full intrinsic and extrinsic stereo calibration or a lens-distortion correction pipeline.

## 5. Overall reconstruction workflow

```mermaid
flowchart TD
    A[Left and right camera images] --> B{Segmentation approach}
    B --> C[Automatic segmentation]
    B --> D[Semi-automatic segmentation]
    C --> E[Harris Interest Point]
    E --> F[Normalized Cross-Correlation]
    F --> G[RANSAC homography estimation]
    G --> H[Automatic vertex selection]
    D --> I[Color detection and thresholding]
    I --> J[Centroid calculation]
    J --> K[Manual color-to-vertex assignment]
    H --> L[Eight corresponding point pairs]
    K --> L
    L --> M[Disparity and depth calculation]
    M --> N[3D coordinates]
    N --> O[Cube or cuboid visualization]
    O --> P[Experimental evaluation]
```

The diagram summarizes the original design. It does not imply that either approach always produces eight valid correspondences or a successful reconstruction.

## 6. Automatic reconstruction (C#)

**Original solution:** `WindowsFormsApplication7.sln`  
**Core implementation:** `Segmentasi.cs`, `game.cs`

### 6.1. Image preprocessing and Harris Interest Point

The images are processed to obtain grayscale intensity information, spatial gradients, and locally aggregated gradient products. Harris Interest Point is used to identify potential corner locations.

The Harris response is expressed as:

$$
M = \begin{bmatrix} S_{xx} & S_{xy} \\ S_{xy} & S_{yy} \end{bmatrix}
$$

$$
R = \det(M) - \alpha\,\operatorname{trace}(M)^2
$$

Here, $S_{xx}$, $S_{xy}$ and $S_{yy}$ are locally aggregated products of the image gradients, and $\alpha$ is the Harris sensitivity parameter.

Thresholding and thinning/non-maximum suppression are used to select candidate keypoints in both images. Chapter IV lists Harris masking sizes of 3×3, 7×7, 9×9, and 15×15. Alpha, threshold, and mask size can be adjusted in the application.

### 6.2. Normalized Cross-Correlation (NCC)

NCC is used to compare intensity neighborhoods around candidate keypoints in the left and right images. Candidate pairs are evaluated using a normalized correlation score, and the implementation searches for the highest correlation.

The theoretical zero-mean NCC relationship is:

$$
r = \frac{\sum_i (a_i-\bar{a})(b_i-\bar{b})}{\sqrt{\sum_i(a_i-\bar{a})^2\sum_i(b_i-\bar{b})^2}}
$$

The theoretical score ranges from −1 to 1 when the denominator is nonzero. The thesis discusses a correlation threshold of 0.7 in its theoretical background, but this is not established as an enforced acceptance threshold in the archived program.

Chapter IV lists NCC masks of 9×9, 17×17, 19×19 and 21×21. The archived C# source additionally contains a 13×13 selection branch.

**Implementation distinction:** `Segmentasi.cs` subtracts whole-image intensity means from the image patches, rather than calculating separate local patch means. The equation above describes the theoretical method, not an assertion that the historical implementation computes standard local zero-mean NCC correctly.

### 6.3. Random Sample Consensus (RANSAC)

The corresponding points from NCC are filtered using RANSAC. The original theoretical framework includes Direct Linear Transform (DLT), Normalized Direct Linear Transform (NDLT), Singular Value Decomposition (SVD), and homography estimation.

The archived implementation follows a homography-based approach:

1. Sample four candidate correspondences.
2. Normalize the sampled image coordinates.
3. Construct the linear homography estimation problem.
4. Estimate the transformation using the matrix calculations implemented in the program.
5. Evaluate candidate correspondences against a distance threshold.
6. Retain a candidate inlier set and continue the iteration process.

The project uses an eigendecomposition-based calculation in its archived implementation. The maximum evaluation count and distance threshold are adjustable. This section describes the intended procedure; it does not certify the mathematical correctness of the existing code or its iteration bounds.

### 6.4. Automatic vertex selection

The surviving correspondences are examined to select the eight vertices required for cube or cuboid reconstruction. Chapter III describes a revised selection procedure based on two groups of vertical points and the largest and smallest coordinate values.

The source uses coordinate comparisons and selection heuristics to assign points to vertices A–H. Correct vertex assignment is essential to establish the correct twelve-edge connectivity.

### 6.5. Example historical trial

Appendix VIII, automatic trial 1:

| Parameter | Value |
| --- | --- |
| Object | Cuboid, 135 × 135 × 167 mm |
| Baseline | 200 mm |
| Focal length | 1086.35 px |
| Harris alpha | 0.09 |
| Harris threshold | 1000 |
| Harris mask | 3×3 |
| NCC mask | 9×9 |
| RANSAC maximum evaluations | 2000 |
| RANSAC distance threshold | 3000 |
| Reported vertices | 2 of 8 (25%) |
| Reported cube/cuboid reconstruction | Unsuccessful |

These values are taken from a documented experiment, not recommended defaults or newly measured results.

## 7. Semi-automatic reconstruction (VB.NET)

**Original solution:** `WindowsApplication18.sln`  
**Core implementation:** `Segmentasi.vb`, `Rekonstruksi_3d.vb`

### 7.1. Color-based segmentation

The semi-automatic approach identifies colored markers associated with object vertices. The original thesis describes RGB and HSV color models with predefined thresholds for eight colors:

- Red (`merah`)
- Orange (`jingga`)
- Yellow (`kuning`)
- Green (`hijau`)
- Blue (`biru`)
- Dark blue (`biru tua`)
- Purple (`ungu`)
- Pink (`merah muda`)

The two images are processed separately using color conditions to identify pixels associated with each marker.

**Implementation distinction:** the archived VB.NET source calls `System.Drawing.Color.GetHue()`, `GetSaturation()` and `GetBrightness()`. These saturation and lightness calculations are HSL-style rather than conventional HSV saturation and value. The terminology of the original thesis is retained, and the implementation is not silently corrected in this release.

### 7.2. Centroid calculation

For a detected color region containing $n$ pixels, the centroid is calculated from the average pixel coordinates:

$$
C_x = \frac{1}{n}\sum_{i=1}^{n} x_i, \qquad C_y = \frac{1}{n}\sum_{i=1}^{n} y_i
$$

This process is performed for the selected color regions in both views. A matching color identifies a candidate corresponding point pair. The historical code does not consistently guard against empty detected regions.

### 7.3. Manual vertex assignment

The operator manually associates colors with the geometric vertices A–H. The association can vary between experiments, depending on the physical marker arrangement. This manual operation distinguishes the semi-automatic approach from the automatic vertex selection in the C# application.

Appendix VIII, semi-automatic trial 1, records the following assignment:

| Vertex | Color |
| --- | --- |
| A | Pink |
| B | Dark blue |
| C | Red |
| D | Purple |
| E | Orange |
| F | Blue |
| G | Yellow |
| H | Green |

The trial used a 167 × 135 × 135 mm cuboid, a 150 mm baseline, and a focal length of 1086.35 px. It reported eight of eight vertices and a successful cube/cuboid reconstruction. This mapping is an example, not a universal color assignment.

## 8. Shared 3D coordinate reconstruction

### 8.1. Disparity and depth

For a corresponding pair of points, the original reconstruction model uses horizontal disparity:

$$
d = x_L - x_R
$$

$$
Z = \frac{Bf}{d}
$$

where $B$ is the baseline in millimeters, $f$ is focal length in pixels, $x_L$ and $x_R$ are the horizontal image coordinates, and $Z$ is estimated depth in millimeters.

### 8.2. Spatial coordinates

The original model calculates the remaining coordinates as:

$$
X = \frac{x_L Z}{f}, \qquad Y = \frac{y_L Z}{f}
$$

The archived applications round the calculated coordinates to three decimal places. The expressions reproduce the intended historical model; they do not include explicit principal-point offsets or distortion corrections. In particular, the C# source has a coordinate-assignment inconsistency before these calculations (see [known-issues.md](../../docs/known-issues.md)).

### 8.3. Geometric reconstruction and visualization

Chapter II defines a right-hand-rule coordinate convention and a fixed topology with eight labeled vertices and twelve connecting edges. The applications calculate coordinates, construct a cube/cuboid representation and display it using OpenTK. The automatic application provides a rotating visualization for visual inspection.

The original visualization uses a predefined cuboid topology rather than a general mesh reconstruction algorithm.

## 9. Experimental evaluation

### 9.1. Functional testing

Chapter IV describes black-box testing of the application modules:

| Module | Expected functionality |
| --- | --- |
| Camera | Capture left/right images and transfer them to the segmentation module |
| Segmentation and coordinate calculation | Process the images, adjust parameters, identify correspondences, calculate reconstructed coordinates |
| 3D reconstruction | Display the reconstructed geometric object for inspection |

### 9.2. Reconstruction testing

The original research evaluates both the number of correctly formed vertices and the visual formation of a cube or cuboid. The same images can be processed more than once with different algorithm parameters; the trial count should not be interpreted as the number of unique stereo image pairs.

The vertex success percentage for a trial is:

$$
S_{vertices}=\frac{\text{number of formed vertices}}{8}\times100\%
$$

The reported reconstruction success percentage is based on visual judgments of whether the resulting object resembles a cube or cuboid:

$$
S_{reconstruction}=\frac{\text{successful trials}}{\text{total trials}}\times100\%
$$

### 9.3. Original reported results

| Metric | Automatic | Semi-automatic |
| --- | ---: | ---: |
| Number of trials | 40 | 8 |
| Mean vertex success rate | 57.1875% | 100% |
| Cube/cuboid reconstruction success rate | 0% | 37.5% |
| Successful reconstruction trials | 0 | 3 |

Source: Chapter IV, Tables 1–2; Chapter V, conclusions; Appendix VIII. See [original-results.md](../../docs/original-results.md) for the result summary.

A complete set of eight vertices did not guarantee a valid geometric reconstruction. The original thesis identifies sensitivity to masking and threshold selection, correspondence assignment, focal length, baseline accuracy, and camera placement as contributing limitations.

The results are historical reported findings, not measurements reproduced for this repository release. The original visual evaluation is not equivalent to a modern metric such as 3D RMSE, reprojection error, or Chamfer distance.

## 10. Research integrity and version policy

Version `v1.0.0` preserves the historical algorithms, parameters, and reported findings. Known discrepancies between the theoretical methodology and archived implementation are documented, not corrected. Modern Visual Studio compilation and runtime behavior remain unverified.

- `v1.1.0`: planned compatibility restoration and baseline reproduction, with behavioral changes documented separately.
- `v2.0.0`: planned mathematical corrections, modern computer vision, AI-based extensions, and new comparative experiments.

No results for either planned version are claimed here.

## 11. Primary sources and traceability

The methodology is based on the original July 2018 thesis and archived program files. The source sections are identified below so the descriptions can be checked against the original work.

| Topic | Original thesis source |
| --- | --- |
| Research objectives and constraints | Chapter I — Pendahuluan |
| Mathematical and algorithmic background | Chapter II — Landasan Teoritik |
| SDLC, system architecture and software environment | Chapter III — Rancangan dan Pembuatan |
| Functional and reconstruction tests | Chapter IV — Pengujian |
| Findings and limitations | Chapter V — Kesimpulan dan Saran |
| Focal length measurements | Appendix II — Hasil Kalibrasi Kamera |
| Individual trial configurations and outputs | Appendix VIII — Hasil Pengujian |

Relevant archived source files: C# `Segmentasi.cs` and `game.cs`; VB.NET `Segmentasi.vb` and `Rekonstruksi_3d.vb`; corresponding Visual Studio project files.

For academic attribution, see the repository's `CITATION.cff` and the [original thesis record](https://repository.untar.ac.id/id/eprint/26649).
