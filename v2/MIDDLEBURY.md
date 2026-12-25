# Middlebury depth benchmark

Run from `v2/` after building the browser engine. Use Node with Playwright and Chromium, plus Python with NumPy and OpenCV. Set `PYTHON` and `CHROMIUM_PATH` if the default executables are unavailable.

Download the seven [Middlebury 2014](https://vision.middlebury.edu/stereo/data/scenes2014/) perfect disparity maps and calibration files into the ignored local dataset folder. This example uses PowerShell.

```powershell
$env:MIDDLEBURY_REFS = Join-Path (Get-Location) '../datasets/local/middlebury-2014'
New-Item -ItemType Directory -Force $env:MIDDLEBURY_REFS | Out-Null
foreach ($scene in 'Motorcycle','Piano','Backpack','Recycle','Shelves','Playroom','Adirondack') {
    foreach ($file in 'calib.txt','disp0.pfm') {
        $url = "https://vision.middlebury.edu/stereo/data/scenes2014/datasets/$scene-perfect/$file"
        curl.exe -fSL $url -o (Join-Path $env:MIDDLEBURY_REFS "$scene-$file")
        if ($LASTEXITCODE) { throw "Could not download $url" }
    }
}
node --test --test-name-pattern="Measure depth" middlebury.test.cjs
```

Without `MIDDLEBURY_REFS`, the standard test run omits reference scoring. Use `node --test middlebury.test.cjs wasm-client.test.mjs` with the variable set to run both the viewer checks and the numerical benchmark.

The browser loads the repository's half-size PNG pairs, uses the documented manual limits, and exports the worker's Float32 XYZRGB buffer to a temporary Playwright download. Python reads that buffer without rerunning the matcher. The scorer assumes these scenes' identity rotations, zero distortion and horizontal baselines. It projects XYZ to rectified pixel coordinates, reverses rectification and samples the original left disparity map at the nearest full-size pixel using the half-size pixel-center convention. It rejects duplicate projections and invalid coordinates.

Reference depth in millimeters equals `baseline * focal_length / (disparity + doffs)`. Each error compares forward Z with the reference, including valid reference depths outside the manual limits. Reference coverage divides evaluated predictions by all rectified pixels with valid reference depth. Image coverage divides returned points by matching pixels. Missing predictions lower coverage and do not enter the errors. Nearest sampling may increase errors near object boundaries. These are local depth measurements, not official leaderboard disparity scores.

The regression checks allow up to 1 mm higher mean absolute error and up to 1 percentage point lower reference coverage than the native Python OpenCV 4.14 baseline for each scene. These are engineering tolerances for this checkout. They do not establish performance on new scenes. Each implementation is scored on its own valid predictions.

## Sparse reconstruction comparison

The v2.1 browser engine first checks the original matches. Below 60% image coverage, it measures how many accepted pixels lie in small disparity components (at most 180 pixels with neighboring disparity steps up to 0.75 px). If those account for at least 2% of accepted pixels, it also evaluates a wider set of left-right and median-consistent candidates. A failed texture check requires agreement with the standard matcher and the reverse match within 0.5 px. It removes small components and switches only if the alternative returns more points. No missing depths are interpolated.

The following are new Chrome measurements using the same half-size images, calibrations and manual limits before and after the change. Both target scenes informed the tuning. They are regression cases, not an independent evaluation of generalization.

| Scene | Reference coverage | Median absolute error (mm) | MAE (mm) | RMSE (mm) | P95 absolute error (mm) |
| --- | --- | --- | --- | --- | --- |
| Playroom | 46.895% → 48.760% | 4.015 → 4.014 | 20.684 → 18.788 | 102.610 → 91.618 | 41.159 → 36.998 |
| Shelves | 57.871% → 58.259% | 5.182 → 5.107 | 28.802 → 26.647 | 97.469 → 95.528 | 146.714 → 117.194 |

Shared pixels kept exactly the same depth. On Playroom, 35,193 newly evaluated pixels had 55.038 mm MAE and 11,954 removed pixels had 218.242 mm MAE. On Shelves, 30,542 newly evaluated pixels had 64.770 mm MAE and 25,449 removed pixels had 136.847 mm MAE. The new pixels are less reliable than the shared pixels (16.560 and 25.064 mm MAE respectively). The other five XYZRGB buffers were byte-identical. The two target scenes now require higher reference coverage and no increase in MAE or RMSE relative to the earlier browser build.
