"""Synthetic regression checks for metric calibration and reconstruction."""

import io
import json
import unittest
from pathlib import Path
from unittest.mock import patch

import cv2
import numpy as np

from server import app
from stereo_engine import estimate_depth, reconstruct, rectify_geometry


def png(image, name):
    return io.BytesIO(cv2.imencode(".png", image)[1].tobytes()), name


class StereoEngineTest(unittest.TestCase):
    def test_depth_preview_uses_metric_scale_and_rejects_empty_matches(self):
        matrix = [[600, 0, 479.5], [0, 600, 159.5], [0, 0, 1]]
        calibration = {
            "version": 1, "units": "mm", "image_size": [960, 320],
            "left_matrix": matrix, "right_matrix": matrix,
            "left_distortion": [0] * 5, "right_distortion": [0] * 5,
            "rotation": np.eye(3).tolist(), "translation": [-60, 0, 0],
        }
        left = np.random.default_rng(37).integers(0, 256, (320, 960, 3), dtype=np.uint8)
        for shift in (24, 48):
            with self.subTest(shift=shift):
                expected = 600 * 60 / shift
                result = estimate_depth(left, np.roll(left, -shift, axis=1), calibration)
                self.assertAlmostEqual(result["near"], expected * 0.9, delta=15)
                self.assertAlmostEqual(result["far"], expected * 1.1, delta=15)
                self.assertEqual(len(result["counts"]), 32)
                self.assertGreater(sum(result["counts"]), 1000)
        blank = np.zeros_like(left)
        with self.assertRaisesRegex(ValueError, "Too few consistent"):
            estimate_depth(blank, blank, calibration)
        with self.assertRaisesRegex(ValueError, "same dimensions"):
            estimate_depth(left, left[:-1], calibration)

    def test_middlebury_calibration_and_depth_limits(self):
        root = Path(__file__).resolve().parents[1] / "datasets" / "v2"
        cases = [
            ("motorcycle", (1482, 1000), 1989.9555, 193.001, 1800, 5800),
            ("piano", (1410, 960), 1413.0855, 178.089, 1300, 3600),
            ("backpack", (1470, 1008), 3595.1235, 174.945, 1900, 3800),
        ]
        for scene, size, focal, baseline, near, far in cases:
            with self.subTest(scene=scene):
                folder = root / f"middlebury-{scene}"
                calibration = json.loads((folder / "calibration.json").read_text())
                self.assertAlmostEqual(calibration["left_matrix"][0][0], focal)
                self.assertAlmostEqual(calibration["translation"][0], -baseline)
                left, right, q, _, _ = rectify_geometry(calibration, size)
                # A disparity at either depth limit must reproject in millimeters.
                for depth in (near, far):
                    disparity = left[3][0, 0] * baseline / depth
                    point = q @ [size[0] / 2, size[1] / 2, disparity, 1]
                    self.assertAlmostEqual(point[2] / point[3], depth)
                self.assertEqual(left[3][0, 2], right[3][0, 2])

    def test_nearer_depth_range_falls_back_to_half_resolution_with_metric_depth(self):
        width, height, fx, baseline = 321, 193, 300, 120
        matrix = [[fx, 0, (width - 1) / 2], [0, fx, (height - 1) / 2], [0, 0, 1]]
        calibration = {
            "version": 1, "units": "mm", "image_size": [width, height],
            "left_matrix": matrix, "right_matrix": matrix,
            "left_distortion": [0] * 5, "right_distortion": [0] * 5,
            "rotation": np.eye(3).tolist(), "translation": [-baseline, 0, 0],
        }
        gray = np.random.default_rng(19).integers(20, 230, (height, width), dtype=np.uint8)
        left = cv2.cvtColor(gray, cv2.COLOR_GRAY2BGR)
        with patch("stereo_engine.MAX_DISPARITY_WORK", 2_200_000):
            far_points, far_coverage = reconstruct(left, np.roll(left, -24, axis=1), calibration, 1000, 2000)
            near_points, near_coverage = reconstruct(left, np.roll(left, -48, axis=1), calibration, 500, 1000)

        self.assertAlmostEqual(far_coverage, len(far_points) / (width * height))
        self.assertAlmostEqual(near_coverage, len(near_points) / (161 * 97))
        self.assertGreater(near_coverage, 0.5)
        self.assertAlmostEqual(float(np.median(far_points[:, 2])), 1500, delta=2)
        self.assertAlmostEqual(float(np.median(near_points[:, 2])), 750, delta=2)

    def test_rectified_shift_reconstructs_metric_depth_and_left_color(self):
        width, height, fx, baseline, shift = 320, 192, 240, 50, 24
        matrix = [[fx, 0, (width - 1) / 2], [0, fx, (height - 1) / 2], [0, 0, 1]]
        calibration = {
            "version": 1, "units": "mm", "image_size": [width, height],
            "left_matrix": matrix, "right_matrix": matrix,
            "left_distortion": [0] * 5, "right_distortion": [0] * 5,
            "rotation": np.eye(3).tolist(), "translation": [-baseline, 0, 0],
        }
        gray = np.random.default_rng(19).integers(20, 230, (height, width), dtype=np.uint8)
        left = np.stack((np.zeros_like(gray), gray, np.full_like(gray, 255)), axis=2)
        right = np.roll(left, -shift, axis=1)
        with app.test_client() as client:
            response = client.post("/api/reconstruct", data={
                "left": png(left, "left.png"), "right": png(right, "right.png"),
                "calibration": json.dumps(calibration), "near": "350", "far": "850",
            })
            self.assertEqual(response.status_code, 200, response.get_json(silent=True))
            points = np.frombuffer(response.data, dtype="<f4").reshape(-1, 6)
            self.assertGreater(float(response.headers["X-Valid-Depth-Coverage"]), 0.5)
            self.assertAlmostEqual(float(np.median(points[:, 2])), fx * baseline / shift, delta=2)
            self.assertTrue(np.allclose(points[:, 3], 1))
            self.assertTrue(np.allclose(points[:, 5], 0))
            calibration["translation"] = [baseline, 0, 0]
            reversed_rig = client.post("/api/reconstruct", data={
                "left": png(left, "left.png"), "right": png(right, "right.png"),
                "calibration": json.dumps(calibration), "near": "350", "far": "850",
            })
            self.assertEqual(reversed_rig.status_code, 400)
            self.assertIn("physical order", reversed_rig.json["error"])

    def test_calibration_from_projected_checkerboards_recovers_baseline(self):
        width, height, focal, baseline = 480, 320, 520.0, 45.0
        columns, rows, square = 8, 5, 24.0
        matrix = np.array([[focal, 0, 239.5], [0, focal, 159.5], [0, 0, 1]])
        cell = 48
        board = np.indices((cell * (rows + 1), cell * (columns + 1))) // cell
        board = ((board.sum(axis=0) % 2) * 255).astype(np.uint8)
        board_height, board_width = board.shape
        source = np.float32([[0, 0], [board_width, 0], [board_width, board_height], [0, board_height]])
        outer_width, outer_height = square * (columns + 1), square * (rows + 1)
        outer = np.float32([[0, 0, 0], [outer_width, 0, 0], [outer_width, outer_height, 0], [0, outer_height, 0]])
        left_images, right_images = [], []
        rng = np.random.default_rng(29)
        for index in range(12):
            rotation = rng.uniform(-0.32, 0.32, 3)
            translation = np.array([-outer_width / 2, -outer_height / 2, rng.uniform(480, 700)])
            translation[:2] += rng.uniform(-45, 45, 2)
            for camera_offset, images in ((0, left_images), (baseline, right_images)):
                projected, _ = cv2.projectPoints(outer, rotation, translation - [camera_offset, 0, 0], matrix, None)
                transform = cv2.getPerspectiveTransform(source, projected.reshape(4, 2))
                image = cv2.warpPerspective(board, transform, (width, height), borderValue=160)
                images.append(png(image, f"{index:02}.png"))

        with app.test_client() as client:
            response = client.post("/api/calibrate", data={
                "left": left_images, "right": right_images, "columns": str(columns),
                "rows": str(rows), "square_mm": str(square),
            })
        self.assertEqual(response.status_code, 200, response.get_json(silent=True))
        result = response.json
        self.assertGreaterEqual(result["accepted_pairs"], 10)
        self.assertAlmostEqual(np.linalg.norm(result["translation"]), baseline, delta=3)
        self.assertLess(result["rms_px"]["stereo"], 1)


if __name__ == "__main__":
    unittest.main()
