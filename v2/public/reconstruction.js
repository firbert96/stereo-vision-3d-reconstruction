import { cameraCalibrationContext, currentStereoPair, stereoPairIssue } from "./app.js";
import { calibrationIssueForPair, liveCalibrationForPair } from "./calibrated.js";
import { runStereo } from "./wasm-client.js";
import { disparityRange } from "./disparity-range.js";
import { showReconstruction } from "./viewer.js";

const camera = document.getElementById("manual-form");
const form = document.getElementById("sgbm-form");
const run = document.getElementById("reconstruct");
const cancel = document.getElementById("cancel-reconstruction");
const status = document.getElementById("reconstruction-status");
const readiness = document.getElementById("manual-readiness");
const rectifyStatus = document.getElementById("manual-rectification-status");
const loadLiveCalibration = document.getElementById("load-live-calibration");
const alignment = document.getElementById("manual-alignment");
const manual = document.querySelector('[name="geometry"][value="manual"]');
const keys = ["baseline", "fx", "fy", "cx", "cy"];
let active;
let rectification;

async function prepareManualPair() {
  const pair = currentStereoPair();
  const calibration = liveCalibrationForPair(pair);
  if (rectification && (calibration !== rectification.calibration ||
      pair.some((image, index) => image !== rectification.pair[index]))) {
    rectification.controller.abort();
    if (rectification.result) {
      for (const key of keys) {
        const field = camera.elements[key];
        if (field.valueAsNumber === rectification.result.geometry[key]) field.value = "";
      }
    }
    alignment.checked = false;
    rectification = undefined;
    rectifyStatus.hidden = true;
    cancelReconstruction();
    camera.dispatchEvent(new Event("input"));
  }
  if (!manual.checked) return;
  const devices = cameraCalibrationContext()?.devices;
  const livePair = devices && !stereoPairIssue(pair);
  loadLiveCalibration.hidden = !livePair || devices.length !== 2 || Boolean(calibration);
  if (!calibration) {
    rectifyStatus.hidden = !livePair;
    rectifyStatus.dataset.error = "false";
    if (livePair) {
      rectifyStatus.textContent = devices.length === 1
        ? "One camera took both photos. Automatic values require a fixed two-camera setup. Enter measured values for these positions if the pair is rectified."
        : `${pair[0].width} × ${pair[0].height} px · ${devices[0].label} (left), ${devices[1].label} (right). `
          + (calibrationIssueForPair(pair) === "Load or create a stereo calibration."
            ? "No matching calibration is available on this site. Load a calibration JSON to fill in the values, or remember it here for future captures."
            : calibrationIssueForPair(pair));
    }
    return;
  }
  if (rectification) return;

  const controller = new AbortController();
  const job = { pair, calibration, controller, pending: true };
  rectification = job;
  rectifyStatus.hidden = false;
  rectifyStatus.dataset.error = "false";
  rectifyStatus.textContent = "Rectifying the captures with the matching calibration…";
  const initialValues = Object.fromEntries(keys.map(key => [key, camera.elements[key].value]));
  alignment.checked = false;
  camera.dispatchEvent(new Event("input"));
  try {
    const [left, right] = pair;
    const result = await runStereo({
      operation: "rectify", calibration, left: left.blob, right: right.blob,
    }, controller.signal);
    if (rectification !== job) return;
    const { geometry } = result;
    const size = left.width * left.height * 4;
    if (!keys.every(key => Number.isFinite(geometry?.[key])) ||
        !(geometry.baseline > 0 && geometry.fx > 0 && geometry.fy > 0) ||
        result.left?.length !== size || result.right?.length !== size) {
      throw new Error("OpenCV returned invalid rectified geometry or images.");
    }
    job.result = result;
    for (const key of keys) {
      const field = camera.elements[key];
      if (field.value === initialValues[key]) field.value = geometry[key];
    }
    alignment.checked = keys.every(key => camera.elements[key].valueAsNumber === geometry[key]);
    rectifyStatus.textContent = "Manual reconstruction will use captures rectified with the matching calibration.";
  } catch (error) {
    if (rectification !== job) return;
    alignment.checked = false;
    rectifyStatus.dataset.error = "true";
    rectifyStatus.textContent = error.message + " You can enter measured values for an already rectified pair.";
  } finally {
    if (rectification === job) {
      job.pending = false;
      camera.dispatchEvent(new Event("input"));
    }
  }
}

function report(message, error = false) {
  status.textContent = message;
  status.dataset.error = String(error);
}

function end(job) {
  job.worker?.terminate();
  if (active !== job) return;
  active = null;
  cancel.hidden = true;
  syncReadiness();
}

