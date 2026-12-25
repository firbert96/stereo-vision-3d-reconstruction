const byId = (id) => document.getElementById(id);
const views = ["left", "right"].map((side) => ({
  side,
  file: byId(side + "-file"),
  device: byId(side + "-camera"),
  image: byId(side + "-image"),
  video: byId(side + "-video"),
  placeholder: byId(side + "-placeholder"),
  download: byId(side + "-download"),
  selected: null,
  captured: null,
  revision: 0,
}));

const status = byId("pair-status");
const dual = byId("dual-rear");
const phone = byId("one-camera");
const autoCamera = byId("auto-camera");
const touchCameraControls = matchMedia("(pointer: coarse)");
function showCameraRecommendation() {
  autoCamera.hidden = !touchCameraControls.matches;
}
touchCameraControls.addEventListener("change", showCameraRecommendation);
showCameraRecommendation();
let dualLive = false;
let fallback = "";
const find = byId("find-cameras");
const start = byId("start-preview");
const capture = byId("capture");
const captureControls = byId("capture-controls");
const captureLabel = byId("capture-label");
const stop = byId("stop-preview");
const activeStreams = new Set();
let live = false;
let samplePair;
export function setSamplePair(pair) {
  for (const image of samplePair || []) URL.revokeObjectURL(image.url);
  samplePair = pair;
  renderViews();
}

let previewing = false;
let cameraTask = false;
let cameraRevision = 0;
let firstFrame = null;
const single = () => !views[1].device.value;
const ready = video => {
  const track = video.srcObject?.getVideoTracks()[0];
  return track?.readyState === "live" && !track.muted && !video.paused &&
    video.readyState >= HTMLMediaElement.HAVE_CURRENT_DATA && video.videoWidth > 0;
};

function previewStatus() {
  if (!previewing || cameraTask) return;
  if (single()) {
    report(frameIssue() || (firstFrame
      ? "Move the camera to the right without turning it, then capture the right view. Keep the scene still."
      : fallback || "One camera active. Capture the left view first. Keep the scene still."));
  } else {
    const video = views[0].video;
    report(frameIssue() || (dualLive
      ? `Two rear streams active · ${video.videoWidth} × ${video.videoHeight}. Cover each lens in turn to confirm separate views. Hold still and capture the pair.`
      : "Check the left and right views, then capture the pair."));
  }
}

export function currentStereoPair() {
  if (samplePair) return samplePair;
  return views.map((view) => live ? (previewing || cameraTask ? null : view.captured) : view.selected);
}

export function cameraCalibrationContext() {
  if (!live) return { key: "files" };
  // Use the cameras that took the photos, even if the device selectors have changed.
  return views[0].captured?.cameraContext;
}

export function stereoPairIssue([left, right]) {
  if (!left || !right) return "Choose or capture a left and right image.";
  if (left.width !== right.width || left.height !== right.height) {
    return "Both stereo images must have the same dimensions.";
  }
  return "";
}

function validCameraSelection() {
  const [left, right] = views.map((view) => view.device.value);
  return left && left !== right;
}

function frameIssue() {
  const [left, right] = views.map((view) => view.video);
  if (single()) {
    if (!ready(left)) return "Waiting for the camera. If it stays blank, stop preview and try another camera.";
    if (firstFrame && (left.videoWidth !== firstFrame.width || left.videoHeight !== firstFrame.height))
      return "The phone orientation changed. Return to the original orientation or restart preview.";
    return "";
  }
  if (!ready(left) || !ready(right)) {
    return "Wait for both camera previews to show an image.";
  }
  if (left.videoWidth !== right.videoWidth || left.videoHeight !== right.videoHeight) {
    return "Camera frame sizes differ. Use cameras that provide the same resolution.";
  }
  return "";
}

function report(message, error = false) {
  status.textContent = message;
  status.dataset.error = String(error);
}

