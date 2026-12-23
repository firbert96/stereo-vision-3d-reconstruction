"""Calibrate a horizontal stereo rig and reconstruct metric points."""

import math

import cv2
import numpy as np


MAX_PIXELS = 2_100_000
MIN_CALIBRATION_PAIRS = 10
MAX_CALIBRATION_PAIRS = 30
BLOCK_SIZE = 5
MAX_DISPARITY_WORK = 450_000_000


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


def disparity(reference, target, minimum, count, *, extend_search=False):
    width = reference.shape[1]
    left_pad = right_pad = 0
    if extend_search:
        # SGBM normally skips columns where only part of the disparity range
        # fits. Extend the search side, then retain only real correspondences.
        if minimum >= 0:
            left_pad = count
        else:
            right_pad = count
        reference = cv2.copyMakeBorder(reference, 0, 0, left_pad, right_pad, cv2.BORDER_REPLICATE)
        target = cv2.copyMakeBorder(target, 0, 0, left_pad, right_pad, cv2.BORDER_REPLICATE)
    matcher = cv2.StereoSGBM_create(
        minDisparity=minimum, numDisparities=count, blockSize=BLOCK_SIZE,
        P1=8 * BLOCK_SIZE**2, P2=32 * BLOCK_SIZE**2,
        uniquenessRatio=14 if extend_search else 10, speckleWindowSize=50, speckleRange=2,
        preFilterCap=63 if extend_search else 0, disp12MaxDiff=1,
        mode=cv2.STEREO_SGBM_MODE_SGBM_3WAY if extend_search else cv2.STEREO_SGBM_MODE_SGBM,
    )
    result = matcher.compute(reference, target)
    return result[:, left_pad:left_pad + width].astype(np.float32) / 16


def consistent_texture(left, right, forward):
    """Check local intensity differences after compensating for exposure offsets."""
    rows, columns = np.indices(forward.shape, dtype=np.float32)
    aligned = cv2.remap(right, columns - forward, rows, cv2.INTER_LINEAR)
    difference = left.astype(np.float32) - aligned
    residual = np.abs(difference - cv2.blur(difference, (7, 7)))
    return cv2.blur(residual, (3, 3)) <= 9


