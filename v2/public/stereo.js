import { disparityRange, RADIUS, WINDOW } from "./disparity-range.js";

export { disparityRange };

const AREA = WINDOW ** 2;

function luminance(rgba) {
  const gray = new Uint8Array(rgba.length / 4);
  for (let index = 0; index < gray.length; index++) {
    const offset = 4 * index;
    gray[index] = (77 * rgba[offset] + 150 * rgba[offset + 1] + 29 * rgba[offset + 2]) >> 8;
  }
  return gray;
}

function match(reference, target, width, height, { min, max }, direction, onProgress) {
  const stride = width + 1;
  const integral = new Uint32Array(stride * (height + 1));
  const best = new Uint16Array(reference.length).fill(65535);
  const next = new Uint16Array(reference.length).fill(65535);
  const disparity = new Uint32Array(reference.length);

  for (let shift = min; shift <= max; shift++) {
    const offset = direction * shift;
    const first = Math.max(0, -offset);
    const end = Math.min(width, width - offset);
    for (let y = 0; y < height; y++) {
      const imageRow = y * width;
      const above = y * stride;
      const below = above + stride;
      let sum = 0;
      for (let x = first; x < end; x++) {
        sum += Math.abs(reference[imageRow + x] - target[imageRow + x + offset]);
        integral[below + x + 1] = sum + integral[above + x + 1];
      }
      integral[below + first] = 0;
    }
    for (let y = RADIUS; y < height - RADIUS; y++) {
      const top = (y - RADIUS) * stride;
      const bottom = (y + RADIUS + 1) * stride;
      for (let x = first + RADIUS; x < end - RADIUS; x++) {
        const left = x - RADIUS;
        const right = x + RADIUS + 1;
        const cost = integral[bottom + right] - integral[top + right]
          - integral[bottom + left] + integral[top + left];
        const index = y * width + x;
        if (cost < best[index]) {
          next[index] = best[index];
          best[index] = cost;
          disparity[index] = shift;
        } else if (cost < next[index]) {
          next[index] = cost;
        }
      }
    }
    onProgress(shift - min + 1);
  }

  for (let index = 0; index < disparity.length; index++) {
    const x = index % width;
    const shift = disparity[index];
    const candidates = direction < 0 ? x - RADIUS : width - 1 - RADIUS - x;
    // Require a distinct winner where multiple shifts were geometrically visible.
    if (!shift || best[index] > 30 * AREA
        || (Math.min(candidates, max) > min && next[index] - best[index] < Math.max(AREA, best[index] * 0.1))) {
      disparity[index] = 0;
      continue;
    }
    let low = 255;
    let high = 0;
    for (let row = -RADIUS; row <= RADIUS; row++) {
      for (let col = -RADIUS; col <= RADIUS; col++) {
        const value = reference[index + row * width + col];
        low = Math.min(low, value);
        high = Math.max(high, value);
      }
    }
    if (high - low < 12) disparity[index] = 0;
  }
  return disparity;
}

export function reconstruct(left, right, width, height, geometry, progress = () => {}) {
  const range = disparityRange(width, height, geometry);
  const total = range.max - range.min + 1;
  const leftGray = luminance(left);
  const rightGray = luminance(right);
  const forward = match(leftGray, rightGray, width, height, range, -1, (n) => progress(n / (2 * total)));
  const reverse = match(rightGray, leftGray, width, height, range, 1, (n) => progress((total + n) / (2 * total)));
  let count = 0;
  for (let index = 0; index < forward.length; index++) {
    const shift = forward[index];
    const check = reverse[index - shift];
    if (shift && check && Math.abs(shift - check) <= 1) count++;
    else forward[index] = 0;
  }
  if (!count) throw new Error("No reliable depth matches. Check the left/right order, rectification, lighting, and depth range.");

  const points = new Float64Array(count * 6);
  const { cx, cy, fx, fy } = geometry;
  let point = 0;
  for (let index = 0; index < forward.length; index++) {
    if (!forward[index]) continue;
    const z = range.scale / forward[index];
    points[point++] = ((index % width - cx) / fx) * z;
    points[point++] = ((Math.floor(index / width) - cy) / fy) * z;
    points[point++] = z;
    points[point++] = left[index * 4] / 255;
    points[point++] = left[index * 4 + 1] / 255;
    points[point++] = left[index * 4 + 2] / 255;
  }
  return points;
}
