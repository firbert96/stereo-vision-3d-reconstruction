"""Calibrate a horizontal stereo rig and reconstruct metric points."""

import math

import cv2
import numpy as np


MAX_PIXELS = 2_100_000
MIN_CALIBRATION_PAIRS = 10
MAX_CALIBRATION_PAIRS = 30
BLOCK_SIZE = 5


def decode_image(file):
    raw = file.read()
    if not raw:
        raise ValueError("An uploaded image is empty.")
    image = cv2.imdecode(np.frombuffer(raw, np.uint8), cv2.IMREAD_COLOR)
    if image is None:
        raise ValueError("An uploaded image could not be decoded. Use a JPEG or PNG.")
    if image.shape[0] * image.shape[1] > MAX_PIXELS:
        raise ValueError("Use images no larger than 2.1 megapixels.")
    return image


def calibrate(left_files, right_files, columns, rows, square_mm):
    if not MIN_CALIBRATION_PAIRS <= len(left_files) <= MAX_CALIBRATION_PAIRS or len(left_files) != len(right_files):
        raise ValueError("Provide 10 to 30 left images and the same number of right images.")
    if not (3 <= columns <= 20 and 3 <= rows <= 20 and columns != rows
            and math.isfinite(square_mm) and 0.1 <= square_mm <= 1000):
        raise ValueError("Use a rectangular checkerboard with 3 to 20 inner corners per side and a square size between 0.1 and 1,000 mm.")

    pattern = (columns, rows)
    grid = np.zeros((rows * columns, 3), dtype=np.float32)
    grid[:, :2] = np.mgrid[:columns, :rows].T.reshape(-1, 2) * square_mm
    object_points, left_points, right_points, skipped = [], [], [], []
    image_size = None
    for index, (left_file, right_file) in enumerate(zip(left_files, right_files), start=1):
        left, right = decode_image(left_file), decode_image(right_file)
        size = left.shape[1::-1]
        if right.shape != left.shape or (image_size is not None and size != image_size):
            raise ValueError(f"Calibration pair {index} has a different resolution. All images must match.")
        image_size = size
        left_found, left_corners = cv2.findChessboardCornersSB(cv2.cvtColor(left, cv2.COLOR_BGR2GRAY), pattern)
        right_found, right_corners = cv2.findChessboardCornersSB(cv2.cvtColor(right, cv2.COLOR_BGR2GRAY), pattern)
        if not left_found or not right_found:
            skipped.append(index)
            continue
        left_edge = left_corners[columns - 1, 0] - left_corners[0, 0]
        right_edge = right_corners[columns - 1, 0] - right_corners[0, 0]
        if left_edge @ right_edge < 0:
            right_corners = right_corners[::-1].copy()
        object_points.append(grid)
        left_points.append(left_corners)
        right_points.append(right_corners)

    if len(object_points) < MIN_CALIBRATION_PAIRS:
        raise ValueError(f"Detected the checkerboard in {len(object_points)} usable pairs. Need at least 10. Skipped pairs: {', '.join(map(str, skipped)) or 'none'}.")
    left_rms, k1, d1, *_ = cv2.calibrateCamera(object_points, left_points, image_size, None, None)
    right_rms, k2, d2, *_ = cv2.calibrateCamera(object_points, right_points, image_size, None, None)
    rms, k1, d1, k2, d2, rotation, translation, *_ = cv2.stereoCalibrate(
        object_points, left_points, right_points, k1, d1, k2, d2, image_size, flags=cv2.CALIB_FIX_INTRINSIC,
    )
    calibration = {
        "version": 1, "units": "mm", "image_size": image_size,
        "left_matrix": k1.tolist(), "left_distortion": d1.ravel().tolist(),
        "right_matrix": k2.tolist(), "right_distortion": d2.ravel().tolist(),
        "rotation": rotation.tolist(), "translation": translation.ravel().tolist(),
        "rms_px": {"left": left_rms, "right": right_rms, "stereo": rms},
        "accepted_pairs": len(object_points), "skipped_pairs": skipped,
    }
    rectify_geometry(calibration, image_size)
    return calibration


