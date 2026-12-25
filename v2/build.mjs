import { build } from "esbuild";
import { mkdir, copyFile, readFile, writeFile, readdir, unlink } from "node:fs/promises";
import { createHash } from "node:crypto";
import { fileURLToPath } from "node:url";

process.chdir(fileURLToPath(new URL(".", import.meta.url)));
await mkdir("dist", { recursive: true });
for (const file of await readdir("dist", { withFileTypes: true })) {
  if (file.isFile() && (file.name === "wasm-client.js" || /^chunk-[A-Z0-9]+\.js$/.test(file.name))) {
    await unlink("dist/" + file.name);
  }
}
await build({
  absWorkingDir: process.cwd(), outdir: "dist", bundle: true, minify: true, treeShaking: true,
  format: "esm", splitting: true, target: "es2022", chunkNames: "chunk-[hash]",
  entryPoints: Object.fromEntries(
    ["wizard.js", "stereo-worker.js", "wasm-worker.js", "style.css"]
      .map(name => [name.split(".")[0], "public/" + name])),
  external: ["./wasm/stereo.js"],
});
for (const target of ["public/sample", "dist/sample"]) {
  await mkdir(target, { recursive: true });
  for (const name of ["left.png", "right.png", "calibration.json"]) {
    await copyFile("../datasets/v2/synthetic-close/" + name, target + "/" + name);
  }
}
await mkdir("dist/wasm", { recursive: true });
for (const name of ["favicon.svg", "wasm/stereo.js", "wasm/stereo.wasm"]) {
  await copyFile("public/" + name, "dist/" + name);
}
const stylesheet = await readFile("dist/style.css");
const script = await readFile("dist/wizard.js");
const fingerprint = bytes => createHash("sha256").update(bytes).digest("hex").slice(0, 12);
const html = await readFile("public/index.html", "utf8");
await writeFile("dist/index.html", html.replace("./style.css", "./style.css?v=" + fingerprint(stylesheet))
  .replace("./wizard.js", "./wizard.js?v=" + fingerprint(script)));
