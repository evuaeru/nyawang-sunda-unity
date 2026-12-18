#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <dshow.h>
#include <objbase.h>
#include <vector>
#include <string>
#include <mutex>
#include <atomic>
#include <thread>
#include <condition_variable>
#include <cmath>
#include <cstdlib>
#include <cstring>

#pragma comment(lib, "strmiids.lib")
#pragma comment(lib, "ole32.lib")
#pragma comment(lib, "oleaut32.lib")

namespace {

MIDL_INTERFACE("0579154A-2B53-4994-B0D0-E773148EFF85")
ISampleGrabberCB : public IUnknown {
public:
    virtual HRESULT STDMETHODCALLTYPE SampleCB(double SampleTime, IMediaSample* pSample) = 0;
    virtual HRESULT STDMETHODCALLTYPE BufferCB(double SampleTime, BYTE* pBuffer, long BufferLen) = 0;
};

MIDL_INTERFACE("6B652FFF-11FE-4fce-92AD-0266B5D7C78F")
ISampleGrabber : public IUnknown {
public:
    virtual HRESULT STDMETHODCALLTYPE SetOneShot(BOOL OneShot) = 0;
    virtual HRESULT STDMETHODCALLTYPE SetMediaType(const AM_MEDIA_TYPE* pType) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetConnectedMediaType(AM_MEDIA_TYPE* pType) = 0;
    virtual HRESULT STDMETHODCALLTYPE SetBufferSamples(BOOL BufferThem) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetCurrentBuffer(long* pBufferSize, long* pBuffer) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetCurrentSample(IMediaSample** ppSample) = 0;
    virtual HRESULT STDMETHODCALLTYPE SetCallback(ISampleGrabberCB* pCallback, long WhichMethodToCallback) = 0;
};

static const CLSID CLSID_SampleGrabber_L = { 0xC1F400A0, 0x3F08, 0x11d3, { 0x9F, 0x0B, 0x00, 0x60, 0x08, 0x03, 0x9E, 0x37 } };
static const CLSID CLSID_NullRenderer_L  = { 0xC1F400A4, 0x3F08, 0x11d3, { 0x9F, 0x0B, 0x00, 0x60, 0x08, 0x03, 0x9E, 0x37 } };
static const IID IID_ISampleGrabber_L    = { 0x6B652FFF, 0x11FE, 0x4fce, { 0x92, 0xAD, 0x02, 0x66, 0xB5, 0xD7, 0xC7, 0x8F } };
static const IID IID_ISampleGrabberCB_L  = { 0x0579154A, 0x2B53, 0x4994, { 0xB0, 0xD0, 0xE7, 0x73, 0x14, 0x8E, 0xFF, 0x85 } };

std::string WideToUtf8(const wchar_t* wstr) {
    if (!wstr || !wstr[0]) return std::string();
    int len = WideCharToMultiByte(CP_UTF8, 0, wstr, -1, nullptr, 0, nullptr, nullptr);
    if (len <= 1) return std::string();
    std::string out(len - 1, '\0');
    WideCharToMultiByte(CP_UTF8, 0, wstr, -1, &out[0], len, nullptr, nullptr);
    return out;
}

class SampleGrabberCallback final : public ISampleGrabberCB {
public:
    std::atomic<long> refs{ 1 };
    std::atomic<bool> active{ true };
    std::mutex frameMutex;
    std::vector<unsigned char> rgbaBuffer;
    int width = 0;
    int height = 0;
    int bitCount = 32;
    bool topDown = false;
    std::atomic<int> frameSeq{ 0 };
    std::atomic<int> lastSampleNonBlack{ 0 };
    std::atomic<int> lastFrameActive{ 0 };

