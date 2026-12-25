export const RADIUS = 2;
export const WINDOW = 2 * RADIUS + 1;

export function disparityRange(width, height, geometry) {
  const { baseline, fx, fy, cx, cy, near, far } = geometry;
  if (![baseline, fx, fy, cx, cy, near, far].every(Number.isFinite)
      || baseline <= 0 || fx <= 0 || fy <= 0 || near <= 0 || far <= near) {
    throw new Error("Enter positive camera separation and focal lengths, and a far depth greater than the near depth.");
  }
  if (cx < 0 || cx >= width || cy < 0 || cy >= height) {
    throw new Error("The principal point must be inside the image.");
  }
  if (!Number.isFinite((width / fx) * far) || !Number.isFinite((height / fy) * far)) {
    throw new Error("The camera values and depth range produce coordinates outside the supported numeric range.");
  }
  const scale = fx * baseline;
  const min = Math.max(1, Math.ceil(scale / far));
  const max = Math.min(width - WINDOW, Math.floor(scale / near));
  if (!Number.isFinite(scale) || height < WINDOW || max < min) {
    throw new Error("The image size and depth range do not allow a positive disparity search.");
  }
  const pixels = width * height;
  if (pixels > 2_100_000 || pixels * (max - min + 1) > 120_000_000) {
    throw new Error("Use smaller stereo images or narrow the depth range. If you resize the images, scale the camera values in pixels to match.");
  }
  return { min, max, scale };
}
