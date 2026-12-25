const { test, before, after } = require("node:test");
const assert = require("node:assert/strict");
const { chromium } = require("playwright");
const { spawn } = require("node:child_process");
const { once } = require("node:events");
const path = require("node:path");

let server, browser, origin;
before(async () => {
  server = spawn(process.env.PYTHON || "python", ["-c", [
    "import http.server as h",
    "s=h.ThreadingHTTPServer(('127.0.0.1',0),h.SimpleHTTPRequestHandler)",
    "print(s.server_port,flush=True)",
    "s.serve_forever()",
  ].join("\n")], {cwd: path.join(__dirname, process.env.STEREO_ASSETS || "public")});
  origin = "http://127.0.0.1:" + (await once(server.stdout,"data"))[0].toString().trim();
  browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH,
    args: ["--use-fake-device-for-media-stream", "--use-fake-ui-for-media-stream"] });
});
after(async () => { server?.kill(); await browser?.close(); });

for (const mode of ["phone", "one", "busy", "dual", "cancel"]) {
  test("Camera preview and capture: " + mode, async t => {
    const page = await browser.newPage({ viewport: {width: 390, height: 844}, isMobile: true, hasTouch: true });
    t.after(() => page.close());
    page.setDefaultTimeout(7000);
    await page.addInitScript(mode => {
      const media = navigator.mediaDevices;
      const open = media.getUserMedia.bind(media);
      const list = media.enumerateDevices.bind(media);
      window.tracks = [];
      media.enumerateDevices = async () => {
        const real = (await list()).find(d => d.kind === "videoinput");
        return mode === "one" ? [real] : [real, {kind:"videoinput", deviceId:"second", label:"Second"}];
      };
      media.getUserMedia = async options => {
        const id = options.video.deviceId?.exact;
        if (id === "second" && mode === "busy") throw new DOMException("Busy", "NotReadableError");
        const stream = await open(mode === "dual"
          ? { video: { width: { exact: 640 }, height: { exact: 480 } } }
          : id === "second" ? { video: true } : options);
        window.tracks.push(...stream.getTracks());
        if (id && mode === "cancel") await new Promise(resolve => { window.finishOpen = resolve; });
        return stream;
      };
      const play = HTMLVideoElement.prototype.play;
      HTMLVideoElement.prototype.play = function() {
        if (!this.getClientRects().length) throw new Error("Video is hidden");
        return play.call(this);
      };
    }, mode);
    await page.goto(origin);
    await page.check('[name=source][value=cameras]');
    await page.click("#find-cameras");
    await page.waitForSelector("#start-preview:enabled");
    assert.equal(await page.inputValue("#right-camera"), "");
    if (["busy","dual"].includes(mode)) await page.selectOption("#right-camera","second");
    await page.click("#start-preview");
    if (mode === "cancel") {
      await page.waitForFunction(() => window.finishOpen);
      await page.click("#stop-preview");
      await page.evaluate(() => window.finishOpen());
    } else {
      await page.waitForSelector("#capture:enabled");
      assert.ok(await page.isVisible("#left-video"));
      assert.equal(await page.isVisible("#right-video"), mode === "dual");
      assert.ok(await page.evaluate(() => document.querySelector("#left-video").videoWidth > 0));
      await page.click("#capture");
      if (mode !== "dual") {
        assert.ok(await page.isDisabled("#pair-next"));
        await page.getByRole("button", { name: "Capture right", exact: true }).waitFor();
        await page.click("#capture");
      }
      await page.waitForSelector("#pair-next:enabled");
      for (const side of ["left","right"]) await page.waitForSelector("#" + side + "-image:visible");
    }
    await page.waitForFunction(() => window.tracks.every(t => t.readyState === "ended"));
    if (mode === "dual") {
      const first = await page.inputValue("#left-camera");
      const imageSize = await page.locator("#left-image").evaluate(image => [image.naturalWidth, image.naturalHeight]);
      const matrix = [[600, 0, 320], [0, 600, 240], [0, 0, 1]];
      const realEngine = process.env.STEREO_REAL_WASM === "1";
      const distortion = [0.15, 0, 0, 0, 0];
      const rawHashes = await page.evaluate(async () => Promise.all(["left", "right"].map(async side => {
        const bitmap = await createImageBitmap(await (await fetch(document.getElementById(side + "-image").src)).blob(),
          {colorSpaceConversion: "none"});
        const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
        const ctx = canvas.getContext("2d");
        ctx.drawImage(bitmap, 0, 0);
        bitmap.close();
        const pixels = ctx.getImageData(0, 0, canvas.width, canvas.height).data;
        return Array.from(new Uint8Array(await crypto.subtle.digest("SHA-256", pixels))).join(",");
      })));
      const calibration = {
        version: 1, units: "mm", image_size: imageSize,
        left_matrix: matrix, right_matrix: matrix, rotation: [[1, 0, 0], [0, 1, 0], [0, 0, 1]],
        left_distortion: distortion, right_distortion: distortion, translation: [-75, 0, 0],
      };
      await page.click("#pair-next");
      assert.ok(await page.isChecked('[name=geometry][value=manual]'));
      await page.check('[name=geometry][value=calibrated]');
      assert.ok(await page.isDisabled("#geometry-next"));
      await page.setInputFiles("#calibration-file", {
        name: "rig.json", mimeType: "application/json", buffer: Buffer.from(JSON.stringify(calibration)),
      });
      await page.click("#remember-calibration");
      assert.match(await page.innerText("#calibration-values"), /75.00 mm/);

      // Exercise the real worker protocol with a deterministic OpenCV module.
      if (!realEngine) await page.route("**/wasm/stereo.js", route => route.fulfill({
        contentType: "text/javascript",
        body: `export default async function () {
          let offset = 1;
          return {
            HEAPU8: new Uint8Array(2 * ${imageSize[0] * imageSize[1] * 4} + 1),
            _malloc(size) { const start = offset; offset += size; return start; },
            rectifyPair(left, right, calibration) {
              if (calibration.translation[0] !== -75 || left.width !== right.width) throw Error("Wrong inputs");
              const size = left.width * left.height * 4;
              return {
                left: new Uint8Array(size).fill(11), right: new Uint8Array(size).fill(22),
                geometry: { baseline: 75, fx: 610, fy: 610, cx: 310, cy: 230 },
              };
            },
          };
        }`,
      }));
      await page.route("**/stereo-worker.js", route => route.fulfill({
        contentType: "text/javascript",
        body: `self.onmessage = async ({data}) => {
          const {left, right, geometry} = data;
          const rawHashes = ${JSON.stringify(rawHashes)};
          const hashes = await Promise.all([left, right].map(async pixels =>
            Array.from(new Uint8Array(await crypto.subtle.digest("SHA-256", pixels))).join(",")));
          const changed = hashes.every((hash, i) => hash !== rawHashes[i]);
          const expected = ${realEngine}
            ? Math.abs(geometry.baseline - 75) < 0.000001 && geometry.fx > 600 && geometry.fy === geometry.fx
            : left[0] === 11 && right[0] === 22 && geometry.fx === 610;
          self.postMessage({ error: changed && expected
            ? "Received rectified captures" : "Received unexpected reconstruction inputs" });
        };`,
      }));
      await page.check('[name=geometry][value=manual]');
      await page.waitForSelector("#geometry-next:enabled");
      const [baseline, fx, fy, cx, cy] = await Promise.all(
        ["baseline", "fx", "fy", "cx", "cy"].map(async name => Number(await page.inputValue(`[name=${name}]`))),
      );
      assert.ok(Math.abs(baseline - 75) < 0.000001);
      if (realEngine) {
        assert.deepEqual(imageSize, [640, 480]);
        // Reference values from OpenCV 4.14 stereoRectify for the distorted 640 × 480 fixture.
        assert.ok(Math.abs(fx - 635.6646303) < 0.001);
        assert.ok(Math.abs(cx - 319.9416580) < 0.001);
        assert.ok(Math.abs(cy - 239.9549675) < 0.001);
      } else {
        assert.equal(fx, 610);
      }
      assert.equal(fx, fy);
      assert.ok(cx > 0 && cx < imageSize[0] && cy > 0 && cy < imageSize[1]);
      assert.ok(await page.isChecked("#manual-alignment"));
      await page.click("#geometry-next");
      await page.fill("[name=near]", "1000");
      await page.fill("[name=far]", "3000");
      await page.click("#reconstruct");
      await page.getByText("Received rectified captures", {exact: true}).waitFor();
      await page.locator('#sgbm-form [data-back]').click();
      await page.check('[name=geometry][value=calibrated]');

      for (const [left, right, matches] of [
        ["second", first, false],
        [first, "second", true],
        [first, "", false],
      ]) {
        await page.click("#geometry-heading ~ footer [data-back]");
        await page.selectOption("#left-camera", left);
        await page.selectOption("#right-camera", right);
        await page.click("#start-preview");
        await page.click("#capture");
        if (!right) await page.getByRole("button", { name: "Capture right", exact: true }).click();
        await page.click("#pair-next");
        assert.equal(await page.isEnabled("#geometry-next"), matches);
        assert.equal(await page.isVisible("#calibration-values"), matches);
        if (!right) {
          assert.match(await page.innerText("#calibration-camera"), /took both photos/);
          await page.check('[name=geometry][value=manual]');
          assert.equal(await page.inputValue('[name=fx]'), "");
          assert.ok(!await page.isChecked("#manual-alignment"));
        }
      }
    }
  });
}
for (const mode of ["pair", "front", "busy", "duplicate", "frozen", "denied", "lower resolution"]) {
  test("Dual rear detection: " + mode, async t => {
    const page = await browser.newPage({viewport: {width: 390, height: 844}, isMobile: true, hasTouch: true});
    t.after(() => page.close());
    page.setDefaultTimeout(15000);
    await page.addInitScript(mode => {
      const media = navigator.mediaDevices;
      const open = media.getUserMedia.bind(media);
      window.tracks = [];
      window.requests = [];
      media.enumerateDevices = async () => [
        {kind:"videoinput", deviceId:"front", label:"Front camera"},
        {kind:"videoinput", deviceId:"main", label:"Back main camera"},
        ...(mode === "front" ? [] : [{kind:"videoinput", deviceId:"wide", label:"Back ultra wide"}]),
      ];
      media.getUserMedia = async ({video}) => {
        if (mode === "denied") throw new DOMException("Denied", "NotAllowedError");
        const id = video.deviceId?.exact || "main";
        window.requests.push(id);
        if (video.facingMode?.exact !== "environment") throw new Error("Expected rear constraints");
        if (id === "wide" && (mode === "busy" || (mode === "lower resolution" && video.width.ideal > 640)))
          throw new DOMException("Camera in use", "NotReadableError");
        const stream = await open({video: {width: video.width, height: video.height}});
        const track = stream.getVideoTracks()[0];
        const settings = track.getSettings();
        track.getSettings = () => ({...settings, deviceId: mode === "duplicate" ? "main" : id, facingMode:"environment"});
        window.tracks.push(track);
        return stream;
      };
      if (mode === "frozen") HTMLVideoElement.prototype.requestVideoFrameCallback = () => 123;
    }, mode);
    await page.goto(origin);
    await page.check('[name=source][value=cameras]');
    await page.click("#dual-rear");
    if (mode === "denied") {
      await page.waitForSelector('#pair-status[data-error="true"]');
      assert.ok(await page.isEnabled("#dual-rear"));
    } else {
      await page.waitForSelector("#capture:enabled");
      const message = await page.innerText("#pair-status");
      assert.ok(!(await page.evaluate(() => window.requests)).includes("front"));
      if (mode === "pair" || mode === "lower resolution") {
        assert.match(message, /Two rear streams active/);
        assert.equal(await page.innerText("#capture"), "Capture pair");
        assert.ok(await page.isVisible("#right-video"));
        assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        await page.click("#capture");
        await page.waitForSelector("#pair-next:enabled");
      } else {
        assert.match(message, /One-camera mode/);
        assert.equal(await page.innerText("#capture"), "Capture left");
        await page.click("#stop-preview");
      }
    }
    await page.waitForFunction(() => window.tracks.every(t => t.readyState === "ended"));
  });
}
