async function decode(module, file) {
  const bitmap = await createImageBitmap(file, { colorSpaceConversion: "none" });
  try {
    const { width, height } = bitmap;
    if (width * height > 2100000) throw new Error("Use images no larger than 2.1 megapixels.");
    const context = new OffscreenCanvas(width, height).getContext("2d");
    context.drawImage(bitmap, 0, 0);
    const pixels = context.getImageData(0, 0, width, height).data;
    const ptr = module._malloc(pixels.byteLength);
    if (!ptr) throw new Error("Insufficient memory for this image.");
    module.HEAPU8.set(pixels, ptr);
    return { width, height, ptr };
  } finally {
    bitmap.close();
  }
}

function checked(value) {
  if (typeof value === "string") throw new Error(value);
  return value;
}

self.onmessage = async ({ data }) => {
  let module;
  try {
    const { default: createStereo } = await import("./wasm/stereo.js");
    module = await createStereo();
  } catch {
    self.postMessage({ startupFailed: true });
    return;
  }
  try {
    let result;
    if (data.operation === "calibrate") {
      const { columns, rows, square_mm, left, right } = data;
      const boards = new module.Checkerboards();
      try {
        for (let i = 0; i < left.length; i++) {
          const a = await decode(module, left[i]);
          const b = await decode(module, right[i]);
          checked(boards.add(a, b, columns, rows));
          module._free(a.ptr);
          module._free(b.ptr);
        }
        result = checked(boards.solve(columns, rows, square_mm));
      } finally {
        boards.delete();
      }
    } else {
      const left = await decode(module, data.left);
      const right = await decode(module, data.right);
      if (data.operation === "rectify" && typeof module.rectifyPair !== "function") {
        throw new Error("Update the OpenCV engine to enable automatic rectification.");
      }
      if (data.operation === "relative") {
        if (typeof module.reconstructRelative !== "function") {
          throw new Error("Update the OpenCV engine to build a relative 3D view.");
        }
        result = checked(module.reconstructRelative(left, right, data.lens));
      } else result = data.operation === "rectify"
        ? checked(module.rectifyPair(left, right, data.calibration))
        : checked(module.process(left, right, data.calibration,
          data.operation === "estimate-depth", data.near || 0, data.far || 0));
    }
    self.postMessage({ result, heapBytes: module.HEAPU8.byteLength },
      data.operation === "rectify" ? [result.left.buffer, result.right.buffer]
        : result.points ? [result.points.buffer] : []);
  } catch (error) {
    self.postMessage({ error: error.message || "OpenCV could not process these images." });
  }
};