export function manualCameraIssue(pair) {
  if (rectification?.pending) return "Wait for the captured images to finish rectifying.";
  const fields = camera.elements;
  if (!camera.matches(":valid") || ![fields.baseline, fields.fx, fields.fy].every(input => input.valueAsNumber > 0)) {
    return "Enter positive camera separation and focal lengths, fill in the principal point and confirm alignment.";
  }
  if (fields.cx.valueAsNumber >= pair[0].width || fields.cy.valueAsNumber >= pair[0].height) {
    return "The principal point must be inside the image.";
  }
  return "";
}

function manualInputs(pair) {
  const issue = stereoPairIssue(pair) || manualCameraIssue(pair);
  if (issue) throw new Error(issue);
  if (!form.matches(":valid")) throw new Error("Enter both depths in millimeters.");
  const geometry = Object.fromEntries(Array.from([...new FormData(camera), ...new FormData(form)], ([key, value]) => [key, Number(value)]));
  disparityRange(pair[0].width, pair[0].height, geometry);
  return geometry;
}

function syncReadiness() {
  let issue = "";
  try {
    manualInputs(currentStereoPair());
  } catch (error) {
    issue = error.message;
  }
  run.disabled = Boolean(active || issue);
  readiness.textContent = issue || "Ready to reconstruct.";
}

async function decode(still) {
  const bitmap = await createImageBitmap(still.blob);
  try {
    const canvas = document.createElement("canvas");
    canvas.width = bitmap.width;
    canvas.height = bitmap.height;
    const context = canvas.getContext("2d");
    context.drawImage(bitmap, 0, 0);
    return context.getImageData(0, 0, bitmap.width, bitmap.height);
  } finally {
    bitmap.close();
  }
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (active || document.querySelector('[name="geometry"]:checked').value !== "manual") return;
  const pair = currentStereoPair();
  const job = { pair };
  try {
    const geometry = manualInputs(pair);
    const [left, right] = pair;
    const { width, height } = left;
    active = job;
    run.disabled = true;
    cancel.hidden = false;
    report("Preparing the stereo pair…");
    const prepared = rectification?.result;
    const [leftPixels, rightPixels] = prepared
      ? [prepared.left, prepared.right].map(data => ({ data: data.slice(), width, height }))
      : await Promise.all([decode(left), decode(right)]);
    if (active !== job) return;
    if ([leftPixels, rightPixels].some((image) => image.width !== width || image.height !== height)) {
      throw new Error("The decoded image dimensions differ from the preview.");
    }
    job.worker = new Worker(new URL("./stereo-worker.js", import.meta.url), { type: "module" });
    job.worker.onerror = () => {
      if (active !== job) return;
      report("The reconstruction worker could not run.", true);
      end(job);
    };
    job.worker.onmessage = ({ data }) => {
      if (active !== job) return;
      if ("percent" in data) {
        report("Matching stereo images · " + data.percent + "%");
        return;
      }
      try {
        if (data.error) throw new Error(data.error);
        showReconstruction(data.points);
        const coverage = data.points.length / (6 * width * height);
        report("");
        document.dispatchEvent(new CustomEvent("reconstructed", { detail: coverage }));
      } catch (error) {
        report(error.message, true);
      } finally {
        end(job);
      }
    };
    job.worker.postMessage({ left: leftPixels.data, right: rightPixels.data, width, height, geometry },
      [leftPixels.data.buffer, rightPixels.data.buffer]);
  } catch (error) {
    if (!active || active === job) report(error.message, true);
    end(job);
  }
});

function cancelReconstruction() {
  if (!active) return;
  end(active);
  report("Reconstruction canceled.");
}

cancel.addEventListener("click", cancelReconstruction);
camera.addEventListener("input", syncReadiness);
form.addEventListener("input", syncReadiness);
form.addEventListener("change", syncReadiness);
document.addEventListener("stereo-pair-change", () => {
  if (active && currentStereoPair().some((image, index) => image !== active.pair[index])) cancelReconstruction();
  syncReadiness();
});
for (const mode of document.querySelectorAll('[name="geometry"], [name="source"]')) {
  mode.addEventListener("change", cancelReconstruction);
  if (mode.name === "geometry") mode.addEventListener("change", prepareManualPair);
}
loadLiveCalibration.addEventListener("click", () => {
  const calibrated = document.querySelector('[name="geometry"][value="calibrated"]');
  calibrated.checked = true;
  calibrated.dispatchEvent(new Event("change"));
  document.getElementById("calibration-file").focus();
});
document.addEventListener("calibration-change", prepareManualPair);
syncReadiness();