    ULONG STDMETHODCALLTYPE AddRef() override {
        return static_cast<ULONG>(++refs);
    }

    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = static_cast<ULONG>(--refs);
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppv) override {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_ISampleGrabberCB_L) {
            *ppv = static_cast<ISampleGrabberCB*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    HRESULT STDMETHODCALLTYPE BufferCB(double, BYTE*, long) override {
        return S_OK;
    }

    HRESULT STDMETHODCALLTYPE SampleCB(double, IMediaSample* pSample) override {
        if (!active.load(std::memory_order_acquire) || !pSample) return S_OK;

        BYTE* src = nullptr;
        long srcLen = pSample->GetActualDataLength();
        if (FAILED(pSample->GetPointer(&src)) || !src || srcLen <= 0) return S_OK;

        const int w = width;
        const int h = height;
        const int bpp = bitCount;
        if (w <= 0 || h <= 0) return S_OK;

        const int bytesPerPixel = (bpp == 24) ? 3 : 4;
        const size_t srcRowBytes = static_cast<size_t>(w) * bytesPerPixel;
        const size_t needed = srcRowBytes * static_cast<size_t>(h);
        if (static_cast<size_t>(srcLen) < needed) return S_OK;

        std::lock_guard<std::mutex> lock(frameMutex);
        const size_t dstSize = static_cast<size_t>(w) * static_cast<size_t>(h) * 4;
        if (rgbaBuffer.size() != dstSize) {
            rgbaBuffer.resize(dstSize);
        }

        // Convert DirectShow BGRA/BGR rows into Unity bottom-up RGBA32 with opaque alpha.
        for (int y = 0; y < h; ++y) {
            const int srcY = topDown ? (h - 1 - y) : y;
            const BYTE* rowSrc = src + static_cast<size_t>(srcY) * srcRowBytes;
            unsigned char* rowDst = rgbaBuffer.data() + static_cast<size_t>(y) * static_cast<size_t>(w) * 4;

            if (bytesPerPixel == 4) {
                for (int x = 0; x < w; ++x) {
                    const size_t si = static_cast<size_t>(x) * 4;
                    rowDst[si + 0] = rowSrc[si + 2]; // R
                    rowDst[si + 1] = rowSrc[si + 1]; // G
                    rowDst[si + 2] = rowSrc[si + 0]; // B
                    rowDst[si + 3] = 255;            // A
                }
            } else {
                for (int x = 0; x < w; ++x) {
                    const size_t si = static_cast<size_t>(x) * 3;
                    const size_t di = static_cast<size_t>(x) * 4;
                    rowDst[di + 0] = rowSrc[si + 2];
                    rowDst[di + 1] = rowSrc[si + 1];
                    rowDst[di + 2] = rowSrc[si + 0];
                    rowDst[di + 3] = 255;
                }
            }
        }

        // Sample outer/perimeter grid (avoids mistaking vivo center standby ring for live video)
        int nonBlack = 0;
        int outerNonBlack = 0;
        const int cols = 6;
        const int rows = 6;
        for (int gy = 0; gy < rows; ++gy) {
            int py = (h * (gy + 1)) / (rows + 1);
            for (int gx = 0; gx < cols; ++gx) {
                int px = (w * (gx + 1)) / (cols + 1);
                const size_t idx = (static_cast<size_t>(py) * w + px) * 4;
                int sum = static_cast<int>(rgbaBuffer[idx]) + rgbaBuffer[idx + 1] + rgbaBuffer[idx + 2];
                if (sum > 22) {
                    ++nonBlack;
                    bool inCenterSpinnerBox = (px > w * 42 / 100 && px < w * 58 / 100 && py > h * 40 / 100 && py < h * 60 / 100);
                    if (!inCenterSpinnerBox) ++outerNonBlack;
                }
            }
        }

        lastSampleNonBlack.store(nonBlack, std::memory_order_relaxed);
        lastFrameActive.store(outerNonBlack >= 2 ? 1 : 0, std::memory_order_relaxed);
        frameSeq.fetch_add(1, std::memory_order_release);
        return S_OK;
    }
};

struct CameraRuntimeState {
    std::mutex apiMutex;
    std::vector<std::string> deviceNames;

    IGraphBuilder* graph = nullptr;
    ICaptureGraphBuilder2* builder = nullptr;
    IBaseFilter* captureFilter = nullptr;
    IBaseFilter* grabberFilter = nullptr;
    IBaseFilter* nullFilter = nullptr;
    ISampleGrabber* grabber = nullptr;
    IMediaControl* mediaControl = nullptr;
    SampleGrabberCallback* callback = nullptr;

