import { stereoApiOrigin } from "./api-config.js";
import { currentStereoPair } from "./app.js";
import { showReconstruction } from "./viewer.js";

const loadFile = document.getElementById("calibration-file");
const calibrationForm = document.getElementById("calibration-form");
const calibrationStatus = document.getElementById("calibration-status");
const download = document.getElementById("download-calibration");
const pairs = document.getElementById("calibration-pairs");
const calibrate = calibrationForm.querySelector("button[type=submit]");
const calibrationReadiness = document.getElementById("calibration-readiness");
const form = document.getElementById("sgbm-form");
const run = document.getElementById("reconstruct-calibrated");
const cancel = document.getElementById("cancel-calibrated");
const status = document.getElementById("sgbm-status");
const readiness = document.getElementById("sgbm-readiness");
let calibration;
let active;
let calibrating = false;

function report(element, message, error = false) {
  element.textContent = message;
  element.dataset.error = String(error);
}

async function send(path, data, signal) {
  let response;
  try {
    response = await fetch(stereoApiOrigin.replace(/\/$/, "") + "/api/" + path, { method: "POST", body: data, signal });
  } catch (error) {
    if (error.name === "AbortError") throw error;
    throw new Error("Could not reach the OpenCV service. Check that it is running and allows this frontend origin.");
  }
  if (!response.ok) {
    const result = await response.json().catch(() => null);
    throw new Error(result?.error || "The OpenCV service did not accept the request. Check the API configuration.");
  }
  return response;
}

function useCalibration(value) {
  if (value?.version !== 1 || value.units !== "mm" || !Array.isArray(value.image_size)
      || value.image_size.length !== 2 || !value.image_size.every((size) => Number.isInteger(size) && size > 0)) {
    throw new Error("Choose a version 1 stereo calibration JSON in millimeters.");
  }
  for (const name of ["left_matrix", "right_matrix", "rotation"]) {
    const matrix = value[name];
    if (!Array.isArray(matrix) || matrix.length !== 3
        || !matrix.every((row) => Array.isArray(row) && row.length === 3 && row.every(Number.isFinite))) {
      throw new Error("Calibration JSON contains an invalid " + name + ".");
    }
  }
  for (const name of ["left_distortion", "right_distortion", "translation"]) {
    const vector = value[name];
    const lengths = name === "translation" ? [3] : [4, 5, 8, 12, 14];
    if (!Array.isArray(vector) || !lengths.includes(vector.length) || !vector.every(Number.isFinite)) {
      throw new Error("Calibration JSON contains an invalid " + name + ".");
    }
  }
  calibration = value;
  download.hidden = false;
  let message = "Calibration loaded · " + value.image_size.join(" × ") + " px.";
  if (Number.isFinite(value.rms_px?.stereo)) {
    message += " Stereo reprojection RMS " + value.rms_px.stereo.toFixed(2) + " px.";
  }
  if (value.skipped_pairs?.length) message += " Skipped pairs " + value.skipped_pairs.join(", ") + ".";
  report(calibrationStatus, message);
}

loadFile.addEventListener("change", async () => {
  const file = loadFile.files[0];
  if (!file) return;
  loadFile.value = "";
  loadFile.disabled = true;
  syncReadiness();
  try {
    if (file.size > 128 * 1024) throw new Error("Calibration JSON must be smaller than 128 KiB.");
    useCalibration(JSON.parse(await file.text()));
  } catch (error) {
    report(calibrationStatus, error.message + (calibration ? " Previous calibration remains loaded." : ""), true);
  } finally {
    loadFile.disabled = false;
    syncReadiness();
  }
});