function renderViews() {
  for (const view of views) {
    const still = samplePair?.[view.side === "left" ? 0 : 1] || (live ? view.captured : view.selected);
    view.video.hidden = !previewing || !view.video.srcObject;
    view.placeholder.textContent = previewing ? (single() ? "Use the live view for both photos" : "Starting camera…") : "No " + view.side + " image";
    view.image.hidden = previewing || !still;
    view.placeholder.hidden = previewing ? !view.video.hidden : Boolean(still);
    if (still) view.image.src = still.url;
    else view.image.removeAttribute("src");
    view.download.hidden = !live || !view.captured;
    if (view.captured) view.download.href = view.captured.url;
    else view.download.removeAttribute("href");
  }
  views[1].video.closest("article").hidden = previewing && single();
  views[0].video.closest("article").querySelector("h3").textContent =
    previewing && firstFrame ? "Right view" : "Left view";
  dual.disabled = cameraTask || previewing;
  phone.disabled = dual.disabled;
  autoCamera.disabled = dual.disabled;
  views[0].video.closest(".views").classList.toggle("dual-live", previewing && !single());
  find.disabled = cameraTask || previewing;
  start.disabled = cameraTask || previewing || !validCameraSelection();
  captureControls.hidden = !previewing;
  const statusContainer = previewing ? captureControls : byId("camera-controls");
  if (live && status.parentElement !== statusContainer) statusContainer.append(status);
  captureLabel.textContent = previewing && single() ? (firstFrame ? "Capture right" : "Capture left") : "Capture pair";
  capture.disabled = cameraTask || !previewing || Boolean(frameIssue());
  stop.disabled = !previewing;
  for (const view of views) {
    view.device.disabled = cameraTask || previewing || view.device.options.length === 0;
  }
  document.dispatchEvent(new Event("stereo-pair-change"));
}

function reportPair() {
  const [left, right] = views.map((view) => live ? view.captured : view.selected);
  if (!left || !right) {
    if (live) report(autoCamera.hidden
      ? "Choose One camera for two photos, Dual rear cameras to try a fixed phone pair, or Find cameras to select a rig."
      : "Auto camera checks whether two rear lenses can run together and starts the preview.");
    else if (left || right) report("Select the " + (left ? "right" : "left") + " image.");
    else report("Select a left and right image.");
  } else if (left.width !== right.width || left.height !== right.height) {
    report("Image sizes differ. Both views must have the same width and height.", true);
  } else {
    report((live ? "Pair captured" : "Pair ready") + " · " + left.width + " × " + left.height + " px");
  }
}

function replaceStill(view, key, still = null) {
  if (view[key]) URL.revokeObjectURL(view[key].url);
  view[key] = still;
}

for (const view of views) {
  view.device.addEventListener("change", () => {
    renderViews();
    if (!previewing) {
      report(validCameraSelection() ? "Start preview to check the camera view." : "Select different cameras or use one camera.");
    }
  });
  for (const type of ["loadeddata", "resize", "playing", "pause"]) {
    view.video.addEventListener(type, () => {
      if (!previewing) return;
      renderViews();
      previewStatus();
    });
  }
  view.file.addEventListener("change", async () => {
    const revision = ++view.revision;
    replaceStill(view, "selected");
    renderViews();
    const file = view.file.files[0];
    if (!file) {
      reportPair();
      return;
    }
    const url = URL.createObjectURL(file);
    const image = new Image();
    image.src = url;
    try {
      await image.decode();
      if (revision !== view.revision) return;
      view.selected = { url, blob: file, width: image.naturalWidth, height: image.naturalHeight };
      renderViews();
      if (!live) reportPair();
    } catch {
      if (!live && revision === view.revision) report("Could not open the " + view.side + " image.", true);
    } finally {
      if (view.selected?.url !== url) URL.revokeObjectURL(url);
    }
  });
}

function release(stream) {
  for (const track of stream.getTracks()) track.stop();
  activeStreams.delete(stream);
}

function clearStreams() {
  for (const stream of activeStreams) release(stream);
  for (const view of views) view.video.srcObject = null;
}

function closePreview() {
  cameraRevision++;
  cameraTask = false;
  firstFrame = null;
  previewing = false;
  dualLive = false;
  fallback = "";
  clearStreams();
  renderViews();
}

function cameraError(error) {
  const messages = {
    NotAllowedError: "Camera permission was denied. Allow camera access in your browser and try again.",
    NotFoundError: "A selected camera is unavailable. Reconnect it and find cameras again.",
    NotReadableError: "A camera could not start. Close other apps using it and try again.",
    OverconstrainedError: "A selected camera is unavailable. Find cameras again.",
  };
  return messages[error.name] || error.message || "Camera access failed.";
}

