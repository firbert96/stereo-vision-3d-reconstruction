"""Score v2.1 XYZRGB clouds from Middlebury 2014 perfect pairs, in millimeters."""
import json
import sys
from pathlib import Path

import cv2
import numpy as np


def score(folder, scene, cloud, calibration):
    prefix = Path(folder) / (scene.capitalize() + "-")
    params = dict(line.split("=", 1) for line in Path(str(prefix) + "calib.txt").read_text().splitlines())
    focal = float(params["cam0"][1:].split()[0])
    baseline = float(params["baseline"])
    offset = float(params["doffs"])
    with Path(str(prefix) + "disp0.pfm").open("rb") as f:
        assert f.readline().strip() == b"Pf"
        width, height = map(int, f.readline().split())
        endian = "<" if float(f.readline()) < 0 else ">"
        disparity = np.fromfile(f, dtype=endian + "f4").reshape(height, width)[::-1]
    c = json.loads(Path(calibration).read_text())
    size = tuple(c["image_size"])
    assert (width, height) == (2 * size[0], 2 * size[1])
    k, d, kr, dr, r, t = [np.asarray(c[key], dtype=float) for key in (
        "left_matrix", "left_distortion", "right_matrix", "right_distortion", "rotation", "translation")]
    assert np.isclose(k[0, 0] * 2, focal) and np.isclose(-t.flat[0], baseline)
    assert np.isclose((kr[0, 2] - k[0, 2]) * 2, offset, atol=0.002)
    rl, _, p, *_ = cv2.stereoRectify(k, d, kr, dr, size, r, t, flags=cv2.CALIB_ZERO_DISPARITY, alpha=0)
    assert np.allclose(rl, np.eye(3))
    mx, my = cv2.initUndistortRectifyMap(k, d, rl, p, size, cv2.CV_32FC1)
    u, v = (np.rint(2 * m + 0.5).astype(int) for m in (mx, my))
    valid = (u >= 0) & (u < width) & (v >= 0) & (v < height)
    disp = np.full(valid.shape, np.nan, dtype=float)
    disp[valid] = disparity[v[valid], u[valid]]
    valid &= np.isfinite(disp) & (disp + offset > 0)
    points = np.fromfile(cloud, dtype="<f4").reshape(-1, 6)
    x, y, z = points[:, :3].astype(float).T
    assert np.isfinite(points).all() and np.all(z > 0)
    px, py = (np.rint(a * p[i, i] / z + p[i, 2]).astype(int) for i, a in enumerate((x, y)))
    assert np.all((px >= 0) & (py >= 0) & (px < size[0]) & (py < size[1]))
    assert np.unique(py * size[0] + px).size == len(z)
    mask = valid[py, px]
    error = np.abs(z[mask] - baseline * focal / (disp[py[mask], px[mask]] + offset))
    assert error.size
    return dict(points=len(z), evaluated=len(error), reference_pixels=int(valid.sum()),
                reference_coverage_pct=round(100 * len(error) / valid.sum(), 3),
                median_mm=round(np.median(error), 3), mae_mm=round(error.mean(), 3),
                rmse_mm=round(np.sqrt(np.mean(error ** 2)), 3), p95_mm=round(np.percentile(error, 95), 3))


if __name__ == "__main__":
    print(json.dumps(score(*sys.argv[1:])))
