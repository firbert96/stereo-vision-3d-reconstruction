# Stereo Reconstruction web app

Open the [live app](https://stereo-reconstruction-v2.firbert96.workers.dev/) and select **Try a sample** to load an image pair and its calibration. For more examples, see [datasets/v2](../datasets/v2/README.md).

## Capture your own images

- **One camera.** Take the left photo, slide the phone right without turning or zooming, take the right photo, and select **Build 3D shape**. Keep the subject still and visible in both photos. This gives you a relative shape without measurements in millimeters.
- **Two fixed cameras.** Keep the rig still and select **Capture pair**. Load a matching calibration to measure depth in millimeters. On mobile, **Auto camera** checks whether two rear lenses can run together and switches to one camera if needed.
- **Image files.** Load the left and right photos at the same resolution. Use their matching calibration JSON to align the views. If the images are already rectified and you know the camera geometry, you can enter **Manual values**.

For a fixed rig, open **No saved file?** in the Calibration step to create a calibration from 10–30 matching checkerboard pairs. Enter the measured square size in millimeters. After a live capture, **Remember for these cameras** saves the calibration for the same camera order and resolution on that browser and site address. A matching calibration rectifies live captures and fills the manual fields when you choose **Manual values**.

Start with the suggested **Depth range** for calibrated stereo. If the point cloud has gaps, check the capture guide, camera order, and depth limits. Smooth, reflective, or hidden surfaces may have no usable matches.

## Run locally

The v2.1 app runs OpenCV in a browser worker. Use HTTPS or localhost for live camera access. To build the engine, install Emscripten, CMake, and Ninja, and obtain the OpenCV 4.14.0 source. Run these commands from the repository root:

```bash
OPENCV_SRC=/absolute/path/to/opencv-4.14.0 bash v2/engine/build.sh
npm --prefix v2 ci
npm --prefix v2 run build
python -m http.server 8000 --bind 127.0.0.1 --directory v2/dist
```

Open [localhost:8000](http://localhost:8000). If OpenCV 4.14.0 fails to compile with Emscripten 7.0.5 because `std::back_inserter` is undeclared, add `#include <iterator>` to `modules/calib3d/src/stereo_geom.cpp` in the OpenCV checkout and rebuild.

If **Try a sample** reports missing files on localhost, rerun `npm --prefix v2 run build` from the repository root and refresh. The build copies the sample into both `v2/dist` and `v2/public`, so either folder works with a static server.

The [v2.0 release guide](https://github.com/firbert96/stereo-vision-3d-reconstruction/tree/v2.0.0/v2) covers the earlier Flask service.

## Run regression tests

From `v2/`, use Node.js 22 or newer and Python:

```bash
npm install --no-save --package-lock=false playwright
npx playwright install chromium
STEREO_ASSETS=dist STEREO_REAL_WASM=1 node --test camera.test.cjs sample.test.cjs wasm-client.test.mjs
```

The camera tests use simulated devices. See the [Middlebury benchmark](MIDDLEBURY.md) for depth accuracy tests and the [v2 methodology](../methodology/v2/methodology.md) for the reconstruction details.

## Deploy to Cloudflare

After building the engine, run `npx wrangler deploy` from `v2/`. Wrangler builds and publishes `dist/`. The build removes unused JavaScript from each bundle. The manual matcher runs in its own worker and OpenCV loads when a reconstruction or calibration needs it.
