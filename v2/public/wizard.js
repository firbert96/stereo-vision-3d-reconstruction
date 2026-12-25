import { currentStereoPair, stereoPairIssue, setSamplePair, cameraCalibrationContext } from "./app.js";
import { calibrationIssueForPair, cancelEstimate, prepareRange, useCalibration, clearSampleCalibration, savedPhoneLens } from "./calibrated.js";
import { manualCameraIssue } from "./reconstruction.js";
import { runStereo } from "./wasm-client.js";
import { showReconstruction } from "./viewer.js";

const byId = id => document.getElementById(id);
const panels = [...document.querySelectorAll("main > section")];
const steps = [...document.querySelectorAll(".steps li")];
const depth = byId("sgbm-form");
const manual = document.querySelector('[name="geometry"][value="manual"]');
const pairNext = byId("pair-next");
const geometryNext = byId("geometry-next");
const relativeStatus = byId("relative-status");
const cancelRelative = byId("cancel-relative");
let relativeJob;
let relativeResult = false;

function oneCameraPair() {
  return cameraCalibrationContext()?.devices?.length === 1;
}

function stopRelative() {
  if (!relativeJob) return;
  relativeJob.controller.abort();
  relativeJob = undefined;
  relativeStatus.textContent = "";
  sync();
}

async function buildRelative(pair) {
  const device = cameraCalibrationContext().devices[0];
  const [left, right] = pair;
  const lens = savedPhoneLens(device, left.width, left.height);
  const controller = new AbortController();
  const job = { controller, pair };
  relativeJob = job;
  relativeStatus.dataset.error = "false";
  relativeStatus.textContent = "Matching details and estimating depth across the two photos…";
  sync();
  try {
    const result = await runStereo({ operation: "relative", left: left.blob, right: right.blob, lens }, controller.signal);
    if (relativeJob !== job) return;
    showReconstruction(result.points, "Phone reconstruction");
    relativeStatus.textContent = "";
    relativeResult = true;
    byId("coverage-warning").hidden = true;
    byId("coverage").textContent = lens
      ? "Relative scale · Real-world dimensions are unavailable."
      : "Relative scale · Shape is approximate with estimated lens values.";
    showStep(3);
  } catch (error) {
    if (relativeJob !== job) return;
    relativeStatus.dataset.error = "true";
    relativeStatus.textContent = error.message;
  } finally {
    if (relativeJob === job) {
      relativeJob = undefined;
      sync();
    }
  }
}

cancelRelative.addEventListener("click", stopRelative);
let step = 0;
let sample;
let sampleRequest;
const sampleButton = byId("try-sample");
const sampleStatus = byId("sample-status");

function leaveSample() {
  sampleRequest?.abort();
  sampleRequest = undefined;
  sampleButton.disabled = false;
  sampleStatus.textContent = "";
  if (!sample) return;
  clearSampleCalibration(sample.calibration);
  sample = undefined;
  setSamplePair(undefined);
}

for (const field of document.querySelectorAll('[name="source"], #left-file, #right-file')) {
  field.addEventListener("change", leaveSample, { capture: true });
}

for (const source of document.querySelectorAll('[name="source"]')) {
  source.addEventListener("change", () => {
    const mode = source.value === "cameras" ? "manual" : "calibrated";
    const geometry = document.querySelector(`[name="geometry"][value="${mode}"]`);
    geometry.checked = true;
    geometry.dispatchEvent(new Event("change"));
  });
}

byId("try-calibration-sample").addEventListener("click", () => {
  showStep(0);
  sampleButton.click();
});

sampleButton.addEventListener("click", async () => {
  leaveSample();
  const request = new AbortController();
  sampleRequest = request;
  sampleButton.disabled = true;
  sampleStatus.textContent = "Loading the stereo sample…";
  const fetchAsset = async (name) => {
    const response = await fetch("./sample/" + name, { signal: request.signal });
    if (response.status === 404 && ["localhost", "127.0.0.1", "[::1]"].includes(location.hostname)) {
      throw new Error("Sample files are missing. Run npm --prefix v2 run build from the repository root, then reload.",
        { cause: "missing-local-sample" });
    }
    if (!response.ok) throw new Error("Sample request failed.");
    return response;
  };
  try {
    const [left, right, calibration] = await Promise.all([
      fetchAsset("left.png").then(r => r.blob()),
      fetchAsset("right.png").then(r => r.blob()),
      fetchAsset("calibration.json").then(r => r.json()),
    ]);
    if (request.signal.aborted) return;
    const images = await Promise.all([left, right].map(async blob => {
      const bitmap = await createImageBitmap(blob);
      try { return { blob, width: bitmap.width, height: bitmap.height }; }
      finally { bitmap.close(); }
    }));
    if (request.signal.aborted) return;
    const source = document.querySelector('[name="source"][value="files"]');
    source.checked = true;
    source.dispatchEvent(new Event("change"));
    byId("calibration-file").value = "";
    useCalibration(calibration, "Built-in sample");
    sample = { calibration, range: [500, 1000] };
    setSamplePair(images.map(image => ({ ...image, url: URL.createObjectURL(image.blob) })));
    byId("pair-status").textContent = "Built-in sample · 640 × 360 px";
    sampleStatus.textContent = "Sample ready. Continue to review its calibration and 500–1000 mm depth range.";
    showStep(0);
  } catch (error) {
    if (!request.signal.aborted) {
      sampleStatus.textContent = "Could not load the sample. " + (error.cause === "missing-local-sample"
        ? error.message : "Tap Try a sample to retry.");
    }
  } finally {
    if (sampleRequest === request) sampleRequest = undefined;
    sampleButton.disabled = Boolean(sampleRequest);
  }
});


function sync() {
  const pair = currentStereoPair();
  const pairIssue = stereoPairIssue(pair);
  const phonePair = !pairIssue && oneCameraPair();
  pairNext.disabled = Boolean(pairIssue || relativeJob);
  pairNext.textContent = phonePair ? "Build 3D shape" : "Next · Calibration →";
  cancelRelative.hidden = !relativeJob;
  byId("pair-summary").textContent = pairIssue || `Both images are ${pair[0].width} × ${pair[0].height} px.`;
  const issue = pairIssue || (manual.checked ? manualCameraIssue(pair) : calibrationIssueForPair(pair));
  geometryNext.disabled = Boolean(issue);
  byId("geometry-issue").textContent = issue || "Camera settings ready.";
  byId("reconstruct").hidden = !manual.checked;
  byId("manual-readiness").hidden = !manual.checked;
  byId("reconstruct-calibrated").hidden = manual.checked;
  byId("sgbm-readiness").hidden = manual.checked;
}

function showStep(index, standalone = false) {
  step = index;
  if (index === 2) prepareRange(manual.checked, sample);
  else cancelEstimate();
  if (standalone) byId("coverage-warning").hidden = true;
  panels.forEach((panel, i) => { panel.hidden = i !== index; });
  steps.forEach((item, i) => {
    if (i === index) item.setAttribute("aria-current", "step");
    else item.removeAttribute("aria-current");
    item.classList.toggle("complete", i < index);
  });
  document.querySelector(".steps").hidden = standalone || (index === 3 && relativeResult);
  byId("open-viewer").hidden = index !== 0;
  byId("viewer-back").hidden = standalone || relativeResult;
  byId("cloud-example").hidden = !standalone;
  byId("cloud-file").closest("label").hidden = !standalone;
  byId("new-pair").textContent = standalone ? "← Back to images" : "Choose another pair";
  byId("sgbm-status").textContent = "";
  byId("reconstruction-status").textContent = "";
  sync();
  const heading = panels[index].querySelector("h2");
  heading.tabIndex = -1;
  heading.focus({ preventScroll: true });
  window.scrollTo(0, 0);
}

document.addEventListener("stereo-pair-change", () => {
  const pair = currentStereoPair();
  if (relativeJob && pair.some((image, index) => image !== relativeJob.pair[index])) stopRelative();
  if (stereoPairIssue(pair) || !oneCameraPair()) relativeStatus.textContent = "";
  sync();
});
document.addEventListener("calibration-change", sync);
byId("manual-form").addEventListener("input", sync);
for (const option of document.querySelectorAll('[name="geometry"]')) {
  option.addEventListener("change", () => {
    // Enter submits the first button in DOM order, including hidden buttons.
    const inactive = byId(manual.checked ? "reconstruct-calibrated" : "reconstruct");
    depth.querySelector("footer").append(inactive);
    sync();
  });
}
pairNext.addEventListener("click", () => {
  const pair = currentStereoPair();
  if (relativeJob || stereoPairIssue(pair)) return;
  if (oneCameraPair()) buildRelative(pair);
  else showStep(1);
});
geometryNext.addEventListener("click", () => showStep(2));
for (const back of document.querySelectorAll("[data-back]")) {
  back.addEventListener("click", () => {
    byId("cancel-calibrated").click();
    byId("cancel-reconstruction").click();
    showStep(step - 1);
  });
}

depth.addEventListener("input", () => {
  byId("cancel-calibrated").click();
  byId("cancel-reconstruction").click();
  byId("sgbm-status").textContent = "";
  byId("reconstruction-status").textContent = "";
  const near = depth.elements.near.valueAsNumber;
  const far = depth.elements.far.valueAsNumber;
  byId("range-summary").textContent = near > 0 && far > near
    ? `Keep points from ${near / 10} to ${far / 10} cm in front of the cameras.` : "";
});
document.addEventListener("reconstructed", event => {
  relativeResult = false;
  byId("coverage-warning").hidden = event.detail >= 0.2;
  byId("coverage").textContent = `${depth.elements.near.value}–${depth.elements.far.value} mm · ${(100 * event.detail).toFixed(1)}% valid depth coverage`;
  showStep(3);
});
byId("open-viewer").addEventListener("click", () => {
  if (sampleRequest) leaveSample();
  stopRelative();
  relativeResult = false;
  byId("coverage").textContent = "";
  showStep(3, true);
});
byId("viewer-back").addEventListener("click", () => showStep(2));
byId("new-pair").addEventListener("click", () => {
  relativeResult = false;
  showStep(0);
});
sync();
