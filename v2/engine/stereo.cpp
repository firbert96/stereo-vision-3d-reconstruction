#include <emscripten/bind.h>
#include <opencv2/calib3d.hpp>
#include <opencv2/imgproc.hpp>
#include <opencv2/features2d.hpp>
#include <algorithm>
#include <cmath>
#include <stdexcept>

using emscripten::val;
using namespace cv;
using std::vector;

static void require(bool ok, const char* message) {
    if (!ok) throw std::runtime_error(message);
}

static Mat matrix(val values, int rows) {
    auto data = emscripten::vecFromJSArray<double>(values.call<val>("flat"));
    return Mat(data, true).reshape(1, rows);
}

struct Rig {
    Mat k[2], distortion[2], rotation[2], projection[2], q;
    Rect roi[2];

    Rig(val config, Size size) {
        for (int i = 0; i < 2; ++i) {
            k[i] = matrix(config[i ? "right_matrix" : "left_matrix"], 3);
            distortion[i] = matrix(config[i ? "right_distortion" : "left_distortion"], 1);
            require(k[i].at<double>(0,0) > 0 && k[i].at<double>(1,1) > 0 &&
                    norm(k[i].row(2), Mat(Vec3d(0,0,1)).t()) < 1e-6, "Invalid camera matrix.");
        }
        Mat r = matrix(config["rotation"], 3);
        Mat t = matrix(config["translation"], 3);
        require(norm(r*r.t() - Mat::eye(3,3,CV_64F)) < 0.0001 &&
                determinant(r) > 0 && norm(t) >= 0.1 && norm(t) <= 100000,
                "Invalid stereo camera geometry.");
        stereoRectify(k[0], distortion[0], k[1], distortion[1], size, r, t,
                      rotation[0], rotation[1], projection[0], projection[1], q,
                      CALIB_ZERO_DISPARITY, 0, size, &roi[0], &roi[1]);
        require(checkRange(q) && scale() > 0 && !roi[0].empty() && !roi[1].empty(),
                "Check camera order and horizontal alignment.");
    }

    double scale() const { return -projection[1].at<double>(0,3); }

    Mat rectify(Mat image, int side) const {
        Mat mx, my, result;
        initUndistortRectifyMap(k[side], distortion[side], rotation[side], projection[side],
                                image.size(), CV_32FC1, mx, my);
        remap(image, result, mx, my, INTER_LINEAR);
        return result;
    }
};

static Mat match(Mat a, Mat b, int minimum, int count, bool extend) {
    int width = a.cols;
    int before = extend && minimum >= 0 ? count : 0;
    int after = extend && minimum < 0 ? count : 0;
    if (extend) {
        copyMakeBorder(a, a, 0, 0, before, after, BORDER_REPLICATE);
        copyMakeBorder(b, b, 0, 0, before, after, BORDER_REPLICATE);
    }
    auto matcher = StereoSGBM::create(minimum, count, 5, 200, 800, 1, extend ? 63 : 0,
        extend ? 14 : 10, 50, 2, extend ? StereoSGBM::MODE_SGBM_3WAY : StereoSGBM::MODE_SGBM);
    Mat fixed, result;
    matcher->compute(a, b, fixed);
    fixed.colRange(before, before + width).convertTo(result, CV_32F, 1.0 / 16);
    return result;
}

static Mat textureError(const Mat& left, const Mat& right, const Mat& forward) {
    Mat mx(left.size(), CV_32F), my(left.size(), CV_32F);
    for (int y = 0; y < left.rows; ++y) {
        for (int x = 0; x < left.cols; ++x) {
            mx.at<float>(y,x) = x - forward.at<float>(y,x);
            my.at<float>(y,x) = y;
        }
    }
    Mat aligned, difference, mean, residual;
    remap(right, aligned, mx, my, INTER_LINEAR);
    subtract(left, aligned, difference, noArray(), CV_32F);
    blur(difference, mean, Size(7,7));
    absdiff(difference, mean, residual);
    blur(residual, residual, Size(3,3));
    return residual;
}

static val histogram(vector<double>& depths, int pixels) {
    require(depths.size() >= std::max(50.0, pixels * 0.02), "Too few consistent matches to estimate depth.");
    std::sort(depths.begin(), depths.end());
    auto percentile = [&](double fraction) {
        double index = fraction * (depths.size() - 1);
        int i = int(index);
        return depths[i] + (depths[i+1] - depths[i]) * (index - i);
    };
    double near = std::max(1.0, std::floor(percentile(0.02)*0.9));
    double far = std::max(near + 1, std::ceil(percentile(0.98)*1.1));
    vector<int> counts(32);
    for (double depth : depths) {
        if (depth >= near && depth <= far)
            ++counts[std::min(31, int(32 * (depth-near) / (far-near)))];
    }
    val result = val::object();
    result.set("near", near);
    result.set("far", far);
    result.set("counts", val::array(counts));
    return result;
}