    std::thread* workerThread = nullptr;
    std::mutex workerMutex;
    std::condition_variable workerCv;
    bool workerCommandPending = false;
    bool workerCloseRequested = false;
    bool workerOpenRequested = false;
    int reqDeviceIndex = 0;
    int reqPrefWidth = 1280;
    int reqPrefHeight = 720;
    bool reqDone = false;
    int reqResult = 0;

    int connectedWidth = 0;
    int connectedHeight = 0;
    int activeDeviceIndex = -1;
    int lastReadSeq = 0;
};

CameraRuntimeState& State() {
    static CameraRuntimeState s;
    return s;
}

void EnumerateDevicesInternal(std::vector<std::string>& outNames) {
    outNames.clear();
    HRESULT hrCo = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
    bool shouldUninit = (hrCo == S_OK || hrCo == S_FALSE);

    ICreateDevEnum* devEnum = nullptr;
    if (SUCCEEDED(CoCreateInstance(CLSID_SystemDeviceEnum, nullptr, CLSCTX_INPROC_SERVER, IID_ICreateDevEnum, reinterpret_cast<void**>(&devEnum))) && devEnum) {
        IEnumMoniker* enumMon = nullptr;
        if (devEnum->CreateClassEnumerator(CLSID_VideoInputDeviceCategory, &enumMon, 0) == S_OK && enumMon) {
            IMoniker* mon = nullptr;
            while (enumMon->Next(1, &mon, nullptr) == S_OK) {
                IPropertyBag* prop = nullptr;
                std::string friendly = "Kamera DirectShow";
                if (SUCCEEDED(mon->BindToStorage(0, 0, IID_IPropertyBag, reinterpret_cast<void**>(&prop))) && prop) {
                    VARIANT v;
                    VariantInit(&v);
                    if (SUCCEEDED(prop->Read(L"FriendlyName", &v, 0)) && v.vt == VT_BSTR && v.bstrVal) {
                        std::string conv = WideToUtf8(v.bstrVal);
                        if (!conv.empty()) friendly = conv;
                    }
                    VariantClear(&v);
                    prop->Release();
                }
                outNames.push_back(friendly);
                mon->Release();
            }
            enumMon->Release();
        }
        devEnum->Release();
    }

    if (shouldUninit) CoUninitialize();
}

void TeardownGraphInternal(CameraRuntimeState& s) {
    if (s.callback) {
        s.callback->active.store(false, std::memory_order_release);
    }
    if (s.mediaControl) {
        s.mediaControl->Stop();
    }
    if (s.grabber) {
        s.grabber->SetCallback(nullptr, 0);
        s.grabber->Release();
        s.grabber = nullptr;
    }
    if (s.callback) {
        s.callback->Release();
        s.callback = nullptr;
    }
    if (s.mediaControl) {
        s.mediaControl->Release();
        s.mediaControl = nullptr;
    }
    if (s.nullFilter) {
        s.nullFilter->Release();
        s.nullFilter = nullptr;
    }
    if (s.grabberFilter) {
        s.grabberFilter->Release();
        s.grabberFilter = nullptr;
    }
    if (s.captureFilter) {
        s.captureFilter->Release();
        s.captureFilter = nullptr;
    }
    if (s.builder) {
        s.builder->Release();
        s.builder = nullptr;
    }
    if (s.graph) {
        s.graph->Release();
        s.graph = nullptr;
    }
    s.connectedWidth = 0;
    s.connectedHeight = 0;
    s.activeDeviceIndex = -1;
    s.lastReadSeq = 0;
}

int OpenGraphInternal(CameraRuntimeState& s, int deviceIndex, int prefW, int prefH) {
    TeardownGraphInternal(s);

    ICreateDevEnum* devEnum = nullptr;
    if (FAILED(CoCreateInstance(CLSID_SystemDeviceEnum, nullptr, CLSCTX_INPROC_SERVER, IID_ICreateDevEnum, reinterpret_cast<void**>(&devEnum))) || !devEnum) {
        return -1;
    }

    IEnumMoniker* enumMon = nullptr;
    HRESULT hr = devEnum->CreateClassEnumerator(CLSID_VideoInputDeviceCategory, &enumMon, 0);
    if (hr != S_OK || !enumMon) {
        devEnum->Release();
        return -2;
    }

    IMoniker* mon = nullptr;
    IBaseFilter* cap = nullptr;
    int idx = 0;
    while (enumMon->Next(1, &mon, nullptr) == S_OK) {
        if (idx == deviceIndex) {
            mon->BindToObject(0, 0, IID_IBaseFilter, reinterpret_cast<void**>(&cap));
            mon->Release();
            break;
        }
        mon->Release();
        ++idx;
    }
    enumMon->Release();
    devEnum->Release();

    if (!cap) return -3;

    s.captureFilter = cap;
    if (FAILED(CoCreateInstance(CLSID_FilterGraph, nullptr, CLSCTX_INPROC_SERVER, IID_IGraphBuilder, reinterpret_cast<void**>(&s.graph))) ||
        FAILED(CoCreateInstance(CLSID_CaptureGraphBuilder2, nullptr, CLSCTX_INPROC_SERVER, IID_ICaptureGraphBuilder2, reinterpret_cast<void**>(&s.builder)))) {
        TeardownGraphInternal(s);
        return -4;
    }

    s.builder->SetFiltergraph(s.graph);
    s.graph->AddFilter(s.captureFilter, L"Capture");

    // Choose best stream capability matching RGB32 (critical for vivo Virtual Camera Filters.dll)
    IAMStreamConfig* pSC = nullptr;
    if (SUCCEEDED(s.builder->FindInterface(&PIN_CATEGORY_CAPTURE, &MEDIATYPE_Video, s.captureFilter, IID_IAMStreamConfig, reinterpret_cast<void**>(&pSC))) && pSC) {
        int cCount = 0, cSize = 0;
        if (SUCCEEDED(pSC->GetNumberOfCapabilities(&cCount, &cSize)) && cCount > 0 && cSize > 0) {
            AM_MEDIA_TYPE* bestMt = nullptr;
            int bestScore = -1000000;
            std::vector<BYTE> scc(static_cast<size_t>(cSize));

            for (int i = 0; i < cCount; ++i) {
                AM_MEDIA_TYPE* pmt = nullptr;
                if (SUCCEEDED(pSC->GetStreamCaps(i, &pmt, scc.data())) && pmt) {
                    VIDEOINFOHEADER* vih = (pmt->formattype == FORMAT_VideoInfo && pmt->pbFormat) ? reinterpret_cast<VIDEOINFOHEADER*>(pmt->pbFormat) : nullptr;
                    if (vih && vih->bmiHeader.biWidth > 0 && abs(vih->bmiHeader.biHeight) > 0) {
                        int w = vih->bmiHeader.biWidth;
                        int h = abs(vih->bmiHeader.biHeight);
                        int score = 0;
                        if (pmt->subtype == MEDIASUBTYPE_RGB32) score += 100000;
                        else if (pmt->subtype == MEDIASUBTYPE_RGB24) score += 80000;
                        else if (pmt->subtype == MEDIASUBTYPE_YUY2) score += 40000;
                        else if (pmt->subtype == MEDIASUBTYPE_NV12) score += 20000;

                        int dist = abs(w - prefW) + abs(h - prefH);
                        score -= dist;

                        if (score > bestScore) {
                            bestScore = score;
                            if (bestMt) {
                                if (bestMt->pbFormat) CoTaskMemFree(bestMt->pbFormat);
                                CoTaskMemFree(bestMt);
                            }
                            bestMt = pmt;
                            pmt = nullptr;
                        }
                    }
                    if (pmt) {
                        if (pmt->pbFormat) CoTaskMemFree(pmt->pbFormat);
                        CoTaskMemFree(pmt);
                    }
                }
            }

            if (bestMt) {
                pSC->SetFormat(bestMt);
                if (bestMt->pbFormat) CoTaskMemFree(bestMt->pbFormat);
                CoTaskMemFree(bestMt);
            }
        }
        pSC->Release();
    }

    if (FAILED(CoCreateInstance(CLSID_SampleGrabber_L, nullptr, CLSCTX_INPROC_SERVER, IID_IBaseFilter, reinterpret_cast<void**>(&s.grabberFilter))) ||
        FAILED(CoCreateInstance(CLSID_NullRenderer_L, nullptr, CLSCTX_INPROC_SERVER, IID_IBaseFilter, reinterpret_cast<void**>(&s.nullFilter)))) {
        TeardownGraphInternal(s);
        return -5;
    }

    s.graph->AddFilter(s.grabberFilter, L"SampleGrabber");
    s.graph->AddFilter(s.nullFilter, L"NullRenderer");

    if (FAILED(s.grabberFilter->QueryInterface(IID_ISampleGrabber_L, reinterpret_cast<void**>(&s.grabber))) || !s.grabber) {
        TeardownGraphInternal(s);
        return -6;
    }

    AM_MEDIA_TYPE sgMt = {};
    sgMt.majortype = MEDIATYPE_Video;
    sgMt.subtype = MEDIASUBTYPE_RGB32;
    sgMt.formattype = FORMAT_VideoInfo;
    s.grabber->SetMediaType(&sgMt);
    s.grabber->SetOneShot(FALSE);
    s.grabber->SetBufferSamples(FALSE);

    s.callback = new SampleGrabberCallback();
    s.grabber->SetCallback(s.callback, 0);

    HRESULT hrRender = s.builder->RenderStream(&PIN_CATEGORY_CAPTURE, &MEDIATYPE_Video, s.captureFilter, s.grabberFilter, s.nullFilter);
    if (FAILED(hrRender)) {
        TeardownGraphInternal(s);
        return -7;
    }

    AM_MEDIA_TYPE connMt = {};
    if (FAILED(s.grabber->GetConnectedMediaType(&connMt)) || connMt.formattype != FORMAT_VideoInfo || !connMt.pbFormat) {
        if (connMt.pbFormat) CoTaskMemFree(connMt.pbFormat);
        TeardownGraphInternal(s);
        return -8;
    }

    VIDEOINFOHEADER* cvih = reinterpret_cast<VIDEOINFOHEADER*>(connMt.pbFormat);
    int w = cvih->bmiHeader.biWidth;
    int rawH = cvih->bmiHeader.biHeight;
    int h = abs(rawH);
    int bpp = cvih->bmiHeader.biBitCount;
    CoTaskMemFree(connMt.pbFormat);

    if (w <= 16 || h <= 16 || (bpp != 24 && bpp != 32)) {
        TeardownGraphInternal(s);
        return -9;
    }

    s.callback->width = w;
    s.callback->height = h;
    s.callback->bitCount = bpp;
    s.callback->topDown = (rawH < 0);
    s.connectedWidth = w;
    s.connectedHeight = h;
    s.activeDeviceIndex = deviceIndex;

    if (FAILED(s.graph->QueryInterface(IID_IMediaControl, reinterpret_cast<void**>(&s.mediaControl))) || !s.mediaControl) {
        TeardownGraphInternal(s);
        return -10;
    }

    HRESULT hrRun = s.mediaControl->Run();
    if (FAILED(hrRun)) {
        TeardownGraphInternal(s);
        return -11;
    }

    return 0;
}

void EnsureWorkerThreadRunning(CameraRuntimeState& s) {
    if (s.workerThread) return;
    s.workerThread = new std::thread([&s]() {
        CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
        for (;;) {
            bool doOpen = false;
            bool doClose = false;
            int idx = 0, w = 1280, h = 720;
            {
                std::unique_lock<std::mutex> lk(s.workerMutex);
                s.workerCv.wait(lk, [&s]() { return s.workerCommandPending; });
                doOpen = s.workerOpenRequested;
                doClose = s.workerCloseRequested;
                idx = s.reqDeviceIndex;
                w = s.reqPrefWidth;
                h = s.reqPrefHeight;
                s.workerCommandPending = false;
                s.workerOpenRequested = false;
                s.workerCloseRequested = false;
            }

            int res = 0;
            if (doClose) {
                TeardownGraphInternal(s);
            } else if (doOpen) {
                res = OpenGraphInternal(s, idx, w, h);
            }

            {
                std::lock_guard<std::mutex> lk(s.workerMutex);
                s.reqResult = res;
                s.reqDone = true;
            }
            s.workerCv.notify_all();
        }
    });
    s.workerThread->detach();
}

int DispatchToWorker(bool isOpen, int deviceIndex, int prefW, int prefH) {
    CameraRuntimeState& s = State();
    EnsureWorkerThreadRunning(s);
    {
        std::lock_guard<std::mutex> lk(s.workerMutex);
        s.reqDone = false;
        s.reqResult = -99;
        s.workerOpenRequested = isOpen;
        s.workerCloseRequested = !isOpen;
        s.reqDeviceIndex = deviceIndex;
        s.reqPrefWidth = prefW;
        s.reqPrefHeight = prefH;
        s.workerCommandPending = true;
    }
    s.workerCv.notify_all();

    std::unique_lock<std::mutex> lk(s.workerMutex);
    if (!s.workerCv.wait_for(lk, std::chrono::milliseconds(4000), [&s]() { return s.reqDone; })) {
        return -100;
    }
    return s.reqResult;
}

} // namespace

