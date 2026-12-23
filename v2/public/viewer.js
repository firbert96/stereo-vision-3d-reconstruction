import { exampleCloud, normalizeCloud, parsePly } from "./point-cloud.js";

const canvas = document.getElementById("cloud-canvas");
const file = document.getElementById("cloud-file");
const reset = document.getElementById("cloud-reset");
const status = document.getElementById("cloud-status");
const placeholder = document.getElementById("cloud-placeholder");
const help = document.getElementById("cloud-help");
const pointers = new Map();
let renderer;
let vertices;
let revision = 0;
let yaw = 0;
let pitch = 0;
let framingPoints;
let zoom = 1;

function makeRenderer() {
  const gl = canvas.getContext("webgl");
  if (!gl) throw new Error("WebGL is unavailable in this browser.");
  const program = gl.createProgram();
  const sources = [
    [gl.VERTEX_SHADER, `
      attribute vec3 position;
      attribute vec3 color;
      uniform vec2 angles;
      uniform vec2 scale;
      uniform vec2 center;
      uniform float pointSize;
      varying vec3 pointColor;
      void main() {
        float cy = cos(angles.x), sy = sin(angles.x);
        float cp = cos(angles.y), sp = sin(angles.y);
        vec3 rotated = vec3(cy * position.x + sy * position.z, position.y,
                            -sy * position.x + cy * position.z);
        vec3 view = vec3(rotated.x, cp * rotated.y - sp * rotated.z,
                         sp * rotated.y + cp * rotated.z);
        gl_Position = vec4((view.xy - center) * scale, -view.z * 0.5, 1.0);
        gl_PointSize = pointSize;
        pointColor = color;
      }`],
    [gl.FRAGMENT_SHADER, `
      precision mediump float;
      varying vec3 pointColor;
      void main() {
        if (distance(gl_PointCoord, vec2(0.5)) > 0.5) discard;
        gl_FragColor = vec4(pointColor, 1.0);
      }`],
  ];
  for (const [type, source] of sources) {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
      gl.deleteShader(shader);
      gl.deleteProgram(program);
      throw new Error("Could not initialize the point-cloud renderer.");
    }
    gl.attachShader(program, shader);
    gl.deleteShader(shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    gl.deleteProgram(program);
    throw new Error("Could not initialize the point-cloud renderer.");
  }
  gl.useProgram(program);
  gl.enable(gl.DEPTH_TEST);
  gl.clearColor(16 / 255, 33 / 255, 39 / 255, 1);
  const buffer = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
  for (const [name, offset] of [["position", 0], ["color", 12]]) {
    const attribute = gl.getAttribLocation(program, name);
    gl.enableVertexAttribArray(attribute);
    gl.vertexAttribPointer(attribute, 3, gl.FLOAT, false, 24, offset);
  }
  return {
    gl,
    angles: gl.getUniformLocation(program, "angles"),
    scale: gl.getUniformLocation(program, "scale"),
    center: gl.getUniformLocation(program, "center"),
    size: gl.getUniformLocation(program, "pointSize"),
  };
}

function projectedBounds() {
  // Use the visible projection, trimming isolated points at each extreme.
  const xs = new Float32Array(framingPoints.length / 3);
  const ys = new Float32Array(xs.length);
  const cy = Math.cos(yaw), sy = Math.sin(yaw);
  const cp = Math.cos(pitch), sp = Math.sin(pitch);
  for (let i = 0; i < xs.length; i++) {
    const x = framingPoints[3 * i];
    const y = framingPoints[3 * i + 1];
    const z = framingPoints[3 * i + 2];
    xs[i] = cy * x + sy * z;
    ys[i] = cp * y - sp * (-sy * x + cy * z);
  }
  xs.sort();
  ys.sort();
  const trim = Math.floor(xs.length * 0.005);
  const last = xs.length - 1 - trim;
  return {
    x: (xs[trim] + xs[last]) / 2,
    y: (ys[trim] + ys[last]) / 2,
    width: xs[last] - xs[trim],
    height: ys[last] - ys[trim],
  };
}

function draw() {
  if (!renderer || !vertices) return;
  if (!canvas.clientWidth || !canvas.clientHeight) return;
  const { gl, angles, scale, size } = renderer;
  const ratio = Math.min(window.devicePixelRatio || 1, 2);
  const width = Math.max(1, Math.round(canvas.clientWidth * ratio));
  const height = Math.max(1, Math.round(canvas.clientHeight * ratio));
  if (canvas.width !== width) canvas.width = width;
  if (canvas.height !== height) canvas.height = height;
  const bounds = projectedBounds();
  const span = 1.84 * zoom / Math.max(bounds.width / width, bounds.height / height, 1e-8);
  gl.viewport(0, 0, width, height);
  gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  gl.uniform2f(angles, yaw, pitch);
  gl.uniform2f(renderer.center, bounds.x, bounds.y);
  gl.uniform2f(scale, span / width, span / height);
  gl.uniform1f(size, Math.max(2, 2.5 * ratio));
  gl.drawArrays(gl.POINTS, 0, vertices.length / 6);
}

