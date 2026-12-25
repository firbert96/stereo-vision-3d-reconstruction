import { runStereo, StereoStartupError } from "./wasm-client.js";
import { currentStereoPair, cameraCalibrationContext } from "./app.js";
import { showReconstruction } from "./viewer.js";

const loadFile = document.getElementById("calibration-file");
const calibrationForm = document.getElementById("calibration-form");
const calibrationStatus = document.getElementById("calibration-status");
const download = document.getElementById("download-calibration");
const remember = document.getElementById("remember-calibration");
const cameraInfo = document.getElementById("calibration-camera");
const values = document.getElementById("calibration-values");
const pairs = document.getElementById("calibration-pairs");
const calibrate = calibrationForm.querySelector("button[type=submit]");
const calibrationReadiness = document.getElementById("calibration-readiness");
const form = document.getElementById("sgbm-form");
const run = document.getElementById("reconstruct-calibrated");
const cancel = document.getElementById("cancel-calibrated");
const status = document.getElementById("sgbm-status");
const readiness = document.getElementById("sgbm-readiness");
let calibration;
let contextKey = "files";
let fileCalibration;
let active;
let calibrating = false;

function report(element, message, error = false) {
  element.textContent = message;
  element.dataset.error = String(error);
}

export function useCalibration(value, filename) {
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
  if (contextKey === "files") fileCalibration = value;
  renderCalibration();
  let message = (filename ? "Loaded " + filename : "Calibration created")
    + " · " + value.image_size.join(" × ") + " px.";
  if (Number.isFinite(value.rms_px?.stereo)) {
    message += " Stereo reprojection RMS " + value.rms_px.stereo.toFixed(2) + " px.";
  }
  if (value.skipped_pairs?.length) message += " Skipped pairs " + value.skipped_pairs.join(", ") + ".";
  report(calibrationStatus, message);
}

function renderCalibration() {
  download.hidden = !calibration;
  values.hidden = !calibration;
  if (!calibration) return;
  const format = number => number.toFixed(2);
  const intrinsics = ([[fx, , cx], [, fy, cy]]) =>
    `fx ${format(fx)}, fy ${format(fy)}, cx ${format(cx)}, cy ${format(cy)}`;
  values.textContent = `Camera separation ${format(Math.hypot(...calibration.translation))} mm. `
    + `Left lens (px) ${intrinsics(calibration.left_matrix)}. Right lens (px) ${intrinsics(calibration.right_matrix)}.`;
}

function syncCameraCalibration() {
  const context = cameraCalibrationContext();
  if (context?.key !== contextKey) {
    if (contextKey === "files") fileCalibration = calibration;
    contextKey = context?.key;
    calibration = undefined;
    loadFile.value = "";
    report(calibrationStatus, "");
    if (contextKey === "files" && fileCalibration) {
      useCalibration(fileCalibration, "image-file calibration");
    } else if (context?.devices?.length === 2 && typeof contextKey === "string") {
      try {
        const saved = localStorage.getItem(contextKey);
        if (saved) {
          useCalibration(JSON.parse(saved), "saved camera calibration");
        }
      } catch {
        report(calibrationStatus, "Could not load the saved calibration. Load a matching calibration JSON.", true);
      }
    }
    renderCalibration();
  }
  cameraInfo.hidden = !context?.devices;
  if (context?.devices?.length === 1) {
    cameraInfo.textContent = `${context.devices[0].label} took both photos. Moving the camera changes the stereo geometry. Use a calibration for these exact positions, or enter measured values for a rectified pair.`;
  } else if (context?.devices?.length === 2) {
    const [left, right] = context.devices;
    cameraInfo.textContent = `Left: ${left.label}. Right: ${right.label}. Load or create a calibration for this setup to remember it in this browser. Recalibrate if the mounting or lens settings change.`;
  }
  remember.hidden = !context?.devices || typeof contextKey !== "string" || Boolean(calibrationIssueForPair(currentStereoPair()));
}

remember.addEventListener("click", () => {
  if (remember.hidden || calibrationIssueForPair(currentStereoPair())) return;
  try {
    localStorage.setItem(contextKey, JSON.stringify(calibration));
    report(calibrationStatus, "Calibration saved for these cameras and resolution in this browser.");
    document.dispatchEvent(new Event("calibration-change"));
  } catch {
    report(calibrationStatus, "Could not save in this browser. Download the calibration JSON to reuse it.", true);
  }
});

