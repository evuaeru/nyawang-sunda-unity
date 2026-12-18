using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Managed wrapper for NyawangDirectShowCam.dll (Win64 DirectShow capture)
    /// that negotiates RGB32 streams cleanly so virtual cameras like vivo Virtual Camera
    /// deliver live frames without Unity WebCamTexture SampleCB buffer mismatches.
    /// </summary>
    public sealed class NativeDirectShowCamera : IDisposable
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private const string DllName = "NyawangDirectShowCam";

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_RefreshDevices();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_GetDeviceName(int index, byte[] buf, int bufLen);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_Open(int deviceIndex, int preferredWidth, int preferredHeight);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void NDS_Close();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_IsOpen();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_GetWidth();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_GetHeight();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_GetFrameCount();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int NDS_GetLatestFrame(byte[] outRgba, int maxBytes, out int outNonZeroSample, out int outIsActiveVideo);
#endif

        private readonly List<string> _deviceNames = new List<string>();
        private Texture2D _texture;
        private byte[] _stagingRgba;
        private bool _isOpen;
        private int _currentDeviceIndex = -1;
        private bool _isLikelyStandby;

        public static bool IsSupportedPlatform =>
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            true;
#else
            false;
#endif

        public bool IsOpen => _isOpen;
        public int DeviceCount => _deviceNames.Count;
        public int CurrentDeviceIndex => _currentDeviceIndex;
        public string CurrentDeviceName =>
            (_currentDeviceIndex >= 0 && _currentDeviceIndex < _deviceNames.Count)
                ? _deviceNames[_currentDeviceIndex]
                : string.Empty;
        public string GetDeviceName(int index) =>
            (index >= 0 && index < _deviceNames.Count) ? _deviceNames[index] : string.Empty;
        public Texture2D OutputTexture => _texture;
        public byte[] LatestRgbaBuffer => _stagingRgba;
        public int Width => _texture != null ? _texture.width : 0;
        public int Height => _texture != null ? _texture.height : 0;
        public bool IsLikelyStandby => _isLikelyStandby;

        public int FrameCount
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                try { return _isOpen ? NDS_GetFrameCount() : 0; }
                catch { return 0; }
#else
                return 0;
#endif
            }
        }

        public string[] RefreshDeviceNames()
        {
            _deviceNames.Clear();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                int count = NDS_RefreshDevices();
                byte[] buf = new byte[512];
                for (int i = 0; i < count; i++)
                {
                    int len = NDS_GetDeviceName(i, buf, buf.Length);
                    string name = len > 0 ? Encoding.UTF8.GetString(buf, 0, len) : $"Kamera {i + 1}";
                    _deviceNames.Add(name);
                }
            }
            catch
            {
                _deviceNames.Clear();
            }
#endif
            return _deviceNames.ToArray();
        }

        public bool OpenDevice(int deviceIndex, int preferredWidth = 1280, int preferredHeight = 720)
        {
            Close();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (deviceIndex < 0 || deviceIndex >= _deviceNames.Count) return false;
            try
            {
                int res = NDS_Open(deviceIndex, preferredWidth, preferredHeight);
                if (res != 0 || NDS_IsOpen() == 0)
                {
                    NDS_Close();
                    return false;
                }

                int w = NDS_GetWidth();
                int h = NDS_GetHeight();
                if (w <= 16 || h <= 16)
                {
                    NDS_Close();
                    return false;
                }

                EnsureTexture(w, h);
                _currentDeviceIndex = deviceIndex;
                _isOpen = true;
                _isLikelyStandby = true;
                return true;
            }
            catch
            {
                Close();
                return false;
            }
#else
            return false;
#endif
        }

        public bool UpdateTexture()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (!_isOpen || _texture == null || _stagingRgba == null) return false;
            try
            {
                int got = NDS_GetLatestFrame(_stagingRgba, _stagingRgba.Length, out int nonZero, out int isActive);
                if (got == 1)
                {
                    _texture.LoadRawTextureData(_stagingRgba);
                    _texture.Apply(false, false);
                    _isLikelyStandby = isActive == 0 && nonZero <= 6;
                    return true;
                }
            }
            catch
            {
                return false;
            }
#endif
            return false;
        }

        public void Close()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_isOpen)
            {
                try { NDS_Close(); }
                catch { }
            }
#endif
            _isOpen = false;
            _currentDeviceIndex = -1;
            _isLikelyStandby = false;
        }

        public void Dispose()
        {
            Close();
            if (_texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_texture);
                else UnityEngine.Object.DestroyImmediate(_texture);
                _texture = null;
            }
            _stagingRgba = null;
        }

        private void EnsureTexture(int width, int height)
        {
            int needed = width * height * 4;
            if (_stagingRgba == null || _stagingRgba.Length != needed)
            {
                _stagingRgba = new byte[needed];
            }

            if (_texture != null && (_texture.width != width || _texture.height != height))
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_texture);
                else UnityEngine.Object.DestroyImmediate(_texture);
                _texture = null;
            }

            if (_texture == null)
            {
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "NativeDirectShowPreview",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }
        }
    }
}
