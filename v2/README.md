# Stereo Reconstruction v2.1 development

The calibrated workflow in this checkout runs OpenCV in a browser worker. It requires WebAssembly SIMD, a local HTTP server and both generated engine files. The v2.0 service instructions below describe the previous release.

From the repository root, use Bash with an activated Emscripten toolchain, CMake, Ninja and the OpenCV 4.14.0 source tree.

```bash
OPENCV_SRC=/absolute/path/to/opencv-4.14.0 bash v2/engine/build.sh
python -m http.server 8000 --bind 127.0.0.1 --directory v2/public
```

With Emscripten 7.0.5, OpenCV 4.14.0 may fail to compile because `std::back_inserter` is undeclared. Add `#include <iterator>` to `modules/calib3d/src/stereo_geom.cpp` in the OpenCV source checkout and rerun the build.

Open http://127.0.0.1:8000/ and use a [sample pair and calibration](../datasets/v2/README.md). Include both `public/wasm/stereo.js` and `public/wasm/stereo.wasm` from the same build when serving the site. If OpenCV fails to start, check that both files load and select **Retry estimate**. Entering limits manually helps when matching yields no reliable estimate. Reconstruction still requires a working engine.

When a live capture matches a loaded or remembered stereo calibration, **Manual values** rectifies both captures with OpenCV and fills the baseline, focal lengths and principal point. Manual reconstruction uses those rectified images. Remembered calibrations are stored per browser and site address, so load the calibration JSON again when switching between the custom domain and the Workers URL. Rebuild both generated engine files after updating the rectification code. Run the live-capture regression against the compiled engine with `STEREO_REAL_WASM=1 node --test --test-name-pattern="Camera preview and capture: dual" v2/camera.test.cjs`. It uses simulated cameras and verifies the rectified geometry and the images passed to Manual reconstruction.

On touch devices, **Auto camera** tries two rear streams and falls back to one camera when they cannot run together. You can still select **One camera**, **Dual rear cameras**, or use **Find cameras** for manual selection.

With **Live cameras → One camera**, capture the left view, move the phone sideways without turning or zooming, then capture the right view and choose **Build 3D shape**. The app matches details to estimate how the camera moved, rectifies the photos, and uses dense stereo matching to build the point cloud. If too little of the scene can be reconstructed, it asks for a retake. The view uses relative scale and skips the metric depth settings. The app reuses compatible lens values when available and otherwise estimates them. Use a stationary, textured scene and keep the same subject in both views.

Run the compiled-engine coverage for this workflow with `STEREO_REAL_WASM=1 node --test --test-name-pattern="Camera preview and capture: (relative|still|photos|dual)" v2/camera.test.cjs`.

The retry test uses a substitute engine and runs without a build. With Playwright, Chromium and Python available, run `node --test --test-name-pattern="Retry after" v2/middlebury.test.cjs`. Run the full file after building to check real Middlebury reconstructions. See the [Middlebury benchmark](MIDDLEBURY.md) to measure depth error against reference disparities.

---

# Stereo Reconstruction v2.0.0