export function clearSampleCalibration(value) {
  if (calibration !== value) return;
  calibration = undefined;
  if (fileCalibration === value) fileCalibration = undefined;
  renderCalibration();
  report(calibrationStatus, "");
  document.dispatchEvent(new Event("calibration-change"));
  syncReadiness();
}

loadFile.addEventListener("change", async () => {
  const file = loadFile.files[0];
  if (!file) return;
  const scope = contextKey;
  loadFile.disabled = true;
  syncReadiness();
  try {
    if (file.size > 128 * 1024) throw new Error("Calibration JSON must be smaller than 128 KiB.");
    const value = JSON.parse(await file.text());
    if (scope === contextKey) useCalibration(value, file.name);
  } catch (error) {
    loadFile.value = "";
    if (scope === contextKey) report(calibrationStatus, error.message + (calibration ? " Previous calibration remains loaded." : ""), true);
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

export function calibrationIssueForPair(pair) {
  if (loadFile.disabled) return "Wait for calibration to finish loading.";
  if (!calibration) return "Load or create a stereo calibration.";
  const [left, right] = pair;
  if (!left || !right) return "Choose or capture a left and right image.";
  const [width, height] = calibration.image_size;
  if (pair.some((image) => image.width !== width || image.height !== height)) {
    return `Selected left image is ${left.width} × ${left.height} px and right image is ${right.width} × ${right.height} px. Both must match the calibration resolution of ${width} × ${height} px.`;
  }
  return "";
}

export function savedPhoneLens(device, width, height) {
  const prefix = "stereo-calibration:";
  try {
    for (let index = 0; index < localStorage.length; index++) {
      const key = localStorage.key(index);
      if (!key?.startsWith(prefix)) continue;
      const [left, right, w, h] = JSON.parse(key.slice(prefix.length));
      if (w !== width || h !== height || (device.id !== left && device.id !== right)) continue;
      const data = JSON.parse(localStorage.getItem(key));
      const side = device.id === left ? "left" : "right";
      const matrix = data?.[side + "_matrix"];
      const distortion = data?.[side + "_distortion"];
      if (data?.version === 1 && matrix?.length === 3 &&
          matrix.every(row => Array.isArray(row) && row.length === 3 && row.every(Number.isFinite)) &&
          matrix[0][0] > 0 && matrix[1][1] > 0 &&
          Array.isArray(distortion) && [4, 5, 8, 12, 14].includes(distortion.length) &&
          distortion.every(Number.isFinite)) return { matrix, distortion };
    }
  } catch {
    // An unavailable browser store leaves the phone workflow on estimated intrinsics.
  }
}

export function liveCalibrationForPair(pair) {
  if (cameraCalibrationContext()?.devices?.length === 2 && !calibrationIssueForPair(pair)) return calibration;
}

function calibratedIssue(pair) {
  const issue = calibrationIssueForPair(pair);
  if (issue) return issue;
  const near = form.elements.near.valueAsNumber;
  const far = form.elements.far.valueAsNumber;
  if (!form.matches(":valid") || !(near > 0 && far > near)) {
    return "Enter a positive near depth and a far depth greater than it.";
  }
  return "";
}

function syncReadiness() {
  syncCameraCalibration();
  document.dispatchEvent(new Event("calibration-change"));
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
  const fields = calibrationForm.elements;
  const data = {
    operation: "calibrate", left, right,
    columns: fields.columns.valueAsNumber,
    rows: fields.rows.valueAsNumber,
    square_mm: fields.square_mm.valueAsNumber,
  };
  const scope = contextKey;
  calibrating = true;
  loadFile.disabled = true;
  syncReadiness();
  report(calibrationStatus, "Detecting checkerboards and calibrating the rig…");
  try {
    const value = await runStereo(data);
    if (scope === contextKey) {
      useCalibration(value);
      loadFile.value = "";
    }
  } catch (error) {
    if (scope === contextKey) report(calibrationStatus, error.message + (calibration ? " Previous calibration remains loaded." : ""), true);
  } finally {
    calibrating = false;
    loadFile.disabled = false;
    syncReadiness();
  }
});

function stereoData([left, right], operation) {
  return { operation, calibration, left: left.blob, right: right.blob };
}

const distribution = document.getElementById("distribution");
const histogram = document.getElementById("histogram");
const estimateStatus = document.getElementById("estimate-status");
let preview;
let estimate;
let rangeInputs;
let edited = false;

function updateHistogram() {
  if (!estimate) return;
  const { near, far, counts } = estimate;
  const binWidth = (far - near) / counts.length;
  const start = form.elements.near.valueAsNumber;
  const end = form.elements.far.valueAsNumber;
  [...histogram.children].forEach((bar, index) => {
    const low = near + index * binWidth;
    bar.classList.toggle("excluded", low + binWidth <= start || low >= end);
  });
}

function applyRange(near, far) {
  form.elements.near.value = near;
  form.elements.far.value = far;
  form.dispatchEvent(new Event("input"));
}

form.addEventListener("input", event => {
  if (event.target !== form) edited = true;
  updateHistogram();
});
document.getElementById("restore-range").addEventListener("click", () => {
  edited = false;
  applyRange(estimate.near, estimate.far);
});

export function cancelEstimate() {
  preview?.abort();
  preview = null;
}

const retryEstimate = document.getElementById("retry-estimate");
retryEstimate.addEventListener("click", () => prepareRange(false));

export async function prepareRange(manual, preset) {
  const pair = currentStereoPair();
  const inputs = [...pair, manual ? null : calibration];
  preset = !manual && preset?.calibration === calibration ? preset.range : null;
  document.getElementById("estimate").hidden = manual;
  if (inputs.some((value, index) => value !== rangeInputs?.[index])) {
    rangeInputs = inputs;
    estimate = null;
    edited = false;
    distribution.hidden = true;
    applyRange(preset ? preset[0] : "", preset ? preset[1] : "");
  }
  if (preset) {
    retryEstimate.hidden = true;
    report(estimateStatus, "Sample preset: 500–1000 mm. Adjust either limit below.");
    return;
  }
  if (manual || estimate || preview) return;
  const controller = new AbortController();
  preview = controller;
  retryEstimate.hidden = true;
  report(estimateStatus, "Estimating depth from your images… You can also enter distances now.");
  try {
    const result = await runStereo(stereoData(pair, "estimate-depth"), controller.signal);
    if (preview !== controller) return;
    const { near, far, counts } = result;
    if (!(near > 0 && far > near) || !Array.isArray(counts) || !counts.length) {
      throw new Error("No reliable estimate.");
    }
    estimate = result;
    report(estimateStatus, `Suggested range: ${near}–${far} mm. Adjust either limit below.`);
    document.getElementById("near-label").textContent = near + " mm";
    document.getElementById("far-label").textContent = far + " mm";
    const peak = Math.max(...counts);
    const width = (far - near) / counts.length;
    const peakStart = near + counts.indexOf(peak) * width;
    histogram.setAttribute("aria-label", `Estimated depth distribution. Most matches between ${Math.round(peakStart)} and ${Math.round(peakStart + width)} mm.`);
    histogram.replaceChildren(...counts.map((count, index) => {
      const bar = document.createElement("span");
      bar.style.height = 100 * count / peak + "%";
      bar.title = `${Math.round(near + index * width)}–${Math.round(near + (index + 1) * width)} mm · ${count} matches`;
      return bar;
    }));
    distribution.hidden = false;
    if (!edited) applyRange(near, far);
    else updateHistogram();
  } catch (error) {
    if (preview !== controller) return;
    const startupFailed = error instanceof StereoStartupError;
    retryEstimate.hidden = !startupFailed;
    report(estimateStatus, startupFailed ? error.message : error.message + " Enter both limits manually.", true);
  } finally {
    if (preview === controller) preview = null;
  }
}

function finish(controller) {
  if (active?.controller !== controller) return;
  active = null;
  cancel.hidden = true;
  syncReadiness();
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (active || document.querySelector('[name="geometry"]:checked').value !== "calibrated") return;
  const pair = currentStereoPair();
  const issue = calibratedIssue(pair);
  if (issue) {
    report(status, issue, true);
    return;
  }
  cancelEstimate();
  retryEstimate.hidden = true;
  if (!estimate) report(estimateStatus, "");
  const data = stereoData(pair, "reconstruct");
  data.near = form.elements.near.valueAsNumber;
  data.far = form.elements.far.valueAsNumber;
  const controller = new AbortController();
  active = { controller, pair };
  run.disabled = true;
  cancel.hidden = false;
  report(status, "Rectifying images and matching with StereoSGBM…");
  try {
    const { coverage, points } = await runStereo(data, controller.signal);
    if (active?.controller !== controller) return;
    showReconstruction(points, "OpenCV StereoSGBM reconstruction");
    report(status, "");
    document.dispatchEvent(new CustomEvent("reconstructed", { detail: coverage }));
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