static Mat rgba(val input) {
    return Mat(input["height"].as<int>(), input["width"].as<int>(), CV_8UC4,
               reinterpret_cast<void*>(input["ptr"].as<uintptr_t>()));
}

// OpenCV speckle filtering uses signed, sixteenth-pixel disparities.
// Zero denotes a rejected pixel. All eligible disparities are positive.
static Mat supportedMatches(Mat strict, Mat candidates) {
    const int initial = countNonZero(strict);
    if (!initial || initial >= 0.60 * strict.total()) return strict;

    // Avoid changing a sparse but coherent surface (e.g. a small foreground object).
    constexpr int maxIsland = 180;
    constexpr int maxStep = 12; // 0.75 px between neighboring matches
    Mat supported = strict.clone();
    filterSpeckles(supported, 0, maxIsland, maxStep);
    if (initial - countNonZero(supported) < 0.02 * initial) return strict;

    filterSpeckles(candidates, 0, maxIsland, maxStep);
    return countNonZero(candidates) > initial ? candidates : strict;
}

static val process(val left, val right, val config, bool preview, double near, double far);
static val asArray(const Mat& mat);
static val rowsOf(const Mat& mat);

static val reconstructRelative(val left, val right, val lens) {
    try {
        Mat images[] = {rgba(left), rgba(right)};
        Size size = images[0].size();
        require(size == images[1].size(), "The two photos must have the same dimensions.");
        const double focal = std::max(size.width, size.height);
        Mat k = (Mat_<double>(3, 3) << focal, 0, (size.width - 1) / 2.0,
            0, focal, (size.height - 1) / 2.0, 0, 0, 1);
        Mat distortion = Mat::zeros(1, 5, CV_64F);
        if (!lens.isUndefined() && !lens.isNull()) {
            k = matrix(lens["matrix"], 3);
            distortion = matrix(lens["distortion"], 1);
        }

        auto detector = ORB::create(2400);
        vector<KeyPoint> keypoints[2];
        Mat descriptors[2];
        for (int side = 0; side < 2; ++side) {
            Mat gray;
            cvtColor(images[side], gray, COLOR_RGBA2GRAY);
            detector->detectAndCompute(gray, noArray(), keypoints[side], descriptors[side]);
        }
        const char* detail = "Could not match enough scene detail. Retake both photos in good light and keep the same subject in view.";
        require(descriptors[0].rows >= 30 && descriptors[1].rows >= 30, detail);
        BFMatcher matcher(NORM_HAMMING);
        vector<vector<DMatch>> forward;
        vector<DMatch> reverse;
        matcher.knnMatch(descriptors[0], descriptors[1], forward, 2);
        matcher.match(descriptors[1], descriptors[0], reverse);
        vector<int> reverseIndex(descriptors[1].rows, -1);
        for (const auto& match : reverse) reverseIndex[match.queryIdx] = match.trainIdx;

        vector<Point2d> pixels[2], normalized[2];
        for (const auto& matches : forward) {
            if (matches.size() < 2) continue;
            const auto& match = matches[0];
            if (match.distance >= 0.8f * matches[1].distance ||
                    reverseIndex[match.trainIdx] != match.queryIdx) continue;
            pixels[0].push_back(keypoints[0][match.queryIdx].pt);
            pixels[1].push_back(keypoints[1][match.trainIdx].pt);
        }
        require(pixels[0].size() >= 30, detail);
        for (int side = 0; side < 2; ++side) undistortPoints(pixels[side], normalized[side], k, distortion);

        const char* motion = "Could not recover enough sideways movement. Retake both photos, move the phone sideways without turning, and keep the scene still.";
        Mat mask, rotation, translation;
        const Mat identity = Mat::eye(3, 3, CV_64F);
        const double threshold = 1.5 / std::min(k.at<double>(0, 0), k.at<double>(1, 1));
        Mat essential = findEssentialMat(normalized[0], normalized[1], identity, RANSAC, 0.999, threshold, 2000, mask);
        require(essential.rows == 3 && essential.cols == 3, motion);
        const int inliers = recoverPose(essential, normalized[0], normalized[1], identity, rotation, translation, mask);
        require(inliers >= 24 && inliers >= 0.2 * pixels[0].size(), motion);

        Mat projection[2] = {Mat::eye(3, 4, CV_64F), Mat()};
        hconcat(rotation, translation, projection[1]);
        Mat homogeneous;
        triangulatePoints(projection[0], projection[1], normalized[0], normalized[1], homogeneous);
        Matx33d rightRotation(rotation);
        const Vec3d rightTranslation(translation);
        vector<Vec3d> landmarks;
        for (int i = 0; i < homogeneous.cols; ++i) {
            if (!mask.at<uchar>(i)) continue;
            double w = homogeneous.at<double>(3, i);
            if (!std::isfinite(w) || std::abs(w) < 1e-9) continue;
            Vec3d p(homogeneous.at<double>(0, i) / w, homogeneous.at<double>(1, i) / w,
                    homogeneous.at<double>(2, i) / w);
            Vec3d q = rightRotation * p + rightTranslation;
            if (!(p[2] > 0 && q[2] > 0 && norm(p) < 50 && norm(q) < 50)) continue;
            if (norm(Point2d(p[0] / p[2], p[1] / p[2]) - normalized[0][i]) > threshold ||
                norm(Point2d(q[0] / q[2], q[1] / q[2]) - normalized[1][i]) > threshold) continue;
            landmarks.push_back(p);
        }
        require(landmarks.size() >= 24, motion);

        // The recovered translation has unit length. The dense cloud therefore
        // shares the sparse geometry's relative scale, with no millimeter conversion.
        val config = val::object();
        config.set("image_size", val::array(vector<int>{size.width, size.height}));
        config.set("left_matrix", rowsOf(k));
        config.set("right_matrix", rowsOf(k));
        config.set("left_distortion", asArray(distortion));
        config.set("right_distortion", asArray(distortion));
        config.set("rotation", rowsOf(rotation));
        config.set("translation", asArray(translation));

        Rig rig(config, size);
        const Matx33d rectifyLeft(rig.rotation[0]);
        vector<double> depths;
        for (const Vec3d& point : landmarks) {
            const double z = (rectifyLeft * point)[2];
            if (z > 0) depths.push_back(z);
        }
        require(depths.size() >= 24, motion);
        std::sort(depths.begin(), depths.end());
        const double near = 0.55 * depths[depths.size() / 10];
        const double far = 1.8 * depths[9 * depths.size() / 10];
        val result = process(left, right, config, false, near, far);
        const char* insufficient = "Too little of the scene could be reconstructed. Retake both photos with a still, textured subject in good light. Move the phone sideways without turning or zooming.";
        require(result.typeOf().as<std::string>() != "string", insufficient);
        require(result["points"]["length"].as<unsigned>() >= 6000, insufficient);
        return result;
    } catch (const std::exception& e) {
        return val(std::string(e.what()));
    }
}

