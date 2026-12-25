"""Flask API and same-origin development server for the v2 web app."""

import json
import os
from pathlib import Path

# Reject oversized images in OpenCV before allocating decoded pixels.
os.environ.setdefault("OPENCV_IO_MAX_IMAGE_PIXELS", "2100000")

import cv2
from flask import Flask, Response, abort, jsonify, request, send_from_directory
from werkzeug.exceptions import HTTPException

from stereo_engine import calibrate, decode_image, estimate_depth, reconstruct


app = Flask(__name__, static_folder=Path(__file__).parent / "public", static_url_path="")
app.config.update(MAX_CONTENT_LENGTH=96 * 1024 * 1024, MAX_FORM_PARTS=80)
frontend_origins = frozenset(origin.strip().rstrip("/") for origin in
                             os.environ.get("STEREO_FRONTEND_ORIGINS", "").split(",") if origin.strip())


@app.before_request
def check_frontend():
    if request.path.startswith("/api/"):
        origin = request.headers.get("Origin")
        if origin and origin not in frontend_origins and origin != request.host_url.rstrip("/"):
            abort(403, description="This frontend origin is not allowed by the reconstruction server.")


@app.after_request
def api_headers(response):
    if request.path.startswith("/api/"):
        response.headers["Cache-Control"] = "no-store"
        response.vary.add("Origin")
        if request.headers.get("Origin") in frontend_origins:
            response.headers["Access-Control-Allow-Origin"] = request.headers["Origin"]
            response.headers["Access-Control-Allow-Methods"] = "POST, OPTIONS"
            response.headers["Access-Control-Expose-Headers"] = "X-Valid-Depth-Coverage"
    return response


@app.errorhandler(HTTPException)
def http_error(error):
    if request.path.startswith("/api/"):
        message = "Upload exceeds the request limit (96 MiB)." if error.code == 413 else error.description
        return jsonify(error=message), error.code
    return error


@app.errorhandler(ValueError)
def invalid_input(error):
    return jsonify(error=str(error)), 400


@app.errorhandler(cv2.error)
def invalid_geometry(_error):
    return jsonify(error="OpenCV could not process the images or calibration. Check the image sizes, checkerboard poses, and stereo geometry."), 422


@app.get("/")
def index():
    return app.send_static_file("index.html")


@app.get("/sample/<name>")
def stereo_sample(name):
    if name not in {"left.png", "right.png", "calibration.json"}:
        abort(404)
    sample = Path(__file__).resolve().parent.parent / "datasets" / "v2" / "synthetic-close"
    return send_from_directory(sample, name)


@app.post("/api/calibrate")
def calibrate_pair():
    try:
        columns = int(request.form["columns"])
        rows = int(request.form["rows"])
        square_mm = float(request.form["square_mm"])
    except (KeyError, ValueError) as error:
        raise ValueError("Enter the checkerboard's inner rows, inner columns, and square size.") from error
    return jsonify(calibrate(request.files.getlist("left"), request.files.getlist("right"), columns, rows, square_mm))


def stereo_inputs():
    try:
        left_file, right_file = request.files["left"], request.files["right"]
        calibration = json.loads(request.form["calibration"])
    except (KeyError, ValueError) as error:
        raise ValueError("Provide a stereo pair and calibration JSON.") from error
    return decode_image(left_file), decode_image(right_file), calibration


@app.post("/api/estimate-depth")
def estimate_pair():
    return jsonify(estimate_depth(*stereo_inputs()))


@app.post("/api/reconstruct")
def reconstruct_pair():
    try:
        near, far = float(request.form["near"]), float(request.form["far"])
    except (KeyError, ValueError) as error:
        raise ValueError("Provide near and far depths.") from error
    points, coverage = reconstruct(*stereo_inputs(), near, far)
    return Response(points.tobytes(), mimetype="application/octet-stream",
                    headers={"X-Valid-Depth-Coverage": str(coverage)})


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=8000)
