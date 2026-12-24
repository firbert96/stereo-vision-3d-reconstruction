// Each job owns its Wasm memory. Terminating the worker also interrupts synchronous OpenCV calls.
export class StereoStartupError extends Error {
  constructor() {
    super("Could not start OpenCV. Check your connection and browser support for WebAssembly SIMD, then try again.");
  }
}

export function runStereo(data, signal) {
  return new Promise((resolve, reject) => {
    signal?.throwIfAborted();
    const worker = new Worker(new URL("./wasm-worker.js", import.meta.url), { type: "module" });
    function close() {
      signal?.removeEventListener("abort", abort);
      worker.terminate();
    }
    function abort() {
      close();
      reject(signal.reason);
    }
    signal?.addEventListener("abort", abort, { once: true });
    worker.onerror = () => {
      close();
      reject(new StereoStartupError());
    };
    worker.onmessage = ({ data }) => {
      close();
      if (data.startupFailed) reject(new StereoStartupError());
      else if (data.error) reject(new Error(data.error));
      else resolve(data.result);
    };
    worker.onmessageerror = () => {
      close();
      reject(new Error("Could not deserialize the stereo worker response."));
    };
    try {
      worker.postMessage(data);
    } catch (error) {
      close();
      reject(error);
    }
  });
}
