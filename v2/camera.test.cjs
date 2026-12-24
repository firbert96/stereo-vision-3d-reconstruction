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
        const stream = await open(id === "second" ? { video: true } : options);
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
        assert.equal(await page.innerText("#capture"), "Capture right");
        await page.click("#capture");
      }
      await page.waitForSelector("#pair-next:enabled");
      for (const side of ["left","right"]) await page.waitForSelector("#" + side + "-image:visible");
    }
    await page.waitForFunction(() => window.tracks.every(t => t.readyState === "ended"));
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