function report(message, error = false) {
  status.textContent = message;
  status.dataset.error = String(error);
}

function resetView() {
  yaw = 0;
  pitch = 0;
  zoom = 1;
  draw();
}

function show(cloud, label) {
  renderer ??= makeRenderer();
  const { gl } = renderer;
  gl.bufferData(gl.ARRAY_BUFFER, cloud, gl.STATIC_DRAW);
  vertices = cloud;
  const samples = Math.min(8192, cloud.length / 6);
  framingPoints = new Float32Array(samples * 3);
  for (let i = 0; i < samples; i++) {
    const offset = Math.floor(i * (cloud.length / 6) / samples) * 6;
    framingPoints.set(cloud.subarray(offset, offset + 3), i * 3);
  }
  canvas.hidden = false;
  placeholder.hidden = true;
  help.hidden = false;
  reset.disabled = false;
  resetView();
  report(label + " · " + (cloud.length / 6).toLocaleString() + " points");
}

export function showReconstruction(points, label = "Manual stereo reconstruction") {
  const cloud = normalizeCloud(points);
  // Convert camera coordinates (+Y down, +Z forward) for the display only.
  for (let index = 0; index < cloud.length; index += 6) {
    cloud[index + 1] *= -1;
    cloud[index + 2] *= -1;
  }
  revision++;
  show(cloud, label);
}

file.addEventListener("change", async () => {
  const selected = file.files[0];
  if (!selected) return;
  const current = ++revision;
  file.value = "";
  try {
    if (selected.size > 64 * 1024 * 1024) throw new Error("Choose a PLY file smaller than 64 MiB.");
    const text = await selected.text();
    if (current === revision) show(parsePly(text), selected.name);
  } catch (error) {
    if (current === revision) report(error.message, true);
  }
});

document.getElementById("cloud-example").addEventListener("click", () => {
  revision++;
  try {
    show(exampleCloud(), "Synthetic example");
  } catch (error) {
    report(error.message, true);
  }
});
reset.addEventListener("click", resetView);
new ResizeObserver(draw).observe(canvas);
canvas.addEventListener("webglcontextlost", (event) => {
  event.preventDefault();
  renderer = null;
  report("The graphics context was lost. Waiting for it to recover.", true);
});
canvas.addEventListener("webglcontextrestored", () => {
  if (!vertices) return;
  try {
    renderer = makeRenderer();
    renderer.gl.bufferData(renderer.gl.ARRAY_BUFFER, vertices, renderer.gl.STATIC_DRAW);
    draw();
    report("3D view restored.");
  } catch (error) {
    report(error.message, true);
  }
});

function zoomBy(factor) {
  zoom = Math.min(8, Math.max(0.25, zoom * factor));
}

function pinchDistance() {
  const [first, second] = pointers.values();
  return Math.hypot(first.x - second.x, first.y - second.y);
}

canvas.addEventListener("pointerdown", (event) => {
  if (event.button !== 0 || pointers.size >= 2) return;
  canvas.setPointerCapture(event.pointerId);
  pointers.set(event.pointerId, { x: event.clientX, y: event.clientY });
});
canvas.addEventListener("pointermove", (event) => {
  const previous = pointers.get(event.pointerId);
  if (!previous) return;
  const pinch = pointers.size === 2;
  const before = pinch ? pinchDistance() : 0;
  pointers.set(event.pointerId, { x: event.clientX, y: event.clientY });
  if (pinch) {
    if (before > 0) zoomBy(pinchDistance() / before);
  } else {
    yaw += (event.clientX - previous.x) * 0.012;
    pitch += (event.clientY - previous.y) * 0.012;
  }
  draw();
});
for (const type of ["pointerup", "pointercancel", "lostpointercapture"]) {
  canvas.addEventListener(type, (event) => pointers.delete(event.pointerId));
}
canvas.addEventListener("wheel", (event) => {
  event.preventDefault();
  const units = event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? canvas.clientHeight : 1;
  zoomBy(Math.exp(-event.deltaY * units * 0.0015));
  draw();
}, { passive: false });

canvas.addEventListener("keydown", (event) => {
  switch (event.key) {
    case "ArrowLeft": yaw -= 0.12; break;
    case "ArrowRight": yaw += 0.12; break;
    case "ArrowUp": pitch -= 0.12; break;
    case "ArrowDown": pitch += 0.12; break;
    case "+": case "=": zoomBy(1.15); break;
    case "-": case "−": zoomBy(1 / 1.15); break;
    default: return;
  }
  event.preventDefault();
  draw();
});