def rectify_geometry(calibration, image_size):
    if not isinstance(calibration, dict) or calibration.get("version") != 1 or calibration.get("units") != "mm":
        raise ValueError("Choose a version 1 stereo calibration JSON in millimeters.")
    if calibration.get("image_size") != list(image_size) and calibration.get("image_size") != image_size:
        raise ValueError("The stereo pair resolution does not match the saved calibration.")
    fields = {
        "left_matrix": {(3, 3)}, "right_matrix": {(3, 3)}, "rotation": {(3, 3)},
        "translation": {(3,)}, "left_distortion": {(n,) for n in (4, 5, 8, 12, 14)},
        "right_distortion": {(n,) for n in (4, 5, 8, 12, 14)},
    }
    matrices = {}
    for name, shapes in fields.items():
        try:
            values = np.asarray(calibration[name], dtype=np.float64)
        except (KeyError, TypeError, ValueError, OverflowError) as error:
            raise ValueError(f"Invalid calibration field: {name}.") from error
        if values.shape not in shapes or not np.isfinite(values).all():
            raise ValueError(f"Invalid calibration field: {name}.")
        matrices[name] = values
    k1, k2 = matrices["left_matrix"], matrices["right_matrix"]
    d1, d2 = matrices["left_distortion"], matrices["right_distortion"]
    rotation, translation = matrices["rotation"], matrices["translation"]
    if (any(k[0, 0] <= 0 or k[1, 1] <= 0 or not np.allclose(k[2], [0, 0, 1]) for k in (k1, k2))
            or not np.allclose(rotation @ rotation.T, np.eye(3), atol=1e-5)
            or not np.isclose(np.linalg.det(rotation), 1)
            or not 0.1 <= np.linalg.norm(translation) <= 100_000):
        raise ValueError("The calibration has invalid camera geometry.")
    r1, r2, p1, p2, q, roi1, roi2 = cv2.stereoRectify(
        k1, d1, k2, d2, image_size, rotation, translation, flags=cv2.CALIB_ZERO_DISPARITY, alpha=0,
    )
    if not np.isfinite(q).all() or p2[0, 3] >= 0 or abs(p2[1, 3]) > 1e-6 or not all((*roi1[2:], *roi2[2:])):
        raise ValueError("Calibration must describe a horizontal stereo rig with the left and right views in physical order.")
    return (k1, d1, r1, p1), (k2, d2, r2, p2), q, roi1, roi2


def rectify_image(image, camera, size):
    maps = cv2.initUndistortRectifyMap(*camera, size, cv2.CV_32FC1)
    return cv2.remap(image, *maps, interpolation=cv2.INTER_LINEAR)


def disparity(reference, target, minimum, count):
    matcher = cv2.StereoSGBM_create(
        minDisparity=minimum, numDisparities=count, blockSize=BLOCK_SIZE,
        P1=8 * BLOCK_SIZE**2, P2=32 * BLOCK_SIZE**2,
        uniquenessRatio=10, speckleWindowSize=50, speckleRange=2,
        disp12MaxDiff=1, mode=cv2.STEREO_SGBM_MODE_SGBM,
    )
    return matcher.compute(reference, target).astype(np.float32) / 16


def reconstruct(left, right, calibration, near, far):
    if left.shape != right.shape:
        raise ValueError("The left and right images must have the same dimensions.")
    if not (math.isfinite(near) and math.isfinite(far) and 0 < near < far):
        raise ValueError("Enter positive depths with far depth greater than near depth.")
    width, height = size = left.shape[1::-1]
    left_camera, right_camera, q, roi1, roi2 = rectify_geometry(calibration, size)
    scale = -right_camera[3][0, 3]
    low, high = scale / far, scale / near
    if not np.isfinite(high) or low >= width - BLOCK_SIZE:
        raise ValueError("The requested depth range is outside this stereo pair's disparity search.")
    minimum = max(0, math.floor(low) - 1)
    maximum = min(width - BLOCK_SIZE, math.ceil(min(high, width)) + 1)
    count = ((maximum - minimum + 16) // 16) * 16
    rx, ry, rw, rh = cv2.getValidDisparityROI(roi1, roi2, minimum, count, BLOCK_SIZE)
    if not rw or not rh or width * height * count > 450_000_000:
        raise ValueError("The disparity search is too large for these images. Narrow the depth range.")

    left_rect = rectify_image(left, left_camera, size)
    right_rect = rectify_image(right, right_camera, size)
    left_gray = cv2.cvtColor(left_rect, cv2.COLOR_BGR2GRAY)
    right_gray = cv2.cvtColor(right_rect, cv2.COLOR_BGR2GRAY)
    forward = disparity(left_gray, right_gray, minimum, count)
    reverse_min = -(minimum + count - 1)
    reverse = disparity(right_gray, left_gray, reverse_min, count)
    y, x = np.ogrid[:height, :width]
    right_x = np.rint(x - forward).astype(np.int32)
    back = reverse[y, np.clip(right_x, 0, width - 1)]
    x2, y2, w2, h2 = roi2
    valid = ((x >= rx) & (x < rx + rw) & (y >= ry) & (y < ry + rh)
             & (right_x >= x2) & (right_x < x2 + w2) & (y >= y2) & (y < y2 + h2)
             & (forward > 0) & (back >= reverse_min) & (np.abs(forward + back) <= 1))
    xyz = cv2.reprojectImageTo3D(forward, q)
    valid &= np.isfinite(xyz).all(axis=2) & (xyz[:, :, 2] >= near) & (xyz[:, :, 2] <= far)
    if not np.any(valid):
        raise ValueError("No reliable depth matches. Check the camera order, calibration, lighting, and depth range.")
    points = np.empty((np.count_nonzero(valid), 6), dtype="<f4")
    points[:, :3] = xyz[valid]
    points[:, 3:] = left_rect[valid, ::-1] / 255
    return points, points.shape[0] / (width * height)