download.addEventListener("click", () => {
  const url = URL.createObjectURL(new Blob([JSON.stringify(calibration, null, 2)], { type: "application/json" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = "stereo-calibration.json";
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
});

function orderedFiles(side) {
  return [...calibrationForm.elements.namedItem(side).files]
    .sort((a, b) => a.name.localeCompare(b.name, undefined, { numeric: true }));
}

function calibrationIssue() {
  const left = calibrationForm.elements.namedItem("left").files.length;
  const right = calibrationForm.elements.namedItem("right").files.length;
  if (left < 10 || left > 30 || left !== right) return "Select 10 to 30 matching left and right checkerboard pairs.";
  if (!calibrationForm.matches(":valid")) return "Enter the inner-corner counts and measured square size.";
  if (calibrationForm.elements.columns.valueAsNumber === calibrationForm.elements.rows.valueAsNumber) {
    return "Use a rectangular checkerboard with different counts across and down.";
  }
  return "";
}

function calibratedIssue(pair) {
  if (loadFile.disabled) return "Wait for calibration to finish loading.";
  if (!calibration) return "Load or create a stereo calibration.";
  const [left, right] = pair;
  if (!left || !right) return "Choose or capture a left and right image.";
  const [width, height] = calibration.image_size;
  if (pair.some((image) => image.width !== width || image.height !== height)) {
    return `Selected left image is ${left.width} × ${left.height} px and right image is ${right.width} × ${right.height} px. Both must match the calibration resolution of ${width} × ${height} px.`;
  }
  const near = form.elements.near.valueAsNumber;
  const far = form.elements.far.valueAsNumber;
  if (!form.matches(":valid") || !(near > 0 && far > near)) {
    return "Enter a positive near depth and a far depth greater than it.";
  }
  return "";
}

function syncReadiness() {
  const calibrationBlocker = calibrationIssue();
  calibrate.disabled = Boolean(calibrating || loadFile.disabled || calibrationBlocker);
  calibrationReadiness.textContent = calibrationBlocker || "Ready to calibrate.";
  const blocker = calibratedIssue(currentStereoPair());
  run.disabled = Boolean(active || blocker);
  readiness.textContent = blocker || "Ready to reconstruct.";
}

calibrationForm.addEventListener("change", () => {
  const left = orderedFiles("left");
  const right = orderedFiles("right");
  pairs.replaceChildren();
  for (let index = 0; index < Math.max(left.length, right.length); index++) {
    const item = document.createElement("li");
    item.textContent = (left[index]?.name || "Missing left image") + " ↔ " + (right[index]?.name || "Missing right image");
    pairs.append(item);
  }
  syncReadiness();
});
calibrationForm.addEventListener("input", syncReadiness);
form.addEventListener("input", syncReadiness);
form.addEventListener("change", syncReadiness);

calibrationForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (calibrating || loadFile.disabled) return;
  const issue = calibrationIssue();
  if (issue) {
    report(calibrationStatus, issue, true);
    return;
  }
  const left = orderedFiles("left");
  const right = orderedFiles("right");
  const data = new FormData(calibrationForm);
  data.delete("left");
  data.delete("right");
  for (const file of left) data.append("left", file);
  for (const file of right) data.append("right", file);
  calibrating = true;
  loadFile.disabled = true;
  syncReadiness();
  report(calibrationStatus, "Detecting checkerboards and calibrating the rig…");
  try {
    useCalibration(await (await send("calibrate", data)).json());
  } catch (error) {
    report(calibrationStatus, error.message + (calibration ? " Previous calibration remains loaded." : ""), true);
  } finally {
    calibrating = false;
    loadFile.disabled = false;
    syncReadiness();
  }
});

function finish(controller) {
  if (active?.controller !== controller) return;
  active = null;
  cancel.hidden = true;
  syncReadiness();
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (active) return;
  const pair = currentStereoPair();
  const issue = calibratedIssue(pair);
  if (issue) {
    report(status, issue, true);
    return;
  }
  const [left, right] = pair;
  const data = new FormData(form);
  data.append("calibration", JSON.stringify(calibration));
  data.append("left", left.blob, "left");
  data.append("right", right.blob, "right");
  const controller = new AbortController();
  active = { controller, pair };
  run.disabled = true;
  cancel.hidden = false;
  report(status, "Rectifying images and matching with StereoSGBM…");
  try {
    const response = await send("reconstruct", data, controller.signal);
    const coverage = Number.parseFloat(response.headers.get("X-Valid-Depth-Coverage"));
    const buffer = await response.arrayBuffer();
    if (active?.controller !== controller) return;
    if (!buffer.byteLength || buffer.byteLength % 24 || !Number.isFinite(coverage) || coverage <= 0 || coverage > 1) {
      throw new Error("The OpenCV service returned an invalid point cloud.");
    }
    showReconstruction(new Float32Array(buffer), "OpenCV StereoSGBM reconstruction");
    report(status, "Reconstruction shown below · " + (100 * coverage).toFixed(1) + "% valid depth coverage.");
    document.getElementById("viewer-heading").scrollIntoView({ block: "start" });
  } catch (error) {
    if (active?.controller === controller) report(status, error.message, true);
  } finally {
    finish(controller);
  }
});

function cancelCalibrated() {
  if (!active) return;
  active.controller.abort();
  finish(active.controller);
  report(status, "Reconstruction request canceled.");
}

cancel.addEventListener("click", cancelCalibrated);
document.addEventListener("stereo-pair-change", () => {
  if (active && currentStereoPair().some((image, index) => image !== active.pair[index])) cancelCalibrated();
  syncReadiness();
});
for (const option of document.querySelectorAll('[name="geometry"], [name="source"], #left-file, #right-file, #calibration-file')) {
  option.addEventListener("change", cancelCalibrated);
}
syncReadiness();
