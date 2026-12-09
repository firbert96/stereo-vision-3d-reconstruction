# Known Issues

This document describes known limitations identified during the review of the original 2018 implementation.

The issues are intentionally preserved in version 1.0.0 for historical and research reproducibility purposes.

## Environment and Compatibility

- The original projects target .NET Framework 4.5.2.
- The projects were developed using Visual Studio 2015.
- Several archived dependency assemblies are empty or missing.
- Some dependency references point to external directories from the original development environment.
- Camera indices and image file paths are hard-coded.
- Modern Visual Studio compatibility has not been verified.

## Automatic Reconstruction

- Potentially incorrect assignment of stereo correspondence coordinates.
- Global image means are used in the NCC implementation instead of individual patch means.
- Correlation scores may be reset before being stored.
- Invalid or stale correspondence coordinates may be reused.
- RANSAC sampling and geometric validation require further investigation.
- Homography estimation may be unsuitable for general non-planar stereo reconstruction.
- Reconstruction accuracy depends on manually configured parameters.

## Semi-Automatic Reconstruction

- Color segmentation depends heavily on threshold selection.
- The implemented color calculations differ from conventional HSV.
- Missing color detections may cause division-by-zero errors.
- The displayed coordinate table may not represent the calculated 3D coordinates correctly.
- Dimensional evaluation uses individual coordinate differences rather than general Euclidean distances.

## Shared Limitations

- Fixed eight-vertex reconstruction topology.
- Limited camera calibration and rectification handling.
- Limited error handling.
- Limited separation between user interface and algorithm implementation.
- No verified automated test suite.

## Resolution Strategy

Environment and dependency compatibility issues are planned for version 1.1.0.

Mathematical corrections, algorithm improvements, and architectural modernization are planned for version 2.0.0.

The impact of these issues on the original experimental results has not yet been experimentally verified.