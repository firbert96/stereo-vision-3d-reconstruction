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
    "from server import app",
    "from werkzeug.serving import make_server",
    "server = make_server('127.0.0.1', 0, app)",
    "print(server.server_port, flush=True)",
    "server.serve_forever()",
  ].join("\n")], { cwd: __dirname, stdio: ["ignore", "pipe", "inherit"] });
  const [port] = await Promise.race([
    once(server.stdout, "data"),
    once(server, "exit").then(() => { throw new Error("Flask failed to start"); }),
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

for (const [scene, near, far, minimumCoverage] of [
  ["motorcycle", 1800, 5800, 0.73],
  ["piano", 1300, 3600, 0.69],
  ["backpack", 1900, 3800, 0.67],
]) {
  test(`Reconstruct ${scene} with saved calibration`, async t => {
    const page = await browser.newPage();
    t.after(() => page.close());
    const folder = path.resolve(__dirname, "../datasets/v2/middlebury-" + scene);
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
    const response = page.waitForResponse(origin + "/api/reconstruct");
    await page.click("#reconstruct-calibrated");
    const result = await response;
    assert.equal(result.status(), 200);
    const coverage = Number(result.headers()["x-valid-depth-coverage"]);
    assert.ok(coverage >= minimumCoverage && coverage <= 1, `Unexpected coverage ${coverage}`);
    await page.locator("#cloud-canvas").waitFor({ state: "visible" });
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

test("A delayed estimate preserves edits and a failed estimate allows manual entry", async t => {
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
  await page.route("**/api/estimate-depth", async route => {
    await pending;
    await route.continue();
  });
  await page.click("#geometry-next");
  await page.fill("[name=near]", "420");
  await page.fill("[name=far]", "1100");
  release();
  await page.waitForSelector("#distribution");
  assert.equal(await page.inputValue("[name=near]"), "420");
  assert.equal(await page.inputValue("[name=far]"), "1100");
  await page.click("#sgbm-form [data-back]");
  await page.route("**/api/estimate-depth", route => route.fulfill({
    status: 400, json: { error: "Too few consistent matches." },
  }));
  await page.click('[aria-labelledby="geometry-heading"] [data-back]');
  for (const side of ["left", "right"]) {
    await page.setInputFiles("#" + side + "-file", path.join(folder, "../synthetic-far", side + ".png"));
  }
  await page.click("#pair-next");
  await page.click("#geometry-next");
  await page.getByText(/Enter both limits manually/).waitFor();
  assert.equal(await page.inputValue("[name=near]"), "");
  await page.fill("[name=near]", "500");
  await page.fill("[name=far]", "1000");
  assert.equal(await page.isEnabled("#reconstruct-calibrated"), true);
});