[Frequently asked questions](../README.md#frequently-asked-questions) · [Reconstruction methodology](../methodology/v2/methodology.md)

For a first run, follow the [sample cases and depth settings](../datasets/v2/README.md). Each reconstruction case includes a matching calibration JSON.

Select left and right images from a dataset or capture a live pair. Use the Python/OpenCV service for calibrated reconstruction, or use the browser-local manual matcher for images that are already rectified. Both modes display the resulting 3D point cloud in the browser.

## Run locally

With Python installed, run these commands from the repository root. Python 3.12 is one option; compatibility with newer versions has not been verified.

**Git Bash on Windows**

```bash
cd v2
py -3 -m venv .venv
./.venv/Scripts/python -m pip install -r requirements.txt
bash dev.sh
```

If the prompt shows `(.venv)` and Python points to a missing path, run `deactivate` and `hash -r` first.

If Git Bash says `pip: command not found`, use `./.venv/Scripts/python.exe -m pip` in place of `pip`.

If pip reports an invalid `CURL_CA_BUNDLE` path, use `env -u CURL_CA_BUNDLE` for the install or optional pip upgrade:

```bash
env -u CURL_CA_BUNDLE ./.venv/Scripts/python -m pip install -r requirements.txt
env -u CURL_CA_BUNDLE ./.venv/Scripts/python.exe -m pip install --upgrade pip
```

**Bash on Linux or macOS**

```bash
cd v2
python -m venv .venv
./.venv/bin/python -m pip install -r requirements.txt
./.venv/bin/python server.py
```

**PowerShell**

```powershell
cd v2
python -m venv .venv
.\.venv\Scripts\python -m pip install -r requirements.txt
.\dev.ps1
```

Open http://127.0.0.1:8000. Flask serves both the frontend and the API locally. Live mode needs camera permission and two devices the browser can open concurrently. Use a stationary subject because the browser does not synchronize the cameras' exposures.

## Deploy to Cloudflare

Host the Flask app (`server:app`) on a Python WSGI host with HTTPS. Set `STEREO_FRONTEND_ORIGINS` there to the exact Cloudflare frontend origin, and set `stereoApiOrigin` in `public/api-config.js` to the HTTPS origin of the Flask app. Then run `npx wrangler deploy` from `v2/` to publish the frontend. Calibration and StereoSGBM requests send the selected files to that service and return the result without writing image files to application storage. The browser-only manual mode needs no API. [Cloudflare Workers Static Assets](https://developers.cloudflare.com/workers/static-assets/)

## Calibrate and reconstruct with OpenCV

Image files default to **Stereo calibration** and live cameras default to **Manual values**. You can switch modes on the Calibration step. **Try a sample** in Stereo calibration takes you back to Images and loads the example pair with its calibration.

1. **Images** — Choose the original left and right photos or capture a pair. Both views must have the same dimensions.
2. **Calibration** — Load the saved JSON for this camera setup and resolution. If you need a new calibration, expand **No saved file?** and select 10–30 matching checkerboard pairs. Keep the cameras fixed, vary the board pose and check the file order. Enter the inner corner counts and the measured square size in millimeters. Select **Calibrate rig** and download the JSON for reuse. After a two-camera capture, choose **Remember for these cameras** to automatically reload the calibration in the same browser for the same left/right devices and image size. Keep the lenses and mount settings fixed. For two photos taken by moving one phone, use geometry measured for those exact positions.
3. **Depth range** — With stereo calibration, the app sends the pair and calibration to `POST /api/estimate-depth`. A reduced preview uses consistent stereo matches to estimate the 2nd and 98th depth percentiles with a 10% margin. The histogram shows preview matches within those limits. Edit either field or choose **Use suggested range** to restore both. For manual camera values or an unavailable estimate, enter the distances yourself. Select **Reconstruct 3D**.
4. **3D result** — The viewer fits the cloud to the canvas. Rotate or zoom, then use **Reset view** to recenter it. Below 20% valid coverage the app suggests checking the range and camera setup. Select **Adjust depth range** to rerun with the same images and calibration.

The API accepts multipart forms at `POST /api/calibrate` and `POST /api/reconstruct`. Calibration returns versioned JSON. Reconstruction returns interleaved little-endian float32 `X, Y, Z, R, G, B` values with XYZ in millimeters in the rectified left camera frame (+X right, +Y down, +Z forward) and RGB in [0, 1]. The `X-Valid-Depth-Coverage` header gives the accepted fraction of image pixels. PLY and depth-map export from reconstruction are pending.

## Reconstruct with manual camera values

1. Select two dataset files or capture a live pair. Use a horizontally rectified pair with the same resolution and a shared principal point. Live capture saves the cameras' raw views, so use an already aligned rig or rectify the captures externally before loading them back through Image files.
2. Select **Manual values (advanced)**. Enter the optical-center separation in millimeters, focal lengths and principal-point coordinates in pixels. Use camera values for the selected resolution.
3. Confirm rectification, continue to the depth range, enter both limits in millimeters and choose **Reconstruct 3D**. The viewer shows a colored point cloud and the app reports the fraction of image pixels with accepted depth.

The browser worker compares 5 × 5 grayscale blocks across horizontal disparities, rejects low-texture and ambiguous matches, and checks left-to-right matches against right-to-left matches. Expect gaps around occlusions and on smooth or reflective surfaces. Both reconstruction modes limit images to approximately 2.1 megapixels. Narrow the depth range for large disparity searches.

The viewer also opens local ASCII PLY 1.0 files and a synthetic example. Drag to rotate, scroll or pinch to zoom, or focus the canvas to use the arrow keys and +/−.

## Run regression tests

Run these commands in `v2/` with the Python environment activated and Node.js 22 or newer available.

```sh
python -m unittest -v test_stereo_engine
npm install --no-save --package-lock=false playwright
npx playwright install chromium
node --test middlebury.test.cjs
```

The Playwright suite starts Flask on a temporary local port and reconstructs Motorcycle, Piano and Backpack. It checks minimum coverage of 73%, 69% and 67% respectively, verifies the visible result and checks that Back preserves the depth limits and calibration file. The [dataset guides](../datasets/v2/README.md) report separate comparisons against ground truth.

## Production build (v2.1)

Build OpenCV with the v2.1 instructions above. From `v2/`, install the locked frontend dependencies with `npm ci`, then run `npm run build`. Wrangler runs this build before deploying `dist/`. The build minifies and tree shakes the frontend and keeps reconstruction workers as separate entry points. OpenCV loads on demand.

Set `STEREO_ASSETS=dist` in the test environment to test the production assets with `node --test camera.test.cjs middlebury.test.cjs wasm-client.test.mjs`. Set `MIDDLEBURY_REFS` as described in [the benchmark guide](MIDDLEBURY.md) to enable numerical checks.
