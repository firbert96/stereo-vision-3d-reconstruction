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
const find = byId("find-cameras");
const start = byId("start-preview");
const capture = byId("capture");
const stop = byId("stop-preview");
const activeStreams = new Set();
let live = false;
let previewing = false;
let cameraTask = false;
let cameraRevision = 0;

export function currentStereoPair() {
  return views.map((view) => live ? (previewing || cameraTask ? null : view.captured) : view.selected);
}

export function stereoPairIssue([left, right]) {
  if (!left || !right) return "Choose or capture a left and right image.";
  if (left.width !== right.width || left.height !== right.height) {
    return "Both stereo images must have the same dimensions.";
  }
  return "";
}

function distinctCameras() {
  const [left, right] = views.map((view) => view.device.value);
  return left && right && left !== right;
}

function frameIssue() {
  const [left, right] = views.map((view) => view.video);
  if ([left, right].some((video) => video.readyState < HTMLMediaElement.HAVE_CURRENT_DATA || !video.videoWidth)) {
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
    const still = live ? view.captured : view.selected;
    view.video.hidden = !previewing;
    view.image.hidden = previewing || !still;
    view.placeholder.hidden = previewing || Boolean(still);
    if (still) view.image.src = still.url;
    else view.image.removeAttribute("src");
    view.download.hidden = !live || !view.captured;
    if (view.captured) view.download.href = view.captured.url;
    else view.download.removeAttribute("href");
  }
  find.disabled = cameraTask || previewing;
  start.disabled = cameraTask || previewing || !distinctCameras();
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
    if (live) report("Find cameras to start a live preview.");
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
      report(distinctCameras() ? "Start preview to check both cameras." : "Select two different cameras.");
    }
  });
  for (const type of ["loadeddata", "resize"]) {
    view.video.addEventListener(type, () => {
      if (!previewing) return;
      renderViews();
      report(frameIssue() || "Check the left and right views, then capture the pair.");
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

function closePreview() {
  cameraRevision++;
  previewing = false;
  for (const stream of activeStreams) release(stream);
  for (const view of views) view.video.srcObject = null;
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
    cameraTask = false;
    renderViews();
  }
}

find.addEventListener("click", () => runCameraTask(async (current) => {
  if (!navigator.mediaDevices?.getUserMedia) {
    throw new Error("Camera access requires HTTPS or localhost and a browser with camera support.");
  }
  report("Waiting for camera permission…");
  const permissionStream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
  try {
    if (!current()) return;
    const cameras = (await navigator.mediaDevices.enumerateDevices())
      .filter((device) => device.kind === "videoinput" && device.deviceId);
    if (!current()) return;
    for (const [index, view] of views.entries()) {
      const previous = view.device.value;
      view.device.replaceChildren(...cameras.map((device, position) =>
        new Option(device.label || "Camera " + (position + 1), device.deviceId)));
      view.device.value = cameras.some((device) => device.deviceId === previous)
        ? previous : cameras[index]?.deviceId || "";
    }
    report(cameras.length < 2 ? "Connect two cameras and try again." : "Select the left and right cameras, then start preview.", cameras.length < 2);
  } finally {
    release(permissionStream);
  }
}));

start.addEventListener("click", () => runCameraTask(async (current) => {
  if (views[0].device.value === views[1].device.value) {
    report("Select two different cameras.", true);
    return;
  }
  report("Starting camera previews…");
  for (const view of views) {
    const stream = await navigator.mediaDevices.getUserMedia({
      video: { deviceId: { exact: view.device.value }, width: { ideal: 1280 }, height: { ideal: 720 } },
      audio: false,
    });
    if (!current()) {
      release(stream);
      return;
    }
    activeStreams.add(stream);
    stream.getVideoTracks()[0].addEventListener("ended", () => {
      if (!current()) return;
      closePreview();
      report("A camera disconnected. Find cameras again.", true);
    }, { once: true });
    view.video.srcObject = stream;
    await view.video.play();
    if (!current()) return;
  }
  previewing = true;
  report(frameIssue() || "Check the left and right views, then capture the pair.");
}));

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
  const issue = frameIssue();
  if (issue) {
    report(issue, true);
    return;
  }
  const frames = await Promise.all(views.map((view) => snapshot(view.video)));
  if (!current()) return;
  for (const [index, view] of views.entries()) {
    const { blob, width, height } = frames[index];
    replaceStill(view, "captured", { url: URL.createObjectURL(blob), blob, width, height });
  }
  closePreview();
  reportPair();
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

window.addEventListener("pagehide", closePreview);
