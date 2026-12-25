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
  ].join("\n")], {cwd: path.join(__dirname,process.env.STEREO_ASSETS || "dist")});
  origin = "http://127.0.0.1:" + (await once(server.stdout,"data"))[0].toString().trim();
  browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH,
    args: ["--use-fake-device-for-media-stream", "--use-fake-ui-for-media-stream"] });
});
after(async () => { server?.kill(); await browser?.close(); });


test("Try a sample from Stereo calibration returns to Images and loads the example", async t => {
  const page = await browser.newPage();
  t.after(() => page.close());
  const fixture = path.join(__dirname, "../datasets/v2/synthetic-close");
  for (const file of ["left.png", "right.png", "calibration.json"]) {
    await page.route("**/sample/" + file, route => route.fulfill({path: path.join(fixture, file)}));
  }
  await page.goto(origin);
  await page.check('[name=source][value=cameras]');
  assert.ok(await page.isChecked('[name=geometry][value=manual]'));
  await page.check('[name=source][value=files]');
  assert.ok(await page.isChecked('[name=geometry][value=calibrated]'));
  await page.setInputFiles("#left-file", path.join(fixture, "left.png"));
  await page.setInputFiles("#right-file", path.join(fixture, "right.png"));
  await page.click("#pair-next");
  await page.click("#try-calibration-sample");
  await page.getByText("Sample ready.", {exact:false}).waitFor();
  assert.equal(await page.locator(".steps [aria-current=step]").innerText(), "Images");
  await page.click("#pair-next");
  assert.match(await page.innerText("#calibration-status"), /Built-in sample/);
  assert.ok(await page.isEnabled("#geometry-next"));
});

test("Mobile sample loads presets, reconstructs and clears on personal input", async t => {
  const page = await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true});
  t.after(() => page.close());
  const requests = [];
  await page.route("**/*", route => {
    const request = route.request();
    requests.push(new URL(request.url()).pathname);
    return request.method() === "GET" && new URL(request.url()).origin === origin ? route.continue() : route.abort();
  });
  await page.addInitScript(() => {
    navigator.mediaDevices.getUserMedia = () => { throw new Error("Unexpected camera request"); };
  });
  await page.goto(origin);
  assert.ok(!requests.some(url => url.startsWith("/sample/") || url.startsWith("/wasm/")));
  await page.route("**/sample/left.png", route => route.abort(), {times:1});
  await page.click("#try-sample");
  await page.getByText("Could not load the sample.",{exact:false}).waitFor();
  await page.route("**/sample/left.png", route => route.fulfill({status:404}), {times:1});
  await page.click("#try-sample");
  await page.getByText(/Sample files are missing.*npm --prefix v2 run build/).waitFor();
  await page.click("#try-sample");
  await page.getByText("Sample ready.",{exact:false}).waitFor();
  for (const side of ["left","right"]) {
    await page.waitForSelector("#"+side+"-image:visible");
    assert.equal(await page.inputValue("#"+side+"-file"),"");
  }
  assert.ok(!requests.some(url => url.startsWith("/wasm/")));
  await page.click("#pair-next");
  assert.match(await page.innerText("#calibration-status"), /Built-in sample/);
  await page.click("#geometry-next");
  assert.equal(await page.inputValue("[name=near]"),"500");
  assert.equal(await page.inputValue("[name=far]"),"1000");
  await page.click("#reconstruct-calibrated");
  await page.waitForSelector("#cloud-canvas:visible");
  assert.match(await page.innerText("#coverage"), /500–1000 mm/);
  await page.click("#new-pair");
  await page.setInputFiles("#left-file",path.join(__dirname,"../datasets/v2/synthetic-close/left.png"));
  assert.ok(await page.isDisabled("#pair-next"));
  await page.setInputFiles("#right-file",path.join(__dirname,"../datasets/v2/synthetic-close/right.png"));
  await page.click("#pair-next");
  assert.ok(await page.isDisabled("#geometry-next"));
});
