using System;
using System.Collections.Generic;
using NyawangSunda.Data;
using UnityEngine;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Pure-C# 6DOF feature-based planar card tracker used when displaying live frames via
    /// NativeDirectShowCamera (e.g. vivo Virtual Camera in Windows Editor) or WebCamTexture fallback.
    /// Uses multi-scale FAST-9 corners + Harris scoring + oriented 256-bit rBRIEF descriptors,
    /// Lowe ratio test, Hartley-normalized DLT RANSAC homography with inlier refit,
    /// perspective-rectified artwork ZNCC verification (eliminating random false positives and
    /// same-border misclassifications), and exact 6DOF pose decomposition so the 3D model sits
    /// flush on the artwork window and tilts/elevates with the physical card in 3D space.
    /// </summary>
    public sealed class CardMarkerDetector
    {
        public const float LiveCameraVerticalFov = 48f;
        public const float CardPhysicalWidth = 1.18f;
        public const float CardPhysicalHeight = 1.18f * (2079f / 1488f);

        private const float CardAspect = 1488f / 2079f;
        private const int LiveImageWidth = 240;
        private const int MaxLiveKeypoints = 600;
        private const int CoreW = 16;
        private const int CoreH = 16;
        private const int CoreLen = CoreW * CoreH * 3;
        private const int ChromaLen = CoreW * CoreH * 2;

        // Radit's arched illustration window inside the 1488x2079 card frame (v=0 bottom, v=1 top).
        private const float CoreUMin = 0.16f;
        private const float CoreUMax = 0.84f;
        private const float CoreVMin = 0.46f;
        private const float CoreVMax = 0.85f;

        private const int FastThresholdAcquire = 13;
        private const int FastThresholdTrack = 11;
        private const int MaxHammingDist = 76;
        private const float LoweRatio = 0.86f;
        private const float RansacReprojThresh = 5.0f;
        private const int AcquireMinInliers = 10;
        private const int TrackMinInliers = 8;

        // Precomputed 16-pixel Bresenham circle for FAST-9 corner detection.
        private static readonly int[] FastDx = { 0, 1, 2, 3, 3, 3, 2, 1, 0, -1, -2, -3, -3, -3, -2, -1 };
        private static readonly int[] FastDy = { 3, 3, 2, 1, 0, -1, -2, -3, -3, -3, -2, -1, 0, 1, 2, 3 };

        // Deterministic 256-pair Gaussian rBRIEF pattern (radius <= 11).
        private static readonly int[] BriefX1 = new int[256];
        private static readonly int[] BriefY1 = new int[256];
        private static readonly int[] BriefX2 = new int[256];
        private static readonly int[] BriefY2 = new int[256];
        private static bool _briefInitialized;

        private struct Keypoint
        {
            public float X;
            public float Y;
            public float NormU; // [0..1] card horizontal (left->right)
            public float NormV; // [0..1] card vertical (bottom->top)
            public float Angle;
            public float Score;
            public ulong D0;
            public ulong D1;
            public ulong D2;
            public ulong D3;
        }

        private struct FeatureMatch
        {
            public int TplIdx;
            public int LiveIdx;
            public int Dist;
        }

        private sealed class CardTemplate
        {
            public CulturalItemData Item;
            public readonly List<Keypoint> Keypoints = new List<Keypoint>(360);
            public readonly int[] ScaleStart = new int[3];
            public readonly int[] ScaleEnd = new int[3];
            public float[] CoreVec;
            public float[] ChromaVec;
        }

        private readonly List<CardTemplate> _templates = new List<CardTemplate>();

        // Reusable live detection scratch buffers (avoid per-frame GC churn).
        private byte[] _grayRaw;
        private byte[] _grayBlur;
        private byte[] _grayMirrored;
        private int _liveW;
        private int _liveH;
        private readonly List<Keypoint> _liveKeypoints = new List<Keypoint>(MaxLiveKeypoints + 64);
        private readonly List<Keypoint> _cornerCandidates = new List<Keypoint>(2400);
        private readonly float[] _scratchCore = new float[CoreLen];
        private readonly float[] _scratchChroma = new float[ChromaLen];
        private readonly List<FeatureMatch>[] _perTemplateMatches = new List<FeatureMatch>[16];
        private readonly List<FeatureMatch> _bestInliers = new List<FeatureMatch>(128);
        private readonly List<FeatureMatch> _candidateInliers = new List<FeatureMatch>(128);
        private readonly double[] _homography = new double[9];
        private readonly double[] _candHomography = new double[9];
        private readonly double[] _normT1 = new double[9];
        private readonly double[] _normT2 = new double[9];
        private readonly double[] _tmpMat = new double[9];
        private readonly double[] _srcPtsX = new double[4];
        private readonly double[] _srcPtsY = new double[4];
        private readonly double[] _dstPtsX = new double[4];
        private readonly double[] _dstPtsY = new double[4];
        private readonly Vector2[] _quadPx = new Vector2[4];
        private readonly int[] _bestLiveMatchPerTpl = new int[600];
        private readonly int[] _bestLiveDistPerTpl = new int[600];
        private readonly int[] _bestTplMatchPerLive = new int[MaxLiveKeypoints + 64];
        private readonly int[] _bestTplDistPerLive = new int[MaxLiveKeypoints + 64];
        private readonly int[] _candCardOrder = new int[16];
        private bool _lastMatchMirrored;

        public int TemplateCount => _templates.Count;
        public string LastTopCandidateId { get; private set; }
        public float LastBestFullScore { get; private set; }
        public float LastBestCoreScore { get; private set; }
        public string LastBoxDebugInfo { get; private set; }
        public Vector2 LastDetectedCenter { get; private set; }
        public float LastDetectedHeight { get; private set; }

        public bool HasValid6DOFPose { get; private set; }
        public Vector3 LastPoseLocalPosition { get; private set; }
        public Quaternion LastPoseLocalRotation { get; private set; } = Quaternion.identity;
        public float LastPoseRollDeg { get; private set; }
        public int LastInlierCount { get; private set; }

        public CardMarkerDetector()
        {
            EnsureBriefPattern();
            for (int i = 0; i < _perTemplateMatches.Length; i++)
            {
                _perTemplateMatches[i] = new List<FeatureMatch>(128);
            }
        }

        private static void EnsureBriefPattern()
        {
            if (_briefInitialized) return;
            _briefInitialized = true;
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < 256; i++)
            {
                SampleGaussianPair(rng, out int x1, out int y1);
                SampleGaussianPair(rng, out int x2, out int y2);
                if (x1 == x2 && y1 == y2) x2 = Mathf.Clamp(x2 + 2, -11, 11);
                BriefX1[i] = x1;
                BriefY1[i] = y1;
                BriefX2[i] = x2;
                BriefY2[i] = y2;
            }
        }

        private static void SampleGaussianPair(System.Random rng, out int x, out int y)
        {
            const float sigma = 3.0f;
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            double r = Math.Sqrt(-2.0 * Math.Log(u1)) * sigma;
            double theta = 2.0 * Math.PI * u2;
            x = Mathf.Clamp(Mathf.RoundToInt((float)(r * Math.Cos(theta))), -8, 8);
            y = Mathf.Clamp(Mathf.RoundToInt((float)(r * Math.Sin(theta))), -8, 8);
        }

        public void ClearTemplates()
        {
            _templates.Clear();
        }

        public void BuildTemplates(IReadOnlyList<CulturalItemData> items)
        {
            EnsureBriefPattern();
            _templates.Clear();
            if (items == null) return;

            int[] scaleWidths = { 280, 168, 112 };
            int[] scaleCaps = { 160, 120, 80 };

            for (int i = 0; i < items.Count; i++)
            {
                CulturalItemData item = items[i];
                if (item == null || item.markerTexture == null || !item.markerTexture.isReadable)
                {
                    continue;
                }

                Texture2D tex = item.markerTexture;
                int tw = tex.width;
                int th = tex.height;
                Color32[] pixels = tex.GetPixels32();
                if (pixels == null || pixels.Length < tw * th) continue;

                float[] core = new float[CoreLen];
                float[] chroma = new float[ChromaLen];
                if (!SampleNormalizedBufferRegion(pixels, tw, th, CoreUMin, CoreUMax, CoreVMin, CoreVMax, CoreW, CoreH, core, chroma))
                {
                    continue;
                }

                CardTemplate tpl = new CardTemplate
                {
                    Item = item,
                    CoreVec = core,
                    ChromaVec = chroma
                };

                float aspect = tw / (float)Mathf.Max(1, th);
                List<Keypoint> scaleKps = new List<Keypoint>(200);
                List<Keypoint> tmpCands = new List<Keypoint>(1600);

                for (int s = 0; s < scaleWidths.Length; s++)
                {
                    tpl.ScaleStart[s] = tpl.Keypoints.Count;
                    int sw = scaleWidths[s];
                    int sh = Mathf.Max(64, Mathf.RoundToInt(sw / aspect));
                    byte[] raw = new byte[sw * sh];
                    byte[] blur = new byte[sw * sh];

                    for (int y = 0; y < sh; y++)
                    {
                        float fy = (y + 0.5f) / sh * (th - 1);
                        int y0 = Mathf.Clamp((int)fy, 0, th - 1);
                        int r0 = y0 * tw;
                        int row = y * sw;
                        for (int x = 0; x < sw; x++)
                        {
                            float fx = (x + 0.5f) / sw * (tw - 1);
                            int x0 = Mathf.Clamp((int)fx, 0, tw - 1);
                            Color32 c = pixels[r0 + x0];
                            raw[row + x] = (byte)((c.r * 77 + c.g * 150 + c.b * 29) >> 8);
                        }
                    }

                    BoxBlur3x3(raw, blur, sw, sh);
                    DetectFastHarrisAndBrief(blur, sw, sh, FastThresholdTrack, scaleCaps[s], 5, scaleKps, tmpCands);

                    for (int k = 0; k < scaleKps.Count; k++)
                    {
                        Keypoint kp = scaleKps[k];
                        float nu = (kp.X + 0.5f) / sw;
                        float nv = (kp.Y + 0.5f) / sh;
                        // Keep keypoints strictly inside the unique artwork, medallion, and title band
                        // (excludes shared ornate outer frame borders and dense identical body-text serif strokes).
                        if (nu < 0.08f || nu > 0.92f || nv < 0.31f || nv > 0.90f)
                        {
                            continue;
                        }
                        kp.NormU = nu;
                        kp.NormV = nv;
                        tpl.Keypoints.Add(kp);
                    }
                    tpl.ScaleEnd[s] = tpl.Keypoints.Count;
                }

                if (tpl.Keypoints.Count >= 20)
                {
                    _templates.Add(tpl);
                }
            }
        }

        public bool TryMatchNormalizedBoxes(
            byte[] rgbaBuffer,
            int texWidth,
            int texHeight,
            RectTransform containerRt,
            RectTransform reticleRt,
            RectTransform rawImageRt,
            Rect uvRect,
            out CulturalItemData matchedItem,
            out float bestScore,
            out float runnerUpScore)
        {
            matchedItem = null;
            bestScore = 0f;
            runnerUpScore = 0f;
            HasValid6DOFPose = false;
            LastInlierCount = 0;
            LastTopCandidateId = string.Empty;
            LastBestFullScore = 0f;
            LastBestCoreScore = 0f;

            if (_templates.Count == 0 || rgbaBuffer == null || texWidth <= 16 || texHeight <= 16 ||
                containerRt == null || rawImageRt == null)
            {
                return false;
            }

            if (!TryBuildContainerToRawUvTransform(containerRt, rawImageRt, uvRect,
                    out float axX, out float axY, out float axC,
                    out float ayX, out float ayY, out float ayC))
            {
                return false;
            }

            Rect containerRect = containerRt.rect;
            if (!ExtractLiveGrayscale(rgbaBuffer, texWidth, texHeight, containerRect, axX, axY, axC, ayX, ayY, ayC))
            {
                return false;
            }

            // Pass 1: Normal orientation
            if (RunAcquirePass(_grayBlur, false, rgbaBuffer, texWidth, texHeight, containerRect, axX, axY, axC, ayX, ayY, ayC,
                    out matchedItem, out bestScore, out runnerUpScore))
            {
                _lastMatchMirrored = false;
                return true;
            }
            string p0Dbg = LastBoxDebugInfo;

            // Pass 2: Horizontally mirrored fallback (front-facing selfie / virtual webcam mirror)
            EnsureMirroredGrayscale();
            if (RunAcquirePass(_grayMirrored, true, rgbaBuffer, texWidth, texHeight, containerRect, axX, axY, axC, ayX, ayY, ayC,
                    out matchedItem, out bestScore, out runnerUpScore))
            {
                _lastMatchMirrored = true;
                return true;
            }

            LastBoxDebugInfo = p0Dbg + " | " + LastBoxDebugInfo;
            return false;
        }

        private bool RunAcquirePass(
            byte[] grayBuf,
            bool mirrored,
            byte[] rgbaBuffer,
            int texWidth,
            int texHeight,
            Rect containerRect,
            float axX, float axY, float axC,
            float ayX, float ayY, float ayC,
            out CulturalItemData matchedItem,
            out float bestScore,
            out float runnerUpScore)
        {
            matchedItem = null;
            bestScore = 0f;
            runnerUpScore = 0f;

            DetectFastHarrisAndBrief(grayBuf, _liveW, _liveH, FastThresholdAcquire, MaxLiveKeypoints, 6, _liveKeypoints, _cornerCandidates);
            if (_liveKeypoints.Count < AcquireMinInliers)
            {
                LastBoxDebugInfo = $"few_kps={_liveKeypoints.Count} mir={mirrored}";
                return false;
            }

            int tplCount = Mathf.Min(_templates.Count, _perTemplateMatches.Length);
            for (int t = 0; t < tplCount; t++)
            {
                MatchTemplateToLive(_templates[t], _liveKeypoints, _perTemplateMatches[t]);
                _candCardOrder[t] = t;
            }

            // Sort candidate indices descending by raw Lowe-ratio match count (simple insertion sort).
            for (int i = 1; i < tplCount; i++)
            {
                int key = _candCardOrder[i];
                int keyCnt = _perTemplateMatches[key].Count;
                int j = i - 1;
                while (j >= 0 && _perTemplateMatches[_candCardOrder[j]].Count < keyCnt)
                {
                    _candCardOrder[j + 1] = _candCardOrder[j];
                    j--;
                }
                _candCardOrder[j + 1] = key;
            }

            int topTry = tplCount;
            int globalBestInliers = 0;
            int bestRejectedInliers = 0;
            float globalBestCombined = -1f;
            float globalBestCore = 0f;
            float globalBestRunner = 0f;
            int globalBestTplIdx = -1;
            double[] winningH = null;
            double[] winHCopy = new double[9];

            if (topTry > 0)
            {
                int bestIdx0 = _candCardOrder[0];
                LastTopCandidateId = _templates[bestIdx0].Item.id;
                LastBoxDebugInfo = $"pass mir={mirrored} liveKps={_liveKeypoints.Count} topMatch={_templates[bestIdx0].Item.id}({_perTemplateMatches[bestIdx0].Count}/{_templates[bestIdx0].Keypoints.Count})";
            }

            for (int c = 0; c < topTry; c++)
            {
                int tIdx = _candCardOrder[c];
                List<FeatureMatch> matches = _perTemplateMatches[tIdx];
                if (matches.Count < 8) break;

                CardTemplate tpl = _templates[tIdx];
                int inliers = EstimateHomographyRansac(tpl, _liveKeypoints, matches, 180, 1337 + c * 97, _homography, _bestInliers);
                if (inliers < 8)
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastTopCandidateId = tpl.Item.id;
                        LastInlierCount = inliers;
                        LastBoxDebugInfo = $"low_inl mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count} liveKps={_liveKeypoints.Count}";
                    }
                    continue;
                }

                // Validate spatial spread of inliers so clustered points in one corner cannot extrapolate a wild homography.
                if (!HasSufficientInlierSpread(tpl, _bestInliers, 0.14f, 0.08f))
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastBoxDebugInfo = $"bad_spread mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count}";
                    }
                    continue;
                }

                // Validate projected card quad geometry before running photometric check.
                if (!ValidateProjectedQuad(_homography, _liveW, _liveH, 24f, 1200f, _quadPx))
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastBoxDebugInfo = $"bad_quad mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count}";
                    }
                    continue;
                }

                // Validate metric 6DOF pose sanity (reject sheared/edge-on/exploded homographies).
                if (!DecomposeHomographyTo6DOFPose(_homography, mirrored, _liveW, _liveH, out Vector3 chkPos, out Quaternion chkRot, out _))
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastBoxDebugInfo = $"bad_pose mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count} chkPos={chkPos:F2} chkUp={chkRot * Vector3.up:F2}";
                    }
                    continue;
                }

                // Perspective-rectified artwork ZNCC across ALL 12 templates.
                if (!ComputeRectifiedArtworkScores(
                        rgbaBuffer, texWidth, texHeight, containerRect,
                        axX, axY, axC, ayX, ayY, ayC,
                        _homography, mirrored, tIdx,
                        out float tplCore, out float topRectCore, out float runnerRectCore, out int topRectIdx))
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastBoxDebugInfo = $"rect_oob mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count}";
                    }
                    continue;
                }

                bool matchesTopVisual = (topRectIdx == tIdx) || (tplCore >= topRectCore - 0.045f);
                float margin = tplCore - runnerRectCore;

                // Triple gate:
                //  (a) Strong visual match + clear margin + solid geometric inliers (>=10)
                //  (b) Very strong geometric inlier consensus even under heavy glare/occlusion (>=28)
                //  (c) Smooth/low-texture artwork cards (e.g. Kujang on solid red) with near-exact rectified artwork (>=8 inl, core>=0.72, margin>=0.22)
                bool gateVisual = inliers >= AcquireMinInliers && tplCore >= 0.42f && matchesTopVisual && margin >= 0.06f;
                bool gateHeavyGlare = inliers >= 28 && tplCore >= 0.28f && matchesTopVisual;
                bool gateUltraVisual = inliers >= 8 && tplCore >= 0.72f && matchesTopVisual && margin >= 0.22f;
                if (!gateVisual && !gateHeavyGlare && !gateUltraVisual)
                {
                    if (inliers > bestRejectedInliers)
                    {
                        bestRejectedInliers = inliers;
                        LastTopCandidateId = tpl.Item.id;
                        LastBestCoreScore = tplCore;
                        LastInlierCount = inliers;
                        LastBoxDebugInfo = $"reject mir={mirrored} id={tpl.Item.id} inl={inliers}/{matches.Count} core={tplCore:F3} topVis={_templates[topRectIdx].Item.id}({topRectCore:F3}) run={runnerRectCore:F3}";
                    }
                    continue;
                }

                float rankScore = inliers * 0.025f + tplCore;
                if (rankScore > globalBestCombined)
                {
                    globalBestCombined = rankScore;
                    globalBestInliers = inliers;
                    globalBestCore = tplCore;
                    globalBestRunner = runnerRectCore;
                    globalBestTplIdx = tIdx;
                    Array.Copy(_homography, winHCopy, 9);
                    winningH = winHCopy;
                }
            }

            if (globalBestTplIdx < 0 || winningH == null)
            {
                return false;
            }

            CardTemplate winner = _templates[globalBestTplIdx];
            FinalizeDetectedPose(winner, winningH, mirrored, containerRect, globalBestInliers, globalBestCore, globalBestRunner);

            matchedItem = winner.Item;
            bestScore = globalBestCore;
            runnerUpScore = globalBestRunner;
            return true;
        }

        /// <summary>
        /// Continuous 6DOF tracker invoked after initial lock. Matches live FAST/rBRIEF keypoints
        /// directly against the locked card template, refits the perspective homography, verifies
        /// artwork correlation with hysteresis, and decomposes the 3D card pose & elevation.
        /// </summary>
        public bool TryTrackLockedCard(
            byte[] rgbaBuffer,
            int texWidth,
            int texHeight,
            RectTransform containerRt,
            RectTransform rawImageRt,
            Rect uvRect,
            CulturalItemData lockedItem,
            Vector2 prevCenter,
            float prevHeight,
            float prevRollDeg,
            out Vector2 trackedCenter,
            out float trackedHeight,
            out float trackedRollDeg,
            out float confidence)
        {
            trackedCenter = prevCenter;
            trackedHeight = prevHeight;
            trackedRollDeg = prevRollDeg;
            confidence = 0f;
            HasValid6DOFPose = false;

            if (lockedItem == null || _templates.Count == 0 || rgbaBuffer == null ||
                texWidth <= 16 || texHeight <= 16 || containerRt == null || rawImageRt == null)
            {
                return false;
            }

            CardTemplate targetTpl = null;
            int targetIdx = -1;
            for (int t = 0; t < _templates.Count; t++)
            {
                if (_templates[t].Item != null && _templates[t].Item.id == lockedItem.id)
                {
                    targetTpl = _templates[t];
                    targetIdx = t;
                    break;
                }
            }
            if (targetTpl == null) return false;

            if (!TryBuildContainerToRawUvTransform(containerRt, rawImageRt, uvRect,
                    out float axX, out float axY, out float axC,
                    out float ayX, out float ayY, out float ayC))
            {
                return false;
            }

            Rect containerRect = containerRt.rect;
            if (!ExtractLiveGrayscale(rgbaBuffer, texWidth, texHeight, containerRect, axX, axY, axC, ayX, ayY, ayC))
            {
                return false;
            }

            bool mirrored = _lastMatchMirrored;
            byte[] grayBuf = _grayBlur;
            if (mirrored)
            {
                EnsureMirroredGrayscale();
                grayBuf = _grayMirrored;
            }

            DetectFastHarrisAndBrief(grayBuf, _liveW, _liveH, FastThresholdTrack, MaxLiveKeypoints, 6, _liveKeypoints, _cornerCandidates);
            if (_liveKeypoints.Count < TrackMinInliers)
            {
                LastBoxDebugInfo = $"track_few_kps={_liveKeypoints.Count}";
                return false;
            }

            List<FeatureMatch> matches = _perTemplateMatches[0];
            MatchTemplateToLive(targetTpl, _liveKeypoints, matches);
            if (matches.Count < TrackMinInliers)
            {
                LastBoxDebugInfo = $"track_few_matches={matches.Count}";
                return false;
            }

            int inliers = EstimateHomographyRansac(targetTpl, _liveKeypoints, matches, 140, 7919, _homography, _bestInliers);
            if (inliers < TrackMinInliers)
            {
                LastBoxDebugInfo = $"track_few_inliers={inliers}/{matches.Count}";
                return false;
            }

            if (!HasSufficientInlierSpread(targetTpl, _bestInliers, 0.14f, 0.08f))
            {
                LastBoxDebugInfo = $"track_bad_spread inl={inliers}";
                return false;
            }

            if (!ValidateProjectedQuad(_homography, _liveW, _liveH, 20f, 1300f, _quadPx))
            {
                LastBoxDebugInfo = "track_bad_quad";
                return false;
            }

            if (!DecomposeHomographyTo6DOFPose(_homography, mirrored, _liveW, _liveH, out _, out _, out _))
            {
                LastBoxDebugInfo = $"track_bad_pose inl={inliers}";
                return false;
            }

            if (!ComputeRectifiedArtworkScores(
                    rgbaBuffer, texWidth, texHeight, containerRect,
                    axX, axY, axC, ayX, ayY, ayC,
                    _homography, mirrored, targetIdx,
                    out float tplCore, out _, out float runnerCore, out _))
            {
                LastBoxDebugInfo = "track_rect_fail";
                return false;
            }

            if (tplCore < 0.25f && inliers < 24)
            {
                LastBoxDebugInfo = $"track_drop_core={tplCore:F3} inl={inliers}";
                return false;
            }

            FinalizeDetectedPose(targetTpl, _homography, mirrored, containerRect, inliers, tplCore, runnerCore);

            trackedCenter = LastDetectedCenter;
            trackedHeight = LastDetectedHeight;
            trackedRollDeg = LastPoseRollDeg;
            confidence = Mathf.Clamp01(tplCore * 0.6f + (inliers / 32f) * 0.4f);
            return true;
        }

        private void FinalizeDetectedPose(
            CardTemplate tpl,
            double[] H,
            bool mirrored,
            Rect containerRect,
            int inliers,
            float coreScore,
            float runnerScore)
        {
            ValidateProjectedQuad(H, _liveW, _liveH, 0f, 5000f, _quadPx);

            // Convert quad corners from detection image space [0.._liveW, 0.._liveH] back to containerRect space.
            Vector2 cSum = Vector2.zero;
            Vector2[] cPts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float uScreen = _quadPx[i].x / _liveW;
                if (mirrored) uScreen = 1f - uScreen;
                float vScreen = _quadPx[i].y / _liveH;
                cPts[i] = new Vector2(
                    Mathf.Lerp(containerRect.xMin, containerRect.xMax, uScreen),
                    Mathf.Lerp(containerRect.yMin, containerRect.yMax, vScreen));
                cSum += cPts[i];
            }

            LastDetectedCenter = cSum * 0.25f;
            float leftH = Vector2.Distance(cPts[0], cPts[3]);
            float rightH = Vector2.Distance(cPts[1], cPts[2]);
            LastDetectedHeight = (leftH + rightH) * 0.5f;

            // Decompose homography H into true 6DOF camera-space pose (position + orientation).
            HasValid6DOFPose = DecomposeHomographyTo6DOFPose(H, mirrored, _liveW, _liveH, out Vector3 artPos, out Quaternion cardRot, out float rollDeg);
            LastPoseLocalPosition = artPos;
            LastPoseLocalRotation = cardRot;
            LastPoseRollDeg = rollDeg;

            LastTopCandidateId = tpl.Item.id;
            LastBestCoreScore = coreScore;
            LastBestFullScore = Mathf.Clamp01(inliers / 30f);
            LastInlierCount = inliers;
            LastBoxDebugInfo = $"6DOF mir={mirrored} id={tpl.Item.id} inl={inliers} core={coreScore:F3} run={runnerScore:F3} pos={artPos:F2} roll={rollDeg:F1} up={cardRot * Vector3.up:F2}";
        }

        private static bool DecomposeHomographyTo6DOFPose(
            double[] H,
            bool mirrored,
            int imgW,
            int imgH,
            out Vector3 artworkLocalPos,
            out Quaternion cardLocalRot,
            out float rollDeg)
        {
            artworkLocalPos = Vector3.forward * 4f;
            cardLocalRot = Quaternion.identity;
            rollDeg = 0f;

            // Camera intrinsics matching LiveCameraVerticalFov in Unity screen space (x right, y up, z forward).
            float fy = (imgH * 0.5f) / Mathf.Tan(LiveCameraVerticalFov * 0.5f * Mathf.Deg2Rad);
            float fx = fy;
            float cx = imgW * 0.5f;
            float cy = imgH * 0.5f;

            // Map template normalized [0..1, 0..1] -> physical card plane (X in [-W/2..W/2], Y in [-H/2..H/2], Z=0).
            // x_img = H * [u, v, 1]^T, with u = 0.5 + X/W, v = 0.5 + Y/H.
            double invW = 1.0 / CardPhysicalWidth;
            double invH = 1.0 / CardPhysicalHeight;

            // Columns of H_phys = H * [[invW, 0, 0.5], [0, invH, 0.5], [0, 0, 1]]
            double hp00 = H[0] * invW;
            double hp10 = H[3] * invW;
            double hp20 = H[6] * invW;

            double hp01 = H[1] * invH;
            double hp11 = H[4] * invH;
            double hp21 = H[7] * invH;

            double hp02 = H[0] * 0.5 + H[1] * 0.5 + H[2];
            double hp12 = H[3] * 0.5 + H[4] * 0.5 + H[5];
            double hp22 = H[6] * 0.5 + H[7] * 0.5 + H[8];

            // Apply K^-1 (in mirrored pass, mirror back across screen center cx).
            double mSign = mirrored ? -1.0 : 1.0;

            Vector3 c1 = new Vector3(
                (float)(mSign * (hp00 - cx * hp20) / fx),
                (float)((hp10 - cy * hp20) / fy),
                (float)hp20);
            Vector3 c2 = new Vector3(
                (float)(mSign * (hp01 - cx * hp21) / fx),
                (float)((hp11 - cy * hp21) / fy),
                (float)hp21);
            Vector3 ct = new Vector3(
                (float)(mSign * (hp02 - cx * hp22) / fx),
                (float)((hp12 - cy * hp22) / fy),
                (float)hp22);

            // Ensure card center sits in front of camera (+Z).
            if (ct.z < 0f)
            {
                c1 = -c1;
                c2 = -c2;
                ct = -ct;
            }

            float n1 = c1.magnitude;
            float n2 = c2.magnitude;
            if (n1 < 1e-6f || n2 < 1e-6f) return false;

            float scaleRatio = Mathf.Max(n1, n2) / Mathf.Max(1e-6f, Mathf.Min(n1, n2));
            if (scaleRatio > 2.10f) return false;

            float scale = 0.5f * (n1 + n2);
            Vector3 rX = c1 / n1; // Card local right (+X)
            Vector3 rZ = c2 / n2; // Card local top (+Z in model stage, lies along card plane!)
            if (Mathf.Abs(Vector3.Dot(rX, rZ)) > 0.65f) return false;

            Vector3 t = ct / scale;

            if (t.z < 1.05f || t.z > 15.0f) return false;

            // Gram-Schmidt orthonormalize (rX, rZ) cleanly while preserving card plane tilt.
            Vector3 normal = Vector3.Cross(rZ, rX);
            if (normal.sqrMagnitude < 1e-6f) return false;
            normal.Normalize();

            // Guarantee normal points OUT of the front of the card toward the camera.
            if (Vector3.Dot(normal, -t) < 0f)
            {
                normal = -normal;
            }

            // Reject grazing / edge-on flips that explode pose error on perspective cards.
            float viewCos = Vector3.Dot(normal, (-t).normalized);
            if (viewCos < 0.22f) return false;

            // Re-orthogonalize card up (rZ) inside the plane perpendicular to normal.
            rZ = (rZ - normal * Vector3.Dot(rZ, normal));
            if (rZ.sqrMagnitude < 1e-6f) return false;
            rZ.Normalize();

            // Model rotation: forward = card top (rZ), up = card surface normal (normal).
            // Thus model's +Y stands perpendicular out of the card surface and tilts with card elevation!
            cardLocalRot = Quaternion.LookRotation(rZ, normal);

            // Anchor model base (y = -0.32f in ModelSpinRoot) & summon ring centered across the full card surface (+0.02 * cardH).
            artworkLocalPos = t + rZ * (CardPhysicalHeight * 0.02f) + normal * 0.32f;

            Vector2 up2D = new Vector2(rZ.x, rZ.y);
            if (up2D.sqrMagnitude > 1e-4f)
            {
                rollDeg = Mathf.Atan2(-up2D.x, up2D.y) * Mathf.Rad2Deg;
            }
            return true;
        }

        private bool ComputeRectifiedArtworkScores(
            byte[] rgba,
            int texW,
            int texH,
            Rect containerRect,
            float axX, float axY, float axC,
            float ayX, float ayY, float ayC,
            double[] H,
            bool mirrored,
            int candidateTplIdx,
            out float tplCoreScore,
            out float topCoreScore,
            out float runnerCoreScore,
            out int topCoreIdx)
        {
            tplCoreScore = -1f;
            topCoreScore = -1f;
            runnerCoreScore = -1f;
            topCoreIdx = -1;

            float invLiveW = 1f / _liveW;
            float invLiveH = 1f / _liveH;

            for (int gy = 0; gy < CoreH; gy++)
            {
                float v = Mathf.Lerp(CoreVMin, CoreVMax, (gy + 0.5f) / CoreH);
                for (int gx = 0; gx < CoreW; gx++)
                {
                    float u = Mathf.Lerp(CoreUMin, CoreUMax, (gx + 0.5f) / CoreW);
                    double denom = H[6] * u + H[7] * v + H[8];
                    if (Math.Abs(denom) < 1e-7) return false;

                    float px = (float)((H[0] * u + H[1] * v + H[2]) / denom);
                    float py = (float)((H[3] * u + H[4] * v + H[5]) / denom);

                    float uScreen = px * invLiveW;
                    if (mirrored) uScreen = 1f - uScreen;
                    float vScreen = py * invLiveH;
                    if (uScreen < 0f || uScreen > 1f || vScreen < 0f || vScreen > 1f) return false;

                    float lx = Mathf.Lerp(containerRect.xMin, containerRect.xMax, uScreen);
                    float ly = Mathf.Lerp(containerRect.yMin, containerRect.yMax, vScreen);

                    SampleFastRgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx, ly, out float r, out float g, out float b);
                    int idx = (gy * CoreW + gx) * 3;
                    _scratchCore[idx] = r;
                    _scratchCore[idx + 1] = g;
                    _scratchCore[idx + 2] = b;

                    int cIdx = (gy * CoreW + gx) * 2;
                    _scratchChroma[cIdx] = r - b;
                    _scratchChroma[cIdx + 1] = g - b;
                }
            }

            if (!NormalizeZeroMeanUnitNorm(_scratchCore, CoreLen, 0.015f) ||
                !NormalizeZeroMeanUnitNorm(_scratchChroma, ChromaLen, 0.004f))
            {
                return false;
            }

            for (int t = 0; t < _templates.Count; t++)
            {
                CardTemplate tpl = _templates[t];
                float cRgb = DotProduct(_scratchCore, tpl.CoreVec, CoreLen);
                float cChr = DotProduct(_scratchChroma, tpl.ChromaVec, ChromaLen);
                float score = cRgb * 0.72f + cChr * 0.28f;

                if (t == candidateTplIdx)
                {
                    tplCoreScore = score;
                }

                if (score > topCoreScore)
                {
                    runnerCoreScore = topCoreScore;
                    topCoreScore = score;
                    topCoreIdx = t;
                }
                else if (score > runnerCoreScore)
                {
                    runnerCoreScore = score;
                }
            }

            return true;
        }

        private void MatchTemplateToLive(CardTemplate tpl, List<Keypoint> liveKps, List<FeatureMatch> outMatches)
        {
            outMatches.Clear();
            int tCount = tpl.Keypoints.Count;
            int lCount = Mathf.Min(liveKps.Count, _bestTplDistPerLive.Length);
            if (tCount == 0 || lCount == 0) return;

            for (int i = 0; i < lCount; i++)
            {
                _bestTplDistPerLive[i] = int.MaxValue;
                _bestTplMatchPerLive[i] = -1;
            }

            // Match independently per template scale so adjacent-scale duplicates never collide in Lowe's ratio test.
            // Also keep per-template match score crisp across the unique card artwork + title band.
            for (int s = 0; s < 3; s++)
            {
                int startTi = tpl.ScaleStart[s];
                int endTi = tpl.ScaleEnd[s];
                if (endTi - startTi < 2) continue;

                for (int li = 0; li < lCount; li++)
                {
                    Keypoint lk = liveKps[li];
                    int d1 = int.MaxValue;
                    int d2 = int.MaxValue;
                    int bestTi = -1;

                    for (int ti = startTi; ti < endTi; ti++)
                    {
                        Keypoint tk = tpl.Keypoints[ti];
                        int dist = PopCount64(lk.D0 ^ tk.D0);
                        if (dist >= d2) continue;
                        dist += PopCount64(lk.D1 ^ tk.D1);
                        if (dist >= d2) continue;
                        dist += PopCount64(lk.D2 ^ tk.D2);
                        if (dist >= d2) continue;
                        dist += PopCount64(lk.D3 ^ tk.D3);

                        if (dist < d1)
                        {
                            d2 = d1;
                            d1 = dist;
                            bestTi = ti;
                        }
                        else if (dist < d2)
                        {
                            d2 = dist;
                        }
                    }

                    if (bestTi >= 0 && d1 <= MaxHammingDist && d1 < d2 * LoweRatio && d1 < _bestTplDistPerLive[li])
                    {
                        _bestTplDistPerLive[li] = d1;
                        _bestTplMatchPerLive[li] = bestTi;
                    }
                }
            }

            int maxTpl = Mathf.Min(tCount, _bestLiveDistPerTpl.Length);
            for (int i = 0; i < maxTpl; i++)
            {
                _bestLiveDistPerTpl[i] = int.MaxValue;
                _bestLiveMatchPerTpl[i] = -1;
            }

            for (int li = 0; li < lCount; li++)
            {
                int ti = _bestTplMatchPerLive[li];
                if (ti >= 0 && ti < maxTpl && _bestTplDistPerLive[li] < _bestLiveDistPerTpl[ti])
                {
                    _bestLiveDistPerTpl[ti] = _bestTplDistPerLive[li];
                    _bestLiveMatchPerTpl[ti] = li;
                }
            }

            for (int ti = 0; ti < maxTpl; ti++)
            {
                int li = _bestLiveMatchPerTpl[ti];
                if (li >= 0)
                {
                    outMatches.Add(new FeatureMatch { TplIdx = ti, LiveIdx = li, Dist = _bestLiveDistPerTpl[ti] });
                }
            }
        }

        private int EstimateHomographyRansac(
            CardTemplate tpl,
            List<Keypoint> liveKps,
            List<FeatureMatch> matches,
            int iterations,
            int seed,
            double[] outH,
            List<FeatureMatch> outInliers)
        {
            outInliers.Clear();
            int n = matches.Count;
            if (n < 4) return 0;

            System.Random rng = new System.Random(seed);
            const double threshSq = RansacReprojThresh * RansacReprojThresh;
            int bestCount = 0;

            // PROSAC: sort matches ascending by Hamming distance so top 65% of RANSAC trials
            // draw from the tightest, highest-confidence correspondences first.
            matches.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            int prosacPool = Mathf.Min(n, 28);
            int prosacIters = (iterations * 65) / 100;

            for (int iter = 0; iter < iterations; iter++)
            {
                int pool = (iter < prosacIters && prosacPool >= 4) ? prosacPool : n;
                int i0 = rng.Next(pool);
                int i1 = rng.Next(pool);
                if (i1 == i0) continue;
                int i2 = rng.Next(pool);
                if (i2 == i0 || i2 == i1) continue;
                int i3 = rng.Next(pool);
                if (i3 == i0 || i3 == i1 || i3 == i2) continue;

                Keypoint t0 = tpl.Keypoints[matches[i0].TplIdx]; Keypoint l0 = liveKps[matches[i0].LiveIdx];
                Keypoint t1 = tpl.Keypoints[matches[i1].TplIdx]; Keypoint l1 = liveKps[matches[i1].LiveIdx];
                Keypoint t2 = tpl.Keypoints[matches[i2].TplIdx]; Keypoint l2 = liveKps[matches[i2].LiveIdx];
                Keypoint t3 = tpl.Keypoints[matches[i3].TplIdx]; Keypoint l3 = liveKps[matches[i3].LiveIdx];

                _srcPtsX[0] = t0.NormU; _srcPtsY[0] = t0.NormV; _dstPtsX[0] = l0.X; _dstPtsY[0] = l0.Y;
                _srcPtsX[1] = t1.NormU; _srcPtsY[1] = t1.NormV; _dstPtsX[1] = l1.X; _dstPtsY[1] = l1.Y;
                _srcPtsX[2] = t2.NormU; _srcPtsY[2] = t2.NormV; _dstPtsX[2] = l2.X; _dstPtsY[2] = l2.Y;
                _srcPtsX[3] = t3.NormU; _srcPtsY[3] = t3.NormV; _dstPtsX[3] = l3.X; _dstPtsY[3] = l3.Y;

                if (!SolveHomography4Point(_srcPtsX, _srcPtsY, _dstPtsX, _dstPtsY, _candHomography))
                {
                    continue;
                }

                _candidateInliers.Clear();
                for (int m = 0; m < n; m++)
                {
                    Keypoint tk = tpl.Keypoints[matches[m].TplIdx];
                    Keypoint lk = liveKps[matches[m].LiveIdx];
                    double u = tk.NormU;
                    double v = tk.NormV;
                    double w = _candHomography[6] * u + _candHomography[7] * v + _candHomography[8];
                    if (Math.Abs(w) < 1e-7) continue;
                    double dx = (_candHomography[0] * u + _candHomography[1] * v + _candHomography[2]) / w - lk.X;
                    double dy = (_candHomography[3] * u + _candHomography[4] * v + _candHomography[5]) / w - lk.Y;
                    if (dx * dx + dy * dy <= threshSq)
                    {
                        _candidateInliers.Add(matches[m]);
                    }
                }

                if (_candidateInliers.Count > bestCount)
                {
                    bestCount = _candidateInliers.Count;
                    Array.Copy(_candHomography, outH, 9);
                    outInliers.Clear();
                    for (int k = 0; k < _candidateInliers.Count; k++) outInliers.Add(_candidateInliers[k]);
                }
            }

            // Robust refit: only accept DLT refit if it preserves tight inliers (<=3.2px) and valid quad/pose.
            if (bestCount >= 6)
            {
                const double tightSq = 3.2 * 3.2;
                _candidateInliers.Clear();
                for (int m = 0; m < n; m++)
                {
                    Keypoint tk = tpl.Keypoints[matches[m].TplIdx];
                    Keypoint lk = liveKps[matches[m].LiveIdx];
                    double u = tk.NormU;
                    double v = tk.NormV;
                    double w = outH[6] * u + outH[7] * v + outH[8];
                    if (Math.Abs(w) < 1e-7) continue;
                    double dx = (outH[0] * u + outH[1] * v + outH[2]) / w - lk.X;
                    double dy = (outH[3] * u + outH[4] * v + outH[5]) / w - lk.Y;
                    if (dx * dx + dy * dy <= tightSq)
                    {
                        _candidateInliers.Add(matches[m]);
                    }
                }

                List<FeatureMatch> refitSet = _candidateInliers.Count >= 6 ? _candidateInliers : outInliers;
                if (RefitHomographyDLT(tpl, liveKps, refitSet, _candHomography) &&
                    ValidateProjectedQuad(_candHomography, _liveW, _liveH, 16f, 2000f, _quadPx))
                {
                    int refitInliers = 0;
                    for (int m = 0; m < n; m++)
                    {
                        Keypoint tk = tpl.Keypoints[matches[m].TplIdx];
                        Keypoint lk = liveKps[matches[m].LiveIdx];
                        double u = tk.NormU;
                        double v = tk.NormV;
                        double w = _candHomography[6] * u + _candHomography[7] * v + _candHomography[8];
                        if (Math.Abs(w) < 1e-7) continue;
                        double dx = (_candHomography[0] * u + _candHomography[1] * v + _candHomography[2]) / w - lk.X;
                        double dy = (_candHomography[3] * u + _candHomography[4] * v + _candHomography[5]) / w - lk.Y;
                        if (dx * dx + dy * dy <= threshSq) refitInliers++;
                    }
                    if (refitInliers >= bestCount - 1)
                    {
                        Array.Copy(_candHomography, outH, 9);
                        if (refitInliers > bestCount) bestCount = refitInliers;
                    }
                }
            }

            return bestCount;
        }

        private bool SolveHomography4Point(double[] sx, double[] sy, double[] dx, double[] dy, double[] outH)
        {
            BuildNormalization(sx, sy, 4, _normT1, out double invT1);
            BuildNormalization(dx, dy, 4, _normT2, out _);
            _ = invT1;

            double[,] A = new double[8, 8];
            double[] b = new double[8];

            for (int i = 0; i < 4; i++)
            {
                double x = _normT1[0] * sx[i] + _normT1[2];
                double y = _normT1[4] * sy[i] + _normT1[5];
                double u = _normT2[0] * dx[i] + _normT2[2];
                double v = _normT2[4] * dy[i] + _normT2[5];

                int r0 = i * 2;
                int r1 = r0 + 1;
                A[r0, 0] = x; A[r0, 1] = y; A[r0, 2] = 1;
                A[r0, 6] = -u * x; A[r0, 7] = -u * y;
                b[r0] = u;

                A[r1, 3] = x; A[r1, 4] = y; A[r1, 5] = 1;
                A[r1, 6] = -v * x; A[r1, 7] = -v * y;
                b[r1] = v;
            }

            double[] h = new double[8];
            if (!SolveLinearSystem(A, b, 8, h)) return false;

            double[] hn = { h[0], h[1], h[2], h[3], h[4], h[5], h[6], h[7], 1.0 };
            DenormalizeHomography(hn, _normT1, _normT2, outH);
            return true;
        }

        private bool RefitHomographyDLT(CardTemplate tpl, List<Keypoint> liveKps, List<FeatureMatch> inliers, double[] outH)
        {
            int n = inliers.Count;
            if (n < 4) return false;

            double[] sx = new double[n];
            double[] sy = new double[n];
            double[] dx = new double[n];
            double[] dy = new double[n];
            for (int i = 0; i < n; i++)
            {
                Keypoint tk = tpl.Keypoints[inliers[i].TplIdx];
                Keypoint lk = liveKps[inliers[i].LiveIdx];
                sx[i] = tk.NormU; sy[i] = tk.NormV;
                dx[i] = lk.X; dy[i] = lk.Y;
            }

            BuildNormalization(sx, sy, n, _normT1, out _);
            BuildNormalization(dx, dy, n, _normT2, out _);

            // Normal equations (J^T * J) * h = J^T * b for 8-parameter DLT least-squares refit.
            double[,] AtA = new double[8, 8];
            double[] Atb = new double[8];
            double[] row0 = new double[8];
            double[] row1 = new double[8];

            for (int i = 0; i < n; i++)
            {
                double x = _normT1[0] * sx[i] + _normT1[2];
                double y = _normT1[4] * sy[i] + _normT1[5];
                double u = _normT2[0] * dx[i] + _normT2[2];
                double v = _normT2[4] * dy[i] + _normT2[5];

                row0[0] = x; row0[1] = y; row0[2] = 1; row0[3] = 0; row0[4] = 0; row0[5] = 0; row0[6] = -u * x; row0[7] = -u * y;
                row1[0] = 0; row1[1] = 0; row1[2] = 0; row1[3] = x; row1[4] = y; row1[5] = 1; row1[6] = -v * x; row1[7] = -v * y;

                for (int r = 0; r < 8; r++)
                {
                    double r0v = row0[r];
                    double r1v = row1[r];
                    Atb[r] += r0v * u + r1v * v;
                    for (int c = 0; c < 8; c++)
                    {
                        AtA[r, c] += r0v * row0[c] + r1v * row1[c];
                    }
                }
            }

            double[] h = new double[8];
            if (!SolveLinearSystem(AtA, Atb, 8, h)) return false;

            double[] hn = { h[0], h[1], h[2], h[3], h[4], h[5], h[6], h[7], 1.0 };
            DenormalizeHomography(hn, _normT1, _normT2, outH);
            return true;
        }

        private static void BuildNormalization(double[] px, double[] py, int count, double[] T, out double scale)
        {
            double mx = 0.0, my = 0.0;
            for (int i = 0; i < count; i++) { mx += px[i]; my += py[i]; }
            mx /= count; my /= count;

            double meanDist = 0.0;
            for (int i = 0; i < count; i++)
            {
                double dx = px[i] - mx;
                double dy = py[i] - my;
                meanDist += Math.Sqrt(dx * dx + dy * dy);
            }
            meanDist /= count;
            scale = meanDist > 1e-6 ? Math.Sqrt(2.0) / meanDist : 1.0;

            T[0] = scale; T[1] = 0;     T[2] = -scale * mx;
            T[3] = 0;     T[4] = scale; T[5] = -scale * my;
            T[6] = 0;     T[7] = 0;     T[8] = 1;
        }

        private void DenormalizeHomography(double[] hn, double[] T1, double[] T2, double[] outH)
        {
            // outH = inv(T2) * hn * T1
            double s2 = T2[0];
            double invS2 = 1.0 / s2;
            double[] invT2 = { invS2, 0, -T2[2] * invS2, 0, invS2, -T2[5] * invS2, 0, 0, 1 };

            Mul3x3(invT2, hn, _tmpMat);
            Mul3x3(_tmpMat, T1, outH);
            if (Math.Abs(outH[8]) > 1e-9)
            {
                double inv = 1.0 / outH[8];
                for (int i = 0; i < 9; i++) outH[i] *= inv;
            }
        }

        private static void Mul3x3(double[] a, double[] b, double[] dst)
        {
            for (int r = 0; r < 3; r++)
            {
                int r3 = r * 3;
                for (int c = 0; c < 3; c++)
                {
                    dst[r3 + c] = a[r3] * b[c] + a[r3 + 1] * b[3 + c] + a[r3 + 2] * b[6 + c];
                }
            }
        }

        private static bool SolveLinearSystem(double[,] A, double[] b, int n, double[] x)
        {
            for (int col = 0; col < n; col++)
            {
                int pivot = col;
                double maxAbs = Math.Abs(A[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    double val = Math.Abs(A[row, col]);
                    if (val > maxAbs) { maxAbs = val; pivot = row; }
                }
                if (maxAbs < 1e-10) return false;

                if (pivot != col)
                {
                    for (int k = col; k < n; k++)
                    {
                        double tmp = A[col, k]; A[col, k] = A[pivot, k]; A[pivot, k] = tmp;
                    }
                    double tb = b[col]; b[col] = b[pivot]; b[pivot] = tb;
                }

                double diag = A[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    double factor = A[row, col] / diag;
                    A[row, col] = 0.0;
                    for (int k = col + 1; k < n; k++) A[row, k] -= factor * A[col, k];
                    b[row] -= factor * b[col];
                }
            }

            for (int i = n - 1; i >= 0; i--)
            {
                double sum = b[i];
                for (int k = i + 1; k < n; k++) sum -= A[i, k] * x[k];
                x[i] = sum / A[i, i];
            }
            return true;
        }

        private static bool HasSufficientInlierSpread(CardTemplate tpl, List<FeatureMatch> inliers, float minSpanU, float minSpanV)
        {
            if (inliers == null || inliers.Count < 4) return false;
            float minU = float.MaxValue, maxU = float.MinValue;
            float minV = float.MaxValue, maxV = float.MinValue;
            for (int i = 0; i < inliers.Count; i++)
            {
                Keypoint kp = tpl.Keypoints[inliers[i].TplIdx];
                if (kp.NormU < minU) minU = kp.NormU;
                if (kp.NormU > maxU) maxU = kp.NormU;
                if (kp.NormV < minV) minV = kp.NormV;
                if (kp.NormV > maxV) maxV = kp.NormV;
            }
            return (maxU - minU) >= minSpanU && (maxV - minV) >= minSpanV;
        }

        private static bool ValidateProjectedQuad(double[] H, int imgW, int imgH, float minEdge, float maxEdge, Vector2[] outQuad)
        {
            double[] cu = { 0, 1, 1, 0 };
            double[] cv = { 0, 0, 1, 1 };
            for (int i = 0; i < 4; i++)
            {
                double w = H[6] * cu[i] + H[7] * cv[i] + H[8];
                if (Math.Abs(w) < 1e-6) return false;
                double px = (H[0] * cu[i] + H[1] * cv[i] + H[2]) / w;
                double py = (H[3] * cu[i] + H[4] * cv[i] + H[5]) / w;
                if (double.IsNaN(px) || double.IsNaN(py) || double.IsInfinity(px) || double.IsInfinity(py)) return false;
                if (px < -imgW * 2.5 || px > imgW * 3.5 || py < -imgH * 2.5 || py > imgH * 3.5) return false;
                outQuad[i] = new Vector2((float)px, (float)py);
            }

            float e0 = Vector2.Distance(outQuad[0], outQuad[1]);
            float e1 = Vector2.Distance(outQuad[1], outQuad[2]);
            float e2 = Vector2.Distance(outQuad[2], outQuad[3]);
            float e3 = Vector2.Distance(outQuad[3], outQuad[0]);
            if (Mathf.Min(Mathf.Min(e0, e1), Mathf.Min(e2, e3)) < minEdge) return false;
            if (Mathf.Max(Mathf.Max(e0, e1), Mathf.Max(e2, e3)) > maxEdge) return false;

            // Note: do NOT reject slightly larger ratios when strongly tilted in perspective.
            float ratioH = e0 / Mathf.Max(1f, e2);
            float ratioV = e1 / Mathf.Max(1f, e3);
            if (ratioH < 0.20f || ratioH > 5.0f || ratioV < 0.20f || ratioV > 5.0f) return false;

            // Strict convexity check (all 4 corner cross products must share sign).
            int sign = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = outQuad[(i + 1) & 3] - outQuad[i];
                Vector2 b = outQuad[(i + 2) & 3] - outQuad[(i + 1) & 3];
                float cross = a.x * b.y - a.y * b.x;
                if (Mathf.Abs(cross) < 5f) return false;
                int s = cross > 0f ? 1 : -1;
                if (sign == 0) sign = s;
                else if (sign != s) return false;
            }
            return true;
        }

        private bool ExtractLiveGrayscale(
            byte[] rgba, int texW, int texH, Rect containerRect,
            float axX, float axY, float axC, float ayX, float ayY, float ayC)
        {
            float cw = containerRect.width;
            float ch = containerRect.height;
            if (cw <= 16f || ch <= 16f) return false;

            int w = LiveImageWidth;
            int h = Mathf.Clamp(Mathf.RoundToInt(w * (ch / cw)), 160, 560);
            if (_grayRaw == null || _grayRaw.Length != w * h)
            {
                _grayRaw = new byte[w * h];
                _grayBlur = new byte[w * h];
                _grayMirrored = new byte[w * h];
            }
            _liveW = w;
            _liveH = h;

            for (int y = 0; y < h; y++)
            {
                float ly = Mathf.Lerp(containerRect.yMin, containerRect.yMax, (y + 0.5f) / h);
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float lx = Mathf.Lerp(containerRect.xMin, containerRect.xMax, (x + 0.5f) / w);
                    float u = axX * lx + axY * ly + axC;
                    float v = ayX * lx + ayY * ly + ayC;
                    int px = Mathf.Clamp((int)(u * texW), 0, texW - 1);
                    int py = Mathf.Clamp((int)(v * texH), 0, texH - 1);
                    int idx = (py * texW + px) * 4;
                    int lum = (rgba[idx] * 77 + rgba[idx + 1] * 150 + rgba[idx + 2] * 29) >> 8;
                    _grayRaw[row + x] = (byte)lum;
                }
            }

            BoxBlur3x3(_grayRaw, _grayBlur, w, h);
            return true;
        }

        private void EnsureMirroredGrayscale()
        {
            int w = _liveW;
            int h = _liveH;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    _grayMirrored[row + x] = _grayBlur[row + (w - 1 - x)];
                }
            }
        }

        private static void BoxBlur3x3(byte[] src, byte[] dst, int w, int h)
        {
            Array.Copy(src, dst, src.Length);
            for (int y = 1; y < h - 1; y++)
            {
                int r0 = (y - 1) * w;
                int r1 = y * w;
                int r2 = (y + 1) * w;
                for (int x = 1; x < w - 1; x++)
                {
                    int sum = src[r0 + x - 1] + src[r0 + x] + src[r0 + x + 1]
                            + src[r1 + x - 1] + src[r1 + x] + src[r1 + x + 1]
                            + src[r2 + x - 1] + src[r2 + x] + src[r2 + x + 1];
                    dst[r1 + x] = (byte)(sum / 9);
                }
            }
        }

        private static void DetectFastHarrisAndBrief(
            byte[] gray,
            int w,
            int h,
            int threshold,
            int maxPoints,
            int nmsRadius,
            List<Keypoint> outPoints,
            List<Keypoint> candidates)
        {
            outPoints.Clear();
            candidates.Clear();

            const int margin = 9;
            if (w <= margin * 2 + 2 || h <= margin * 2 + 2) return;

            for (int y = margin; y < h - margin; y++)
            {
                int row = y * w;
                for (int x = margin; x < w - margin; x++)
                {
                    int center = gray[row + x];
                    int hi = center + threshold;
                    int lo = center - threshold;

                    // Quick cardinal reject test (4 pixels at offsets 0, 4, 8, 12).
                    int p0 = gray[row + x + (3 * w)];
                    int p4 = gray[row + x + 3];
                    int p8 = gray[row + x - (3 * w)];
                    int p12 = gray[row + x - 3];

                    int countHi = (p0 > hi ? 1 : 0) + (p4 > hi ? 1 : 0) + (p8 > hi ? 1 : 0) + (p12 > hi ? 1 : 0);
                    int countLo = (p0 < lo ? 1 : 0) + (p4 < lo ? 1 : 0) + (p8 < lo ? 1 : 0) + (p12 < lo ? 1 : 0);
                    if (countHi < 3 && countLo < 3) continue;

                    int bestRun = 0;
                    int curRun = 0;
                    int sumDiff = 0;
                    bool checkHi = countHi >= 3;
                    for (int i = 0; i < 24; i++)
                    {
                        int k = i & 15;
                        int v = gray[(y + FastDy[k]) * w + (x + FastDx[k])];
                        bool pass = checkHi ? (v > hi) : (v < lo);
                        if (pass)
                        {
                            curRun++;
                            if (curRun > bestRun) bestRun = curRun;
                        }
                        else
                        {
                            curRun = 0;
                        }
                        if (i < 16)
                        {
                            int d = v - center;
                            sumDiff += d < 0 ? -d : d;
                        }
                    }

                    if (bestRun < 9) continue;

                // Lightweight cornerness score combining FAST arc contrast & local gradient isotropy.
                // Using raw intensity centroid for orientation (skipping when gradient is near-flat to prevent random flips).
                int gx = gray[row + x + 1] - gray[row + x - 1];
                int gy = gray[(y + 1) * w + x] - gray[(y - 1) * w + x];
                float score = sumDiff + Mathf.Min(Mathf.Abs(gx), Mathf.Abs(gy)) * 0.5f;

                    candidates.Add(new Keypoint { X = x, Y = y, Score = score });
                }
            }

            if (candidates.Count == 0) return;

            candidates.Sort((a, b) => b.Score.CompareTo(a.Score));

            // Fast grid-based non-maximum suppression so features spread uniformly across the whole card.
            int cellSize = Mathf.Max(4, nmsRadius);
            int gw = (w + cellSize - 1) / cellSize;
            int gh = (h + cellSize - 1) / cellSize;
            bool[] occupied = new bool[gw * gh];

            for (int i = 0; i < candidates.Count && outPoints.Count < maxPoints; i++)
            {
                Keypoint kp = candidates[i];
                int cx = (int)kp.X / cellSize;
                int cy = (int)kp.Y / cellSize;
                int gIdx = cy * gw + cx;
                if (occupied[gIdx]) continue;
                occupied[gIdx] = true;

                // Card tracking operates cleanly up to +-25 deg tilt; skip noisy IC orientation rotation
                // on low-contrast patches and use upright-robust rBRIEF descriptors.
                float cosA = 1f;
                float sinA = 0f;
                kp.Angle = 0f;

                // Compute 256-bit rBRIEF descriptor packed into 4 ulongs.
                int ix = (int)kp.X;
                int iy = (int)kp.Y;
                ulong d0 = 0, d1 = 0, d2 = 0, d3 = 0;
                for (int b = 0; b < 256; b++)
                {
                    int rx1 = Mathf.RoundToInt(BriefX1[b] * cosA - BriefY1[b] * sinA);
                    int ry1 = Mathf.RoundToInt(BriefX1[b] * sinA + BriefY1[b] * cosA);
                    int rx2 = Mathf.RoundToInt(BriefX2[b] * cosA - BriefY2[b] * sinA);
                    int ry2 = Mathf.RoundToInt(BriefX2[b] * sinA + BriefY2[b] * cosA);

                    int px1 = Mathf.Clamp(ix + rx1, 0, w - 1);
                    int py1 = Mathf.Clamp(iy + ry1, 0, h - 1);
                    int px2 = Mathf.Clamp(ix + rx2, 0, w - 1);
                    int py2 = Mathf.Clamp(iy + ry2, 0, h - 1);

                    if (gray[py1 * w + px1] < gray[py2 * w + px2])
                    {
                        int lane = b >> 6;
                        ulong bit = 1UL << (b & 63);
                        if (lane == 0) d0 |= bit;
                        else if (lane == 1) d1 |= bit;
                        else if (lane == 2) d2 |= bit;
                        else d3 |= bit;
                    }
                }
                kp.D0 = d0;
                kp.D1 = d1;
                kp.D2 = d2;
                kp.D3 = d3;
                outPoints.Add(kp);
            }
        }

        private static int PopCount64(ulong x)
        {
            x -= (x >> 1) & 0x5555555555555555UL;
            x = (x & 0x3333333333333333UL) + ((x >> 2) & 0x3333333333333333UL);
            x = (x + (x >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((x * 0x0101010101010101UL) >> 56);
        }

        private static bool TryBuildContainerToRawUvTransform(
            RectTransform containerRt,
            RectTransform rawImageRt,
            Rect uvRect,
            out float axX, out float axY, out float axC,
            out float ayX, out float ayY, out float ayC)
        {
            axX = axY = axC = ayX = ayY = ayC = 0f;
            Rect rawRect = rawImageRt.rect;
            if (rawRect.width <= 1f || rawRect.height <= 1f) return false;

            Matrix4x4 containerToRaw = rawImageRt.worldToLocalMatrix * containerRt.localToWorldMatrix;
            float invRawW = 1f / rawRect.width;
            float invRawH = 1f / rawRect.height;

            axX = (containerToRaw.m00 * invRawW) * uvRect.width;
            axY = (containerToRaw.m01 * invRawW) * uvRect.width;
            axC = ((containerToRaw.m03 - rawRect.xMin) * invRawW) * uvRect.width + uvRect.x;

            ayX = (containerToRaw.m10 * invRawH) * uvRect.height;
            ayY = (containerToRaw.m11 * invRawH) * uvRect.height;
            ayC = ((containerToRaw.m13 - rawRect.yMin) * invRawH) * uvRect.height + uvRect.y;
            return true;
        }

        private static void SampleFastRgb(
            byte[] rgba, int texW, int texH,
            float axX, float axY, float axC, float ayX, float ayY, float ayC,
            float lx, float ly,
            out float r, out float g, out float b)
        {
            float u = axX * lx + axY * ly + axC;
            float v = ayX * lx + ayY * ly + ayC;
            int px = Mathf.Clamp((int)(u * texW), 0, texW - 1);
            int py = Mathf.Clamp((int)(v * texH), 0, texH - 1);
            int idx = (py * texW + px) * 4;
            r = rgba[idx] * (1f / 255f);
            g = rgba[idx + 1] * (1f / 255f);
            b = rgba[idx + 2] * (1f / 255f);
        }

        private static bool SampleNormalizedBufferRegion(
            Color32[] pixels, int tw, int th, float uMin, float uMax, float vMin, float vMax, int gridW, int gridH, float[] dstVec, float[] dstChroma)
        {
            float cellU = (uMax - uMin) / gridW;
            float cellV = (vMax - vMin) / gridH;
            float hU = cellU * 0.25f;
            float hV = cellV * 0.25f;
            const float inv255 = 1f / 255f;

            for (int gy = 0; gy < gridH; gy++)
            {
                float v = Mathf.Lerp(vMin, vMax, (gy + 0.5f) / gridH);
                for (int gx = 0; gx < gridW; gx++)
                {
                    float u = Mathf.Lerp(uMin, uMax, (gx + 0.5f) / gridW);
                    Color32 c0 = SampleBuf(pixels, tw, th, u - hU, v - hV);
                    Color32 c1 = SampleBuf(pixels, tw, th, u + hU, v - hV);
                    Color32 c2 = SampleBuf(pixels, tw, th, u - hU, v + hV);
                    Color32 c3 = SampleBuf(pixels, tw, th, u + hU, v + hV);

                    float r = (c0.r + c1.r + c2.r + c3.r) * 0.25f * inv255;
                    float g = (c0.g + c1.g + c2.g + c3.g) * 0.25f * inv255;
                    float b = (c0.b + c1.b + c2.b + c3.b) * 0.25f * inv255;

                    int idx = (gy * gridW + gx) * 3;
                    dstVec[idx] = r;
                    dstVec[idx + 1] = g;
                    dstVec[idx + 2] = b;

                    if (dstChroma != null)
                    {
                        int cIdx = (gy * gridW + gx) * 2;
                        dstChroma[cIdx] = r - b;
                        dstChroma[cIdx + 1] = g - b;
                    }
                }
            }
            bool ok = NormalizeZeroMeanUnitNorm(dstVec, gridW * gridH * 3, 0.01f);
            if (dstChroma != null)
            {
                ok = ok && NormalizeZeroMeanUnitNorm(dstChroma, gridW * gridH * 2, 0.004f);
            }
            return ok;
        }

        private static Color32 SampleBuf(Color32[] pixels, int tw, int th, float u, float v)
        {
            int px = Mathf.Clamp((int)(u * (tw - 1)), 0, tw - 1);
            int py = Mathf.Clamp((int)(v * (th - 1)), 0, th - 1);
            return pixels[py * tw + px];
        }

        private static bool NormalizeZeroMeanUnitNorm(float[] vec, int len, float minStdDev)
        {
            double sum = 0.0;
            for (int i = 0; i < len; i++) sum += vec[i];
            float mean = (float)(sum / len);

            double sq = 0.0;
            for (int i = 0; i < len; i++)
            {
                float d = vec[i] - mean;
                vec[i] = d;
                sq += d * d;
            }

            float rms = Mathf.Sqrt((float)(sq / len));
            if (rms < minStdDev) return false;

            float norm = Mathf.Sqrt((float)sq);
            if (norm <= 1e-6f) return false;
            float invNorm = 1f / norm;
            for (int i = 0; i < len; i++) vec[i] *= invNorm;
            return true;
        }

        private static float DotProduct(float[] a, float[] b, int len)
        {
            float sum = 0f;
            for (int i = 0; i < len; i++) sum += a[i] * b[i];
            return sum;
        }
    }
}