async function runCameraTask(task) {
  cameraTask = true;
  const revision = cameraRevision;
  renderViews();
  try {
    await task(() => live && revision === cameraRevision);
  } catch (error) {
    if (live && revision === cameraRevision) {
      closePreview();
      report(cameraError(error), true);
    }
  } finally {
    if (revision === cameraRevision) {
      cameraTask = false;
      renderViews();
      previewStatus();
    }
  }
}

find.addEventListener("click", () => runCameraTask(discover));
async function discover(current, rearOnly = false) {
  if (!navigator.mediaDevices?.getUserMedia) {
    throw new Error("Camera access requires HTTPS or localhost and a browser with camera support.");
  }
  report("Waiting for camera permission…");
  const permissionStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: rearOnly ? { exact: "environment" } : { ideal: "environment" } }, audio: false });
  try {
    if (!current()) return;
    const cameras = (await navigator.mediaDevices.enumerateDevices())
      .filter((device) => device.kind === "videoinput" && device.deviceId);
    if (!current()) return;
    const preferred = permissionStream.getVideoTracks()[0].getSettings().deviceId;
    const phone = matchMedia("(pointer: coarse)").matches;
    for (const [index, view] of views.entries()) {
      const configured = view.device.options.length > 0;

      const previous = view.device.value;
      view.device.replaceChildren(...cameras.map((device, position) =>
        new Option(device.label || "Camera " + (position + 1), device.deviceId)));
      if (index === 1) view.device.add(new Option("Use left camera for both photos", ""));
      const previousValid = configured && [...view.device.options].some(o => o.value === previous);
      const first = cameras.find(c => c.deviceId === preferred) || cameras[0];
      const second = cameras.find(c => c.deviceId !== views[0].device.value);
      view.device.value = previousValid ? previous : (index ? (phone ? "" : second?.deviceId) : first?.deviceId) || "";
    }
    report(!cameras.length ? "No camera found. Check browser permissions." :
      single() ? "Start preview to take two photos with one camera." : "Select the left and right cameras, then start preview.", !cameras.length);
    return { cameras, preferred };
  } finally {
    release(permissionStream);
  }
}

start.addEventListener("click", () => runCameraTask(async (current) => {
  if (views[0].device.value === views[1].device.value) {
    report("Select two different cameras.", true);
    return;
  }
  previewing = true;
  renderViews();
  report("Starting camera preview…");
  if (matchMedia("(max-width: 600px)").matches)
    byId("camera-controls").querySelector(".actions").scrollIntoView({ block: "start" });
  await openCamera(views[0], current);
  if (!current() || single()) return;
  try {
    await openCamera(views[1], current);
    if (!current()) return;
    if (!ready(views[0].video)) throw new Error("Camera interrupted");
  } catch {
    if (!current()) return;
    views[1].device.value = "";
    const right = views[1].video;
    if (right.srcObject) release(right.srcObject);
    right.srcObject = null;
    if (!ready(views[0].video)) {
      release(views[0].video.srcObject);
      await openCamera(views[0], current);
    }
  }
}));

