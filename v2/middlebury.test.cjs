const { before, after, test } = require("node:test");
const assert = require("node:assert/strict");
const { spawn, execFileSync } = require("node:child_process");
const { once } = require("node:events");
const path = require("node:path");
const { chromium } = require("playwright");

let server, browser, origin;

before(async () => {
  // An ephemeral port keeps this test independent of the development server.
  server = spawn(process.env.PYTHON || "python", ["-c", [
    "from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler",
    "server = ThreadingHTTPServer(('127.0.0.1', 0), SimpleHTTPRequestHandler)",
    "print(server.server_port, flush=True)",
    "server.serve_forever()",
  ].join("\n")], { cwd: path.join(__dirname, process.env.STEREO_ASSETS || "public"), stdio: ["ignore", "pipe", "inherit"] });
  const [port] = await Promise.race([
    once(server.stdout, "data"),
    once(server, "exit").then(() => { throw new Error("Static server failed to start"); }),
  ]);
  origin = "http://127.0.0.1:" + port.toString().trim();
  browser = await chromium.launch({
    executablePath: process.env.CHROMIUM_PATH,
    args: ["--enable-unsafe-swiftshader"],
  });
});

after(async () => {
  server?.kill();
  await browser?.close();
});

async function checkFraming(page) {
  const stage = await page.locator(".cloud-stage").boundingBox();
  const canvas = await page.locator("#cloud-canvas").boundingBox();
  assert.equal(canvas.height, stage.height);
  assert.equal(canvas.width, stage.width);
  const screenshot = await page.locator("#cloud-canvas").screenshot();
  // Measure the rendered cloud relative to the canvas, ignoring isolated pixels.
  execFileSync(process.env.PYTHON || "python", ["-c", `
import cv2, numpy as np, sys
image = cv2.imdecode(np.frombuffer(sys.stdin.buffer.read(), np.uint8), cv2.IMREAD_COLOR)
mask = np.max(np.abs(image.astype(int) - [39, 33, 16]), axis=2) > 10
rows, columns = np.nonzero(mask)
for values, extent in zip((rows, columns), mask.shape):
    low, high = np.percentile(values, [1, 99]) / extent
    assert abs((low + high) / 2 - 0.5) < 0.1, (low, high)
assert np.ptp(rows) > mask.shape[0] * 0.6
`], { input: screenshot });
}

