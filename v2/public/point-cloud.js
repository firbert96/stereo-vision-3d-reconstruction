const MAX_POINTS = 1_000_000;

export function parsePly(text) {
  const end = /^end_header[ \t]*\r?$/m.exec(text);
  if (!end) throw new Error("The PLY header is incomplete.");
  const header = text.slice(0, end.index).trim().split(/\r?\n/);
  if (header[0].trim() !== "ply" || !header.some((line) => /^format\s+ascii\s+1\.0\s*$/.test(line))) {
    throw new Error("Choose an ASCII PLY 1.0 file.");
  }

  const elements = [];
  for (const line of header.slice(1)) {
    const [kind, name, count] = line.trim().split(/\s+/);
    if (kind === "element") elements.push({ name, count: Number(count), fields: [] });
    if (kind === "property" && elements.length) {
      elements.at(-1).fields.push({ name: count, type: name });
    }
  }
  const vertex = elements.find((element) => element.name === "vertex");
  if (!vertex || !Number.isSafeInteger(vertex.count) || vertex.count < 1 || vertex.count > MAX_POINTS) {
    throw new Error("The PLY must contain between 1 and 1,000,000 vertices.");
  }
  if (vertex.fields.some((field) => field.type === "list")) {
    throw new Error("Vertex properties must be scalar values.");
  }
  const indices = ["x", "y", "z", "red", "green", "blue"].map((name) =>
    vertex.fields.findIndex((field) => field.name === name));
  if (indices.slice(0, 3).includes(-1)) throw new Error("The PLY must contain x, y, and z coordinates.");
  const data = text.slice(end.index + end[0].length);
  const rows = data.matchAll(/[^\s][^\r\n]*/g);
  for (const element of elements.slice(0, elements.indexOf(vertex))) {
    if (!Number.isSafeInteger(element.count) || element.count < 0) throw new Error("Invalid PLY element count.");
    for (let index = 0; index < element.count; index++) {
      if (rows.next().done) throw new Error("The PLY data is incomplete.");
    }
  }
  const points = new Float64Array(vertex.count * 6);
  const colored = indices.slice(3).every((index) => index >= 0);
  for (let index = 0; index < vertex.count; index++) {
    const { value, done } = rows.next();
    if (done) throw new Error("The PLY vertex data is incomplete.");
    const values = value[0].trim().split(/\s+/);
    if (values.length !== vertex.fields.length) throw new Error("A PLY vertex has the wrong number of properties.");
    for (let axis = 0; axis < 3; axis++) {
      const coordinate = Number(values[indices[axis]]);
      const color = colored ? Number(values[indices[axis + 3]]) : [130, 211, 199][axis];
      if (!Number.isFinite(coordinate) || !Number.isFinite(color) || color < 0 || color > 255) {
        throw new Error("The PLY contains an invalid coordinate or color.");
      }
      points[index * 6 + axis] = coordinate;
      points[index * 6 + axis + 3] = color / 255;
    }
  }
  return normalizeCloud(points);
}

export function normalizeCloud(points) {
  const low = [Infinity, Infinity, Infinity];
  const high = [-Infinity, -Infinity, -Infinity];
  for (let offset = 0; offset < points.length; offset += 6) {
    for (let axis = 0; axis < 3; axis++) {
      low[axis] = Math.min(low[axis], points[offset + axis]);
      high[axis] = Math.max(high[axis], points[offset + axis]);
    }
  }
  const center = low.map((value, axis) => value / 2 + high[axis] / 2);
  const radius = Math.max(...high.map((value, axis) => value - center[axis])) || 1;
  const vertices = new Float32Array(points);
  for (let offset = 0; offset < points.length; offset += 6) {
    for (let axis = 0; axis < 3; axis++) {
      vertices[offset + axis] = (points[offset + axis] - center[axis]) / radius;
    }
  }
  return vertices;
}

export function exampleCloud() {
  const points = [];
  for (let row = 0; row <= 72; row++) {
    const latitude = Math.PI * row / 72;
    for (let column = 0; column < 143; column++) {
      const longitude = 2 * Math.PI * column / 143;
      const x = Math.sin(latitude) * Math.cos(longitude);
      const y = Math.cos(latitude);
      const z = Math.sin(latitude) * Math.sin(longitude);
      const contour = 1 + 0.16 * Math.sin(longitude * 5) * Math.sin(latitude) ** 2;
      points.push(x * contour, y * 1.15, z * contour, 0.28 + row / 120, 0.73, 0.62 + 0.2 * x);
    }
  }
  return normalizeCloud(points);
}