static val rectifyPair(val left, val right, val config) {
    try {
        Mat images[] = {rgba(left), rgba(right)};
        Size size = images[0].size();
        require(size == images[1].size() && size.width == config["image_size"][0].as<int>() &&
                size.height == config["image_size"][1].as<int>(), "Image and calibration sizes differ.");
        Rig rig(config, size);
        const Mat& projection = rig.projection[0];
        const double fx = projection.at<double>(0, 0);
        val geometry = val::object();
        geometry.set("baseline", rig.scale() / fx);
        geometry.set("fx", fx);
        geometry.set("fy", projection.at<double>(1, 1));
        geometry.set("cx", projection.at<double>(0, 2));
        geometry.set("cy", projection.at<double>(1, 2));
        val result = val::object();
        result.set("geometry", geometry);
        for (int i = 0; i < 2; ++i) {
            Mat pixels = rig.rectify(images[i], i);
            result.set(i == 0 ? "left" : "right",
                val(emscripten::typed_memory_view(pixels.total() * pixels.elemSize(), pixels.data)).call<val>("slice"));
        }
        return result;
    } catch (const std::exception& e) {
        return val(std::string(e.what()));
    }
}

static val process(val left, val right, val config, bool preview, double near, double far) {
    try {
        Mat images[] = {rgba(left), rgba(right)};
        Size size = images[0].size();
        require(size == images[1].size() && size.width == config["image_size"][0].as<int>() &&
                size.height == config["image_size"][1].as<int>(), "Image and calibration sizes differ.");
        require(preview || (near > 0 && far > near && std::isfinite(far)), "Enter valid depth limits.");
        Rig rig(config, size);
        for (int i = 0; i < 2; ++i) {
            Mat source;
            cvtColor(images[i], source, preview ? COLOR_RGBA2GRAY : COLOR_RGBA2RGB);
            images[i] = rig.rectify(source, i);
        }
        double scale = rig.scale();
        int minimum = 0, count = 0;
        while (true) {
            if (preview) {
                count = size.width / 32 * 16;
                if (std::max(size.width, size.height) <= 800) break;
            } else {
                int limit = std::min(rig.roi[0].br().x, rig.roi[1].br().x) - rig.roi[1].x - 5;
                require(limit >= 15 && scale / far <= limit && std::isfinite(scale / near),
                        "Insufficient overlap. Increase the far depth.");
                minimum = std::max(0, int(std::floor(scale / far)) - 1);
                int maximum = std::min(limit, int(std::ceil(std::min(scale / near, double(limit)))) + 1);
                count = std::min((maximum - minimum + 16) / 16, (limit + 1) / 16) * 16;
                minimum = std::min(minimum, limit - count + 1);
                if (double(size.area()) * count <= 450000000) break;
            }
            for (int i = 0; i < 2; ++i) {
                pyrDown(images[i], images[i]);
                Rect& roi = rig.roi[i];
                auto half = [](Point p) { return Point((p.x+1)/2, (p.y+1)/2); };
                roi = Rect(half(roi.tl()), half(roi.br()));
            }
            size = images[0].size();
            scale /= 2;
            rig.q.colRange(0,3) *= 2;
        }
        require(count >= 16 && size.height >= 5, "Images too small for stereo matching.");
        Mat gray[] = {images[0], images[1]};
        Mat standard, median, texture, xyz;
        if (!preview) {
            for (int i = 0; i < 2; ++i) cvtColor(images[i], gray[i], COLOR_RGB2GRAY);
            standard = match(gray[0], gray[1], minimum, count, false);
        }
        Mat forward = match(gray[0], gray[1], minimum, count, true);
        int reverseMin = 1 - minimum - count;
        Mat reverse = match(gray[1], gray[0], reverseMin, count, true);
        if (!preview) {
            medianBlur(forward, median, 5);
            texture = textureError(gray[0], gray[1], forward);
            reprojectImageTo3D(forward, xyz, rig.q);
            for (Rect& roi : rig.roi) {
                roi.x += 2;
                roi.y += 2;
                roi.width -= 4;
                roi.height -= 4;
            }
        }
        vector<double> depths;
        vector<float> points;
        Mat strict, candidates;
        if (!preview) {
            strict = Mat::zeros(size, CV_16S);
            candidates = Mat::zeros(size, CV_16S);
        }
        for (int y = 0; y < size.height; ++y) {
            for (int x = 0; x < size.width; ++x) {
                float d = forward.at<float>(y,x);
                int rx = cvRound(x - d);
                if (d <= 0 || d < minimum || !rig.roi[0].contains(Point(x,y)) ||
                        !rig.roi[1].contains(Point(rx,y))) continue;
                float back = reverse.at<float>(y,rx);
                if (back < reverseMin || std::abs(d + back) > 0.75) continue;
                if (preview) {
                    if (d >= 1 && d < count - 1) depths.push_back(scale / d);
                    continue;
                }
                if (std::abs(d - median.at<float>(y,x)) >= 0.75) continue;
                Vec3f p = xyz.at<Vec3f>(y,x);
                if (!std::isfinite(p[0]) || !std::isfinite(p[1]) || !(p[2]>=near && p[2]<=far)) continue;
                float original = standard.at<float>(y,x);
                bool textured = texture.at<float>(y,x) <= 9;
                bool agrees = original >= minimum && std::abs(original-d) <= 0.5;
                short fixed = static_cast<short>(d * 16);
                if (textured && (original < minimum || std::abs(original-d) <= 1))
                    strict.at<short>(y,x) = fixed;
                // A poor photometric match requires tighter three-way agreement.
                if (textured || (agrees && std::abs(d + back) <= 0.5))
                    candidates.at<short>(y,x) = fixed;
            }
        }
        if (preview) return histogram(depths, size.area());
        Mat accepted = supportedMatches(strict, candidates);
        points.reserve(countNonZero(accepted)*6);
        for (int y = 0; y < size.height; ++y) {
            for (int x = 0; x < size.width; ++x) {
                if (!accepted.at<short>(y,x)) continue;
                Vec3f p = xyz.at<Vec3f>(y,x);
                Vec3b color = images[0].at<Vec3b>(y,x);
                points.insert(points.end(), {p[0],p[1],p[2],color[0]/255.f,color[1]/255.f,color[2]/255.f});
            }
        }
        require(!points.empty(), "No reliable depth matches. Check camera order, lighting and depth limits.");
        val result = val::object();
        result.set("coverage", points.size() / (6.0 * size.area()));
        result.set("points", val(emscripten::typed_memory_view(points.size(), points.data())).call<val>("slice"));
        return result;
    } catch (const std::exception& e) {
        return val(std::string(e.what()));
    }
}