extern "C" {

__declspec(dllexport) int NDS_RefreshDevices() {
    CameraRuntimeState& s = State();
    std::lock_guard<std::mutex> lock(s.apiMutex);
    EnumerateDevicesInternal(s.deviceNames);
    return static_cast<int>(s.deviceNames.size());
}

__declspec(dllexport) int NDS_GetDeviceName(int index, char* buf, int bufLen) {
    CameraRuntimeState& s = State();
    std::lock_guard<std::mutex> lock(s.apiMutex);
    if (index < 0 || index >= static_cast<int>(s.deviceNames.size())) return -1;
    const std::string& name = s.deviceNames[static_cast<size_t>(index)];
    if (!buf || bufLen <= 0) return static_cast<int>(name.size());
    const int copyLen = (static_cast<int>(name.size()) < bufLen - 1) ? static_cast<int>(name.size()) : (bufLen - 1);
    if (copyLen > 0) memcpy(buf, name.data(), static_cast<size_t>(copyLen));
    buf[copyLen] = '\0';
    return copyLen;
}

__declspec(dllexport) int NDS_Open(int deviceIndex, int preferredWidth, int preferredHeight) {
    CameraRuntimeState& s = State();
    std::lock_guard<std::mutex> lock(s.apiMutex);
    return DispatchToWorker(true, deviceIndex, preferredWidth > 0 ? preferredWidth : 1280, preferredHeight > 0 ? preferredHeight : 720);
}

__declspec(dllexport) void NDS_Close() {
    CameraRuntimeState& s = State();
    std::lock_guard<std::mutex> lock(s.apiMutex);
    DispatchToWorker(false, 0, 0, 0);
}

__declspec(dllexport) int NDS_IsOpen() {
    CameraRuntimeState& s = State();
    return (s.connectedWidth > 16 && s.connectedHeight > 16 && s.callback != nullptr) ? 1 : 0;
}

__declspec(dllexport) int NDS_GetWidth() {
    return State().connectedWidth;
}

__declspec(dllexport) int NDS_GetHeight() {
    return State().connectedHeight;
}

__declspec(dllexport) int NDS_GetFrameCount() {
    CameraRuntimeState& s = State();
    return s.callback ? s.callback->frameSeq.load(std::memory_order_acquire) : 0;
}

__declspec(dllexport) int NDS_GetLatestFrame(unsigned char* outRgba, int maxBytes, int* outNonZeroSample, int* outIsActiveVideo) {
    CameraRuntimeState& s = State();
    SampleGrabberCallback* cb = s.callback;
    if (!cb || !outRgba || maxBytes <= 0) return -1;

    int seq = cb->frameSeq.load(std::memory_order_acquire);
    if (seq <= 0) return 0;
    if (seq == s.lastReadSeq) return 0;

    std::lock_guard<std::mutex> lk(cb->frameMutex);
    if (cb->rgbaBuffer.empty()) return 0;
    size_t copySize = cb->rgbaBuffer.size();
    if (static_cast<size_t>(maxBytes) < copySize) return -2;

    memcpy(outRgba, cb->rgbaBuffer.data(), copySize);
    s.lastReadSeq = seq;
    if (outNonZeroSample) *outNonZeroSample = cb->lastSampleNonBlack.load(std::memory_order_relaxed);
    if (outIsActiveVideo) *outIsActiveVideo = cb->lastFrameActive.load(std::memory_order_relaxed);
    return 1;
}

} // extern "C"
