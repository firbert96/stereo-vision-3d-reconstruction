import { reconstruct } from "./stereo.js";

self.onmessage = ({ data: { left, right, width, height, geometry } }) => {
  try {
    let previous = -10;
    const points = reconstruct(left, right, width, height, geometry, (fraction) => {
      const percent = Math.round(fraction * 100);
      if (percent - previous < 10 && percent !== 100) return;
      previous = percent;
      self.postMessage({ percent });
    });
    self.postMessage({ points }, [points.buffer]);
  } catch (error) {
    self.postMessage({ error: error.message });
  }
};
