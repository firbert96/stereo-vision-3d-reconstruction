#!/usr/bin/env bash
set -euo pipefail
: "${OPENCV_SRC:?Set OPENCV_SRC to the OpenCV 4.14.0 source directory}"
root=$(cd "$(dirname "$0")/.." && pwd)
build=${BUILD_DIR:-"$root/.wasm-build"}
mkdir -p "$build" "$root/public/wasm"
emcmake cmake -S "$OPENCV_SRC" -B "$build" -G Ninja \
  -DCPU_BASELINE= -DCPU_DISPATCH= -DCV_ENABLE_INTRINSICS=ON -DENABLE_PIC=OFF -DWITH_ADE=OFF \
  -DCMAKE_BUILD_TYPE=Release -DCMAKE_CXX_FLAGS="-msimd128 -fexceptions" \
  -DCMAKE_C_FLAGS="-msimd128" -DBUILD_LIST=calib3d,imgproc,core \
  -DBUILD_SHARED_LIBS=OFF -DBUILD_TESTS=OFF -DBUILD_PERF_TESTS=OFF \
  -DBUILD_EXAMPLES=OFF -DBUILD_opencv_apps=OFF -DBUILD_WITH_DEBUG_INFO=OFF \
  -DWITH_IPP=OFF -DWITH_OPENCL=OFF -DWITH_ITT=OFF -DWITH_LAPACK=OFF \
  -DWITH_EIGEN=OFF -DWITH_PTHREADS_PF=OFF -DWITH_QUIRC=OFF -DBUILD_ZLIB=ON
cmake --build "$build" --target opencv_calib3d -j "${JOBS:-6}"
includes=(-I"$build")
for module in core imgproc calib3d features2d flann; do
  includes+=(-I"$OPENCV_SRC/modules/$module/include")
done
em++ "$root/engine/stereo.cpp" "${includes[@]}" -std=c++17 -Oz -msimd128 -fexceptions \
  -lembind -L"$build/lib" -lopencv_calib3d -lopencv_features2d -lopencv_flann \
  -lopencv_imgproc -lopencv_core "$build/3rdparty/lib/libzlib.a" \
  -sALLOW_MEMORY_GROWTH=1 -sSTACK_SIZE=4194304 -sMODULARIZE=1 -sEXPORT_ES6=1 \
  -sENVIRONMENT=worker -sEXPORTED_FUNCTIONS=_malloc,_free -sEXPORTED_RUNTIME_METHODS=HEAPU8 \
  -o "$root/public/wasm/stereo.js"