async function openCamera(view, current, rearWidth = 0) {
  let timer;
  let expired = false;
  const attempt = async () => {
    const stream = await navigator.mediaDevices.getUserMedia({
      video: {
        deviceId: { exact: view.device.value },
        ...(rearWidth ? { facingMode: { exact: "environment" } } : {}),
        width: { ideal: rearWidth || 1280 }, height: { ideal: rearWidth === 640 ? 480 : 720 },
      },
      audio: false,
    });
    if (expired || !current()) return release(stream);
    activeStreams.add(stream);
    const track = stream.getVideoTracks()[0];
    if (rearWidth) {
      const settings = track.getSettings();
      if ((settings.deviceId && settings.deviceId !== view.device.value) ||
          (settings.facingMode ? settings.facingMode !== "environment" : !rearLabel.test(track.label))) {
        throw new Error("Could not confirm a rear camera.");
      }
    }
    const video = view.video;
    video.muted = true;
    video.playsInline = true;
    video.srcObject = stream;
    renderViews(); // Mobile browsers can defer playback until the video is visible.
    for (const event of ["mute", "unmute", "ended"]) {
      track.addEventListener(event, () => {
        if (!current() || video.srcObject !== stream || cameraTask) return;
        if (track.readyState === "ended") {
          closePreview();
          report("Camera disconnected. Try one camera for both photos.", true);
        } else {
          renderViews();
          previewStatus();
        }
      });
    }
    await video.play();
    if (current() && !expired && !ready(video)) throw new Error("No camera frames. Try a different camera.");
  };
  try {
    await Promise.race([attempt(), new Promise((_, reject) => {
      timer = setTimeout(() => {
        expired = true;
        reject(new Error("Camera timed out. Close other camera apps and try again."));
      }, rearWidth ? 4500 : 10000);
    })]);
  } finally {
    clearTimeout(timer);
  }
}

const rearLabel = /back|rear|environment|belakang/i;

// Verify frames arriving after the second stream opened. Some devices leave
// the first track live but frozen when another lens takes over.
async function checkFrames(current) {
  const videos = views.map(view => view.video);
  const starts = videos.map(video => video.getVideoPlaybackQuality?.().totalVideoFrames);
  const ticks = [0, 0];
  const until = performance.now() + 2500;
  const handles = videos.map((video, i) => {
    if (!video.requestVideoFrameCallback) return null;
    function frame() {
      if (++ticks[i] < 3) handles[i] = video.requestVideoFrameCallback(frame);
    }
    return video.requestVideoFrameCallback(frame);
  });
  try {
    while (current() && performance.now() < until) {
      await new Promise(resolve => setTimeout(resolve, 80));
      if (!current()) return;
      if (videos.every((video, i) => ready(video) && (handles[i] !== null
        ? ticks[i] >= 3 : video.getVideoPlaybackQuality?.().totalVideoFrames >= starts[i] + 3))) {
        if (frameIssue()) throw new Error(frameIssue());
        return;
      }
    }
    if (current()) throw new Error("Both cameras must keep sending frames.");
  } finally {
    videos.forEach((video, i) => {
      if (handles[i] !== null) video.cancelVideoFrameCallback(handles[i]);
    });
  }
}

phone.addEventListener("click", () => runCameraTask(current => startOneCamera(current)));

async function startOneCamera(current, reason = "") {
  previewing = true;
  renderViews();
  const result = await discover(current);
  if (!result || !current()) return;
  if (!views[0].device.value) throw new Error("No camera found. Check browser permissions.");
  if (reason && result.preferred) {
    const preferred = result.cameras.find(device => device.deviceId === result.preferred);
    if (preferred) views[0].device.value = preferred.deviceId;
  }
  views[1].device.value = "";
  if (reason) fallback = reason + " One-camera mode active. Capture left, then move right for the second photo.";
  report("Starting camera preview…");
  await openCamera(views[0], current);
}

dual.addEventListener("click", () => runCameraTask(current => startRearCameras(current, false)));
autoCamera.addEventListener("click", () => runCameraTask(current => startRearCameras(current, true)));