static val asArray(const Mat& mat) {
    val result = val::array();
    for (size_t i = 0; i < mat.total(); ++i) result.set(i, mat.ptr<double>()[i]);
    return result;
}

static val rowsOf(const Mat& mat) {
    val result = val::array();
    for (int i = 0; i < mat.rows; ++i) result.set(i, asArray(mat.row(i)));
    return result;
}

// One module instance lives for a single job. Retain only corner coordinates between pairs.
class Checkerboards {
    Size size;
    vector<vector<Point2f>> leftViews, rightViews;
    vector<int> skipped;
public:
    val add(val left, val right, int cols, int rows) {
        try {
            Size pattern(cols, rows);
            require(cols >= 3 && rows >= 3 && cols <= 20 && rows <= 20 && cols != rows,
                    "Use a rectangular grid of 3 to 20 inner corners per side.");
            Mat l = rgba(left), r = rgba(right);
            if (size.empty()) size = l.size();
            require(size == l.size() && size == r.size(), "All calibration images must have the same dimensions.");
            Mat grayL, grayR;
            cvtColor(l, grayL, COLOR_RGBA2GRAY);
            cvtColor(r, grayR, COLOR_RGBA2GRAY);
            vector<Point2f> a, b;
            if (!findChessboardCornersSB(grayL, pattern, a) || !findChessboardCornersSB(grayR, pattern, b)) {
                skipped.push_back(leftViews.size() + skipped.size() + 1);
            } else {
                if ((a[cols-1]-a[0]).dot(b[cols-1]-b[0]) < 0) std::reverse(b.begin(), b.end());
                leftViews.push_back(a);
                rightViews.push_back(b);
            }
            return val(true);
        } catch (const std::exception& e) {
            return val(std::string(e.what()));
        }
    }