const scenes = [
  ["motorcycle", 1800, 5800, 0.73],
  ["piano", 1300, 3600, 0.69],
  ["backpack", 1900, 3800, 0.67],
  ["recycle", 1100, 2900, 0.66],
  ["shelves", 2200, 4700, 0.56],
  ["playroom", 2100, 5100, 0.45],
];
for (const [scene, near, far, minimumCoverage] of scenes) {
  test(`Reconstruct ${scene} with saved calibration`, async t => {
    const page = await browser.newPage();
    t.after(() => page.close());
    const folder = path.resolve(__dirname, "../datasets/v2/middlebury-" + scene);
    const uploads = [];
    page.on("request", request => {
      if (request.method() === "POST" || request.url().includes("/api/")) uploads.push(request.url());
    });
    await page.route("**/api/**", route => route.abort());
    await page.goto(origin);
    for (const side of ["left", "right"]) {
      await page.setInputFiles("#" + side + "-file", path.join(folder, side + ".png"));
    }
    await page.click("#pair-next");
    const calibration = page.locator("#calibration-file");
    await calibration.setInputFiles(path.join(folder, "calibration.json"));
    await page.click("#geometry-next");
    await page.locator("#distribution").waitFor({ state: "visible" });
    assert.equal(await page.locator("#histogram span").count(), 32);
    const suggestedNear = Number(await page.inputValue("[name=near]"));
    const suggestedFar = Number(await page.inputValue("[name=far]"));
    assert.ok(Math.abs(suggestedNear - near) < near * 0.25);
    assert.ok(Math.abs(suggestedFar - far) < far * 0.25);
    if (scene === "motorcycle") {
      await page.fill("[name=near]", "500");
      await page.fill("[name=far]", "1000");
      assert.equal(await page.locator("#histogram .excluded").count(), 32);
      await page.click("#reconstruct-calibrated");
      await page.waitForSelector("#coverage-warning");
      await page.click("#viewer-back");
      assert.equal(await page.inputValue("[name=near]"), "500");
      await page.click("#restore-range");
      assert.equal(Number(await page.inputValue("[name=near]")), suggestedNear);
      assert.equal(Number(await page.inputValue("[name=far]")), suggestedFar);
      await page.click("#reconstruct-calibrated");
      await page.waitForSelector("#cloud-canvas");
      assert.equal(await page.isVisible("#coverage-warning"), false);
      await checkFraming(page);
      await page.click("#viewer-back");
    }
    await page.fill("[name=near]", String(near));
    await page.fill("[name=far]", String(far));
    await page.click("#reconstruct-calibrated");
    await page.locator("#cloud-canvas").waitFor({ state: "visible", timeout: 90000 });
    assert.deepEqual(uploads, []);
    const coverage = Number((await page.innerText("#coverage")).match(/([\d.]+)%/)[1]) / 100;
    assert.ok(coverage >= minimumCoverage && coverage <= 1, `Unexpected coverage ${coverage}`);
    assert.equal(await page.isVisible("#coverage-warning"), false);
    await checkFraming(page);
    assert.equal(await page.innerText("#coverage"),
      `${near}–${far} mm · ${(coverage * 100).toFixed(1)}% valid depth coverage`);
    await page.click("#viewer-back");
    assert.equal(await page.inputValue("[name=near]"), String(near));
    assert.equal(await page.inputValue("[name=far]"), String(far));
    await page.click("#sgbm-form [data-back]");
    assert.equal(await calibration.evaluate(input => input.files[0].name), "calibration.json");
  });
}

test("Retry after engine failure preserves edits and unreliable estimates allow manual entry", async t => {
  const page = await browser.newPage();
  t.after(() => page.close());
  const folder = path.resolve(__dirname, "../datasets/v2/synthetic-close");
  await page.goto(origin);
  for (const side of ["left", "right"]) {
    await page.setInputFiles("#" + side + "-file", path.join(folder, side + ".png"));
  }
  await page.click("#pair-next");
  await page.setInputFiles("#calibration-file", path.join(folder, "calibration.json"));
  let release;
  const pending = new Promise(resolve => { release = resolve; });
  // Substitute only the compiled module. Keep the browser worker and image decoding real.
  let attempt = 0;
  await page.route("**/wasm/stereo.js", async route => {
    if (++attempt === 1) return route.abort();
    await pending;
    const result = attempt === 2 ? { near: 400, far: 1200, counts: [1, 2] } : "No reliable estimate.";
    await route.fulfill({ contentType: "text/javascript", body: `
      export default () => ({
        _malloc: () => 1, HEAPU8: new Uint8Array(16 * 1024 * 1024),
        process: () => (${JSON.stringify(result)})
      });
    ` });
  });
  await page.click("#geometry-next");
  await page.waitForSelector("#retry-estimate", { timeout: 10000 });
  const message = await page.innerText("#estimate-status");
  assert.match(message, /Could not start OpenCV/);
  assert.doesNotMatch(message, /manually/);
  await page.click("#retry-estimate");
  await page.fill("[name=near]", "420");
  await page.fill("[name=far]", "1100");
  release();
  await page.waitForSelector("#distribution");
  assert.equal(await page.inputValue("[name=near]"), "420");
  assert.equal(await page.inputValue("[name=far]"), "1100");
  await page.click("#sgbm-form [data-back]");
  await page.click('[aria-labelledby="geometry-heading"] [data-back]');
  for (const side of ["left", "right"]) {
    await page.setInputFiles("#" + side + "-file", path.join(folder, "../synthetic-far", side + ".png"));
  }
  await page.click("#pair-next");
  await page.click("#geometry-next");
  await page.getByText(/Enter both limits manually/).waitFor();
  assert.equal(await page.isVisible("#retry-estimate"), false);
  assert.equal(await page.inputValue("[name=near]"), "");
  await page.fill("[name=near]", "500");
  await page.fill("[name=far]", "1000");
  assert.equal(await page.isEnabled("#reconstruct-calibrated"), true);
});