async function startRearCameras(current, automatic) {
  previewing = true;
  renderViews();
  byId("camera-controls").querySelector(".actions").scrollIntoView({ block: "start" });
  let result;
  try {
    result = await discover(current, true);
  } catch (error) {
    if (!current()) return;
    if (!automatic || !["NotFoundError", "OverconstrainedError"].includes(error.name)) throw error;
    return startOneCamera(current, "The browser could not select rear lenses automatically.");
  }
  if (!result || !current()) return;
  const { cameras, preferred } = result;
  const rank = c => c.deviceId === preferred ? 0 : /ultra.?wide/i.test(c.label) ? 1 :
    rearLabel.test(c.label) ? 2 : 3;
  const devices = cameras.filter(c => !/front|selfie|user facing|depan/i.test(c.label))
    .sort((a,b) => rank(a) - rank(b));
  if (!devices.length) {
    if (automatic) return startOneCamera(current, "No separate rear lenses were available.");
    throw new Error("No rear camera identified. Try Find cameras.");
  }
  const pairs = [];
  for (const [i, a] of devices.entries()) {
    for (const b of devices.slice(i + 1)) {
      if (a.deviceId !== b.deviceId) pairs.push([a, b]);
    }
  }
  const attempts = pairs.slice(0, 4).map(pair => [pair, 1280]);
  if (pairs.length) attempts.push([pairs[0], 640]);
  let failed = "The browser exposed only one possible rear camera.";
  for (const [i, [pair, width]] of attempts.entries()) {
    if (!current()) return;
    views.forEach((view, j) => { view.device.value = pair[j].deviceId; });
    report(`Checking rear cameras · attempt ${i+1} of ${attempts.length}…`);
    try {
      for (const view of views) {
        await openCamera(view, current, width);
        if (!current()) return;
      }
      await checkFrames(current);
      if (current()) dualLive = true;
      return;
    } catch (error) {
      if (!current()) return;
      clearStreams();
      if (error.name === "NotAllowedError") throw error;
      failed = "No tested rear pair produced two live views of the same size.";
    }
  }
  views[0].device.value = devices[0].deviceId;
  views[1].device.value = "";
  fallback = failed + " One-camera mode active. Capture left, then move right for the second photo.";
  await openCamera(views[0], current, 1280);
}

function snapshot(video) {
  const canvas = document.createElement("canvas");
  canvas.width = video.videoWidth;
  canvas.height = video.videoHeight;
  canvas.getContext("2d").drawImage(video, 0, 0);
  return new Promise((resolve, reject) => {
    canvas.toBlob((blob) => {
      if (blob) resolve({ blob, width: canvas.width, height: canvas.height });
      else reject(new Error("Could not save the captured frame."));
    }, "image/png");
  });
}

capture.addEventListener("click", () => runCameraTask(async (current) => {
  report("Capturing…");
  if (dualLive) {
    await checkFrames(current);
    if (!current()) return;
  }
  const issue = frameIssue();
  if (issue) {
    report(issue, true);
    return;
  }
  if (single() && !firstFrame) {
    const frame = await snapshot(views[0].video);
    if (current()) firstFrame = frame;
    return;
  }
  const frames = single() ? [firstFrame, await snapshot(views[0].video)]
    : await Promise.all(views.map((view) => snapshot(view.video)));
  if (!current()) return;
  const devices = (single() ? views.slice(0, 1) : views).map(view => ({
    id: view.device.value,
    label: view.device.selectedOptions[0].textContent,
  }));
  const [left, right] = frames;
  const key = devices.length === 2 && left.width === right.width && left.height === right.height
    ? "stereo-calibration:" + JSON.stringify([devices[0].id, devices[1].id, left.width, left.height])
    : Symbol();
  const cameraContext = { key, devices };
  for (const [index, view] of views.entries()) {
    const { blob, width, height } = frames[index];
    replaceStill(view, "captured", { url: URL.createObjectURL(blob), blob, width, height, cameraContext });
  }
  closePreview();
  reportPair();
  byId("pair-next").focus({ preventScroll: true });
}));

stop.addEventListener("click", () => {
  closePreview();
  if (views.every((view) => view.captured)) reportPair();
  else report("Preview stopped. Start preview to capture a pair.");
});

for (const option of document.querySelectorAll('[name="source"]')) {
  option.addEventListener("change", () => {
    live = option.value === "cameras";
    if (!live) closePreview();
    // Keep startup errors and capture instructions next to the buttons on phones.
    if (live) byId("camera-controls").append(status);
    else views[0].video.closest(".views").after(status);
    byId("file-help").hidden = live;
    byId("camera-controls").hidden = !live;
    for (const input of [byId("left-file"), byId("right-file")]) input.closest("label").hidden = live;
    for (const control of document.querySelectorAll(".device-control")) control.hidden = !live;
    renderViews();
    reportPair();
  });
}

for (const option of document.querySelectorAll('[name="geometry"]')) {
  option.addEventListener("change", () => {
    const manual = option.value === "manual";
    byId("manual-help").hidden = !manual;
    byId("calibration-help").hidden = manual;
  });
}

byId("open-viewer").addEventListener("click", closePreview);
window.addEventListener("pagehide", closePreview);