    val solve(int cols, int rows, double square) {
        try {
            require(leftViews.size() >= 10, "Need at least 10 pairs with the entire checkerboard visible.");
            require(square >= 0.1 && square <= 1000, "Check the square size in millimeters.");
            vector<Point3f> grid;
            for (int y = 0; y < rows; ++y)
                for (int x = 0; x < cols; ++x) grid.emplace_back(x*square, y*square, 0);
            vector<vector<Point3f>> objects(leftViews.size(), grid);
            Mat a,b,d1,d2,r,t;
            val rms = val::object();
            rms.set("left", calibrateCamera(objects, leftViews, size, a, d1, noArray(), noArray()));
            rms.set("right", calibrateCamera(objects, rightViews, size, b, d2, noArray(), noArray()));
            rms.set("stereo", stereoCalibrate(objects, leftViews, rightViews, a,d1,b,d2,size,
                                              r,t,noArray(),noArray(),CALIB_FIX_INTRINSIC));
            val result = val::object();
            result.set("version", 1);
            result.set("units", std::string("mm"));
            result.set("image_size", val::array(vector<int>{size.width,size.height}));
            result.set("left_matrix", rowsOf(a));
            result.set("right_matrix", rowsOf(b));
            result.set("left_distortion", asArray(d1));
            result.set("right_distortion", asArray(d2));
            result.set("rotation", rowsOf(r));
            result.set("translation", asArray(t));
            result.set("rms_px", rms);
            result.set("accepted_pairs", int(leftViews.size()));
            result.set("skipped_pairs", val::array(skipped));
            Rig validation(result, size);
            return result;
        } catch (const std::exception& e) {
            return val(std::string(e.what()));
        }
    }
};

EMSCRIPTEN_BINDINGS(stereo) {
    emscripten::function("process", &process);
    emscripten::function("rectifyPair", &rectifyPair);
    emscripten::function("reconstructRelative", &reconstructRelative);
    emscripten::class_<Checkerboards>("Checkerboards")
        .constructor<>()
        .function("add", &Checkerboards::add)
        .function("solve", &Checkerboards::solve);
}