// Set MIDDLEBURY_REFS to the directory containing Scene-calib.txt and Scene-disp0.pfm.
if (process.env.MIDDLEBURY_REFS) {
  const fs = require("node:fs");
  // Native OpenCV 4.14 manual-range baseline: MAE (mm), reference coverage (%).
  const baseline = {
    motorcycle: [21.785, 75.931], piano: [27.229, 72.274], backpack: [20.048, 69.509],
    recycle: [11.264, 69.165], shelves: [28.838, 57.880], playroom: [20.679, 46.899],
    adirondack: [19.344, 58.622],
  };
  for (const [scene, near, far] of [...scenes, ["adirondack", 1500, 3500]]) {
    test(`Measure depth accuracy for ${scene}`, async t => {
      const page = await browser.newPage();
      t.after(() => page.close());
      const folder = path.resolve(__dirname, "../datasets/v2/middlebury-" + scene);
      const suffix = scene === "adirondack" ? "-half" : "";
      const calibration = path.join(folder, "calibration" + suffix + ".json");
      await page.route("**/wasm-client.js", route => route.fulfill({
        contentType: "text/javascript",
        path: path.join(__dirname, "public/wasm-client.js"),
      }));
      await page.goto(origin);
      for (const side of ["left", "right"]) {
        await page.setInputFiles("#" + side + "-file", path.join(folder, side + suffix + ".png"));
      }
      const ready = page.waitForEvent("download", { timeout: 120000 });
      ready.catch(() => {});
      const coverage = await page.evaluate(async ({ calibration, near, far }) => {
        const { runStereo } = await import("./wasm-client.js");
        const left = document.querySelector("#left-file").files[0];
        const right = document.querySelector("#right-file").files[0];
        const result = await runStereo({ operation: "reconstruct", left, right, calibration, near, far });
        const link = document.createElement("a");
        link.download = "cloud.bin";
        link.href = URL.createObjectURL(new Blob([result.points]));
        link.click();
        return result.coverage;
      }, { calibration: JSON.parse(fs.readFileSync(calibration, "utf8")), near, far });
      const cloud = await (await ready).path();
      const metrics = JSON.parse(execFileSync(process.env.PYTHON || "python", [
        path.join(__dirname, "score_middlebury.py"), process.env.MIDDLEBURY_REFS, scene, cloud, calibration,
      ], { encoding: "utf8" }));
      console.log("DEPTH", JSON.stringify({ scene, near, far, coverage, ...metrics }));
      // The sparse-scene pass must beat the original browser build on both axes.
      const sparseBaseline = { shelves: [28.802, 97.469, 57.871], playroom: [20.684, 102.610, 46.895] };
      if (sparseBaseline[scene]) {
        const [oldMae, oldRmse, oldCoverage] = sparseBaseline[scene];
        assert.ok(metrics.reference_coverage_pct > oldCoverage, "No reference coverage gain");
        assert.ok(metrics.mae_mm <= oldMae && metrics.rmse_mm <= oldRmse, "Depth error increased");
      }
      const [mae, referenceCoverage] = baseline[scene];
      assert.ok(metrics.mae_mm <= mae + 1, `MAE increased to ${metrics.mae_mm} mm`);
      assert.ok(metrics.reference_coverage_pct >= referenceCoverage - 1,
        `Reference coverage dropped to ${metrics.reference_coverage_pct}%`);
    });
  }
}