def disparity_search(scale, near, far, roi1, roi2):
    low, high = scale / far, scale / near
    overlap_limit = min(roi1[0] + roi1[2], roi2[0] + roi2[2]) - roi2[0] - BLOCK_SIZE
    if not np.isfinite(high) or low > overlap_limit or overlap_limit < 15:
        raise ValueError("The requested depths leave no usable disparity range in the rectified images. Increase the far depth.")
    minimum = max(0, math.floor(low) - 1)
    maximum = min(overlap_limit, math.ceil(min(high, overlap_limit)) + 1)
    count = ((maximum - minimum + 16) // 16) * 16
    count = min(count, ((overlap_limit + 1) // 16) * 16)
    # Shift the padded search toward smaller disparities if it would run past the overlap.
    minimum = min(minimum, overlap_limit - count + 1)
    return minimum, count


def half_resolution_roi(roi):
    x, y, width, height = roi
    # pyrDown centers each output pixel on an even input coordinate.
    left, top = (x + 1) // 2, (y + 1) // 2
    return left, top, (x + width + 1) // 2 - left, (y + height + 1) // 2 - top


def estimate_depth(left, right, calibration):
    """Estimate a working range from a bounded, bidirectional preview match."""
    if left.shape != right.shape:
        raise ValueError("The left and right images must have the same dimensions.")
    width, height = size = left.shape[1::-1]
    camera1, camera2, _, roi1, roi2 = rectify_geometry(calibration, size)
    scale = -camera2[3][0, 3]
    images = [rectify_image(cv2.cvtColor(image, cv2.COLOR_BGR2GRAY), camera, size)
              for image, camera in ((left, camera1), (right, camera2))]
    while max(width, height) > 800:
        images = [cv2.pyrDown(image) for image in images]
        height, width = images[0].shape
        scale /= 2
        roi1, roi2 = half_resolution_roi(roi1), half_resolution_roi(roi2)

    count = (width // 32) * 16
    if count < 16 or height < BLOCK_SIZE:
        raise ValueError("The images are too small for a depth estimate.")
    forward = disparity(*images, 0, count, extend_search=True)
    reverse = disparity(images[1], images[0], 1 - count, count, extend_search=True)
    y, x = np.ogrid[:height, :width]
    right_x = np.rint(x - forward).astype(np.int32)
    back = reverse[y, np.clip(right_x, 0, width - 1)]
    x1, y1, w1, h1 = roi1
    x2, y2, w2, h2 = roi2
    valid = ((x >= x1) & (x < x1 + w1) & (right_x >= x2) & (right_x < x2 + w2)
             & (y >= max(y1, y2)) & (y < min(y1 + h1, y2 + h2))
             & (forward >= 1) & (forward < count - 1) & (back >= 1 - count)
             & (np.abs(forward + back) <= 0.75))
    if np.count_nonzero(valid) < max(50, width * height * 0.02):
        raise ValueError("Too few consistent matches to estimate depth.")
    depths = scale / forward[valid].astype(np.float64)
    low, high = np.percentile(depths, [2, 98])
    near = max(1, math.floor(low * 0.9))
    far = max(near + 1, math.ceil(high * 1.1))
    counts, _ = np.histogram(depths, bins=32, range=(near, far))
    return {"near": near, "far": far, "counts": counts.tolist()}


def reconstruct(left, right, calibration, near, far):
    if left.shape != right.shape:
        raise ValueError("The left and right images must have the same dimensions.")
    if not (math.isfinite(near) and math.isfinite(far) and 0 < near < far):
        raise ValueError("Enter positive depths with far depth greater than near depth.")
    width, height = size = left.shape[1::-1]
    left_camera, right_camera, q, roi1, roi2 = rectify_geometry(calibration, size)
    scale = -right_camera[3][0, 3]
    minimum, count = disparity_search(scale, near, far, roi1, roi2)
    reduction = 1
    while width * height * count > MAX_DISPARITY_WORK:
        reduction *= 2
        width, height = (width + 1) // 2, (height + 1) // 2
        roi1, roi2 = half_resolution_roi(roi1), half_resolution_roi(roi2)
        minimum, count = disparity_search(scale / reduction, near, far, roi1, roi2)
    margin = BLOCK_SIZE // 2
    x1, y1, w1, h1 = roi1
    x2, y2, w2, h2 = roi2
    top = max(y1, y2) + margin
    bottom = min(y1 + h1, y2 + h2) - margin
    if top >= bottom or min(w1, w2) < BLOCK_SIZE:
        raise ValueError("The disparity search leaves no usable overlap in the rectified images. Increase the near depth.")

    left_rect = rectify_image(left, left_camera, size)
    right_rect = rectify_image(right, right_camera, size)
    if reduction > 1:
        # Q expects coordinates and disparities in full-resolution pixels.
        q = q @ np.diag([reduction, reduction, reduction, 1])
        for _ in range(reduction.bit_length() - 1):
            left_rect = cv2.pyrDown(left_rect)
            right_rect = cv2.pyrDown(right_rect)
    left_gray = cv2.cvtColor(left_rect, cv2.COLOR_BGR2GRAY)
    right_gray = cv2.cvtColor(right_rect, cv2.COLOR_BGR2GRAY)
    standard = disparity(left_gray, right_gray, minimum, count)
    forward = disparity(left_gray, right_gray, minimum, count, extend_search=True)
    reverse_min = -(minimum + count - 1)
    reverse = disparity(right_gray, left_gray, reverse_min, count, extend_search=True)
    y, x = np.ogrid[:height, :width]
    right_x = np.rint(x - forward).astype(np.int32)
    back = reverse[y, np.clip(right_x, 0, width - 1)]
    valid = ((x >= x1 + margin) & (x < x1 + w1 - margin) & (y >= top) & (y < bottom)
             & (right_x >= x2 + margin) & (right_x < x2 + w2 - margin)
             & (forward >= minimum) & (forward > 0) & (back >= reverse_min)
             & (np.abs(forward + back) <= 0.75))
    # Reject conflicting measurements without filling holes with synthetic depths.
    valid &= (standard < minimum) | (np.abs(standard - forward) <= 1)
    valid &= np.abs(forward - cv2.medianBlur(forward, 5)) < 0.75
    valid &= consistent_texture(left_gray, right_gray, forward)
    xyz = cv2.reprojectImageTo3D(forward, q)
    valid &= np.isfinite(xyz).all(axis=2) & (xyz[:, :, 2] >= near) & (xyz[:, :, 2] <= far)
    if not np.any(valid):
        raise ValueError("No reliable depth matches. Check the camera order, calibration, lighting, and depth range.")
    points = np.empty((np.count_nonzero(valid), 6), dtype="<f4")
    points[:, :3] = xyz[valid]
    points[:, 3:] = left_rect[valid, ::-1] / 255
    return points, points.shape[0] / (width * height)
