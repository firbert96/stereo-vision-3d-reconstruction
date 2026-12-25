import test from "node:test";
import assert from "node:assert/strict";
import { getEventListeners } from "node:events";
import { runStereo } from "./public/wasm-client.js";

for (const scenario of ["success", "abort", "invalid request", "invalid response", "worker error"]) {
  test("release worker and abort listener on " + scenario, async t => {
    const original = Object.getOwnPropertyDescriptor(globalThis, "Worker");
    t.after(() => {
      if (original) Object.defineProperty(globalThis, "Worker", original);
      else delete globalThis.Worker;
    });
    let worker;
    let terminated = 0;
    globalThis.Worker = class {
      constructor() { worker = this; }
      postMessage(data) { structuredClone(data); }
      terminate() { terminated++; }
    };
    const controller = new AbortController();
    const job = runStereo(scenario === "invalid request" ? () => {} : {}, controller.signal);
    switch (scenario) {
      case "invalid request":
        await assert.rejects(job, { name: "DataCloneError" });
        break;
      case "invalid response":
        worker.onmessageerror();
        await assert.rejects(job, /deserialize/);
        break;
      case "abort":
        controller.abort();
        await assert.rejects(job, { name: "AbortError" });
        break;
      case "worker error":
        worker.onerror();
        await assert.rejects(job, /OpenCV/);
        break;
      case "success":
        worker.onmessage({ data: { result: 42 } });
        assert.equal(await job, 42);
    }
    assert.equal(getEventListeners(controller.signal, "abort").length, 0);
    assert.equal(terminated, 1);
  });
}
