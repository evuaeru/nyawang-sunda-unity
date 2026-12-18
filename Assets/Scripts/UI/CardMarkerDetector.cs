using System;
using System.Collections.Generic;
using NyawangSunda.Data;
using UnityEngine;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Fast, allocation-free two-stage CPU marker detector used when displaying frames via
    /// NativeDirectShowCamera (e.g. vivo Virtual Camera in Windows Editor) or WebCamTexture fallback.
    /// Uses anti-aliased 2x2 cell box-sampling and roll-angle refinement (+-7 deg) so tilted/close cards
    /// match accurately without false triggers. Outputs screen-space card bounds for live 3D overlay tracking.
    /// </summary>
    public sealed class CardMarkerDetector
    {
        private const int CoarseW = 8;
        private const int CoarseH = 11;
        private const int CoarseCoreW = 8;
        private const int CoarseCoreH = 8;
        private const int FullW = 16;
        private const int FullH = 22;
        private const int CoreW = 20;
        private const int CoreH = 20;

        private const int CoarseLen = CoarseW * CoarseH * 3;
        private const int CoarseCoreLen = CoarseCoreW * CoarseCoreH * 3;
        private const int FullLen = FullW * FullH * 3;
        private const int CoreLen = CoreW * CoreH * 3;
        private const int ChromaLen = CoreW * CoreH * 2;

        // Strictly interior region inside the circular cultural medallion (excludes outer circle boundary
        // so slight alignment offsets don't flip high-contrast ring edges negative).
        private const float CoreUMin = 0.29f;
        private const float CoreUMax = 0.71f;
        private const float CoreVMin = 0.49f;
        private const float CoreVMax = 0.77f;

        private sealed class CardTemplate
        {
            public CulturalItemData Item;
            public float[] CoarseVec;
            public float[] CoarseCoreVec;
            public float[] FullVec;
            public float[] CoreVec;
            public float[] ChromaVec;
        }

        private struct CandidateBox
        {
            public int ScaleIndex;
            public float Left;
            public float Right;
            public float Bottom;
            public float Top;
            public bool FlippedX;
            public float CoarseScore;
        }

        private readonly List<CardTemplate> _templates = new List<CardTemplate>();
        private readonly CandidateBox[] _scaleBestNormal = new CandidateBox[6];
        private readonly CandidateBox[] _scaleBestFlipped = new CandidateBox[6];
        private readonly CandidateBox[] _topCandidates = new CandidateBox[12];
        private readonly float[] _scratchCoarse = new float[CoarseLen];
        private readonly float[] _scratchCoarseFlip = new float[CoarseLen];
        private readonly float[] _scratchCoarseCore = new float[CoarseCoreLen];
        private readonly float[] _scratchCoarseCoreFlip = new float[CoarseCoreLen];
        private readonly float[] _scratchFull = new float[FullLen];
        private readonly float[] _scratchCore = new float[CoreLen];
        private readonly float[] _scratchChroma = new float[ChromaLen];

        public int TemplateCount => _templates.Count;
        public string LastTopCandidateId { get; private set; }
        public float LastBestFullScore { get; private set; }
        public float LastBestCoreScore { get; private set; }
        public string LastBoxDebugInfo { get; private set; }
        public Vector2 LastDetectedCenter { get; private set; }
        public float LastDetectedHeight { get; private set; }

        public void BuildTemplates(IReadOnlyList<CulturalItemData> items)
        {
            _templates.Clear();
            if (items == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                CulturalItemData item = items[i];
                if (item == null || item.markerTexture == null || !item.markerTexture.isReadable)
                {
                    continue;
                }

                Texture2D tex = item.markerTexture;
                float[] coarse = new float[CoarseLen];
                float[] coarseCore = new float[CoarseCoreLen];
                float[] full = new float[FullLen];
                float[] core = new float[CoreLen];
                float[] chroma = new float[ChromaLen];

                if (!SampleNormalizedTextureRegion(tex, 0f, 1f, 0f, 1f, CoarseW, CoarseH, coarse, null)) continue;
                if (!SampleNormalizedTextureRegion(tex, CoreUMin, CoreUMax, CoreVMin, CoreVMax, CoarseCoreW, CoarseCoreH, coarseCore, null)) continue;
                if (!SampleNormalizedTextureRegion(tex, 0f, 1f, 0f, 1f, FullW, FullH, full, null)) continue;
                if (!SampleNormalizedTextureRegion(tex, CoreUMin, CoreUMax, CoreVMin, CoreVMax, CoreW, CoreH, core, chroma)) continue;

                _templates.Add(new CardTemplate
                {
                    Item = item,
                    CoarseVec = coarse,
                    CoarseCoreVec = coarseCore,
                    FullVec = full,
                    CoreVec = core,
                    ChromaVec = chroma
                });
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

            if (_templates.Count == 0 || rgbaBuffer == null || texWidth <= 16 || texHeight <= 16 ||
                containerRt == null || reticleRt == null || rawImageRt == null)
            {
                return false;
            }

            Rect rawRect = rawImageRt.rect;
            if (rawRect.width <= 1f || rawRect.height <= 1f) return false;

            Matrix4x4 containerToRaw = rawImageRt.worldToLocalMatrix * containerRt.localToWorldMatrix;
            float invRawW = 1f / rawRect.width;
            float invRawH = 1f / rawRect.height;

            float axX = (containerToRaw.m00 * invRawW) * uvRect.width;
            float axY = (containerToRaw.m01 * invRawW) * uvRect.width;
            float axC = ((containerToRaw.m03 - rawRect.xMin) * invRawW) * uvRect.width + uvRect.x;

            float ayX = (containerToRaw.m10 * invRawH) * uvRect.height;
            float ayY = (containerToRaw.m11 * invRawH) * uvRect.height;
            float ayC = ((containerToRaw.m13 - rawRect.yMin) * invRawH) * uvRect.height + uvRect.y;

            Bounds reticleBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(containerRt, reticleRt);
            float cx = reticleBounds.center.x;
            float cy = reticleBounds.center.y;
            float retW = Mathf.Max(80f, reticleBounds.size.x);
            float retH = Mathf.Max(80f, reticleBounds.size.y);

            const float aspect = 900f / 1260f;
            float[] scaleFactors = { 0.82f, 1.00f, 1.18f, 1.32f, 1.50f, 1.70f };
            float[] shiftsX = { -0.15f, 0f, 0.15f };
            float[] shiftsY = { -0.32f, -0.22f, -0.11f, 0.02f, 0.15f };

            for (int k = 0; k < _scaleBestNormal.Length; k++)
            {
                _scaleBestNormal[k] = new CandidateBox { ScaleIndex = k, CoarseScore = -1f };
                _scaleBestFlipped[k] = new CandidateBox { ScaleIndex = k, CoarseScore = -1f };
            }

            for (int s = 0; s < scaleFactors.Length; s++)
            {
                float boxH = retH * scaleFactors[s];
                float boxW = boxH * aspect;

                for (int iy = 0; iy < shiftsY.Length; iy++)
                {
                    float sy = cy + shiftsY[iy] * retH;
                    for (int ix = 0; ix < shiftsX.Length; ix++)
                    {
                        float sx = cx + shiftsX[ix] * retW;
                        float left = sx - boxW * 0.5f;
                        float right = sx + boxW * 0.5f;
                        float bottom = sy - boxH * 0.5f;
                        float top = sy + boxH * 0.5f;

                        if (!SampleCoarsePairFast(
                                rgbaBuffer, texWidth, texHeight,
                                axX, axY, axC, ayX, ayY, ayC,
                                left, right, bottom, top,
                                _scratchCoarse, _scratchCoarseFlip,
                                _scratchCoarseCore, _scratchCoarseCoreFlip))
                        {
                            continue;
                        }

                        float sNormal = MaxCoarseScore(_scratchCoarse, _scratchCoarseCore);
                        if (sNormal > _scaleBestNormal[s].CoarseScore)
                        {
                            _scaleBestNormal[s] = new CandidateBox { ScaleIndex = s, Left = left, Right = right, Bottom = bottom, Top = top, FlippedX = false, CoarseScore = sNormal };
                        }

                        float sFlip = MaxCoarseScore(_scratchCoarseFlip, _scratchCoarseCoreFlip);
                        if (sFlip > _scaleBestFlipped[s].CoarseScore)
                        {
                            _scaleBestFlipped[s] = new CandidateBox { ScaleIndex = s, Left = left, Right = right, Bottom = bottom, Top = top, FlippedX = true, CoarseScore = sFlip };
                        }
                    }
                }
            }

            int candCount = 0;
            for (int s = 0; s < scaleFactors.Length; s++)
            {
                if (_scaleBestNormal[s].CoarseScore >= 0.34f) _topCandidates[candCount++] = _scaleBestNormal[s];
                if (_scaleBestFlipped[s].CoarseScore >= 0.34f) _topCandidates[candCount++] = _scaleBestFlipped[s];
            }
            if (candCount == 0)
            {
                return false;
            }

            // Sort descending by CoarseScore so top 3 receive full sub-shift & roll refinement,
            // while ALL remaining scales still get a Stage 2 evaluation instead of being evicted!
            Array.Sort(_topCandidates, 0, candCount, Comparer<CandidateBox>.Create((a, b) => b.CoarseScore.CompareTo(a.CoarseScore)));

            float globalBest = -1f;
            float globalSecond = -1f;
            float globalBestFull = 0f;
            float globalBestCore = 0f;
            CulturalItemData globalBestItem = null;
            Vector2 bestCenter = new Vector2(cx, cy);
            float bestHeight = retH;

            float[] refineOffsets = { 0f, -8f, 8f };
            float[] rollAnglesDeg = { 0f, -9f, 9f };

            for (int cIdx = 0; cIdx < candCount; cIdx++)
            {
                CandidateBox cand = _topCandidates[cIdx];
                int jitterSteps = cIdx < 3 ? refineOffsets.Length : 1;
                int angleSteps = cIdx < 3 ? rollAnglesDeg.Length : 1;

                for (int aIdx = 0; aIdx < angleSteps; aIdx++)
                {
                    float rad = rollAnglesDeg[aIdx] * Mathf.Deg2Rad;
                    float cosA = Mathf.Cos(rad);
                    float sinA = Mathf.Sin(rad);

                    for (int jy = 0; jy < jitterSteps; jy++)
                    {
                        for (int jx = 0; jx < jitterSteps; jx++)
                        {
                            float ox = refineOffsets[jx];
                            float oy = refineOffsets[jy];
                            float bLeft = cand.Left + ox;
                            float bRight = cand.Right + ox;
                            float bBottom = cand.Bottom + oy;
                            float bTop = cand.Top + oy;

                            float prevBest = globalBest;
                            EvaluateFineBox(
                                rgbaBuffer, texWidth, texHeight,
                                axX, axY, axC, ayX, ayY, ayC,
                                bLeft, bRight, bBottom, bTop,
                                cosA, sinA, cand.FlippedX,
                                ref globalBest, ref globalSecond, ref globalBestFull, ref globalBestCore, ref globalBestItem);
                            if (globalBest > prevBest)
                            {
                                bestCenter = new Vector2((bLeft + bRight) * 0.5f, (bBottom + bTop) * 0.5f);
                                bestHeight = bTop - bBottom;
                                LastBoxDebugInfo = $"cIdx={cIdx} ang={rollAnglesDeg[aIdx]:F0} flip={cand.FlippedX} coarse={cand.CoarseScore:F3} box=({bLeft:F1}..{bRight:F1}, {bBottom:F1}..{bTop:F1})";
                            }
                        }
                    }
                }
            }

            if (globalBestItem == null) return false;

            bestScore = globalBest;
            runnerUpScore = globalSecond;
            float margin = globalBest - globalSecond;
            LastTopCandidateId = globalBestItem.id;
            LastBestFullScore = globalBestFull;
            LastBestCoreScore = globalBestCore;
            LastDetectedCenter = bestCenter;
            LastDetectedHeight = bestHeight;

            bool standardMatch = globalBest >= 0.50f && globalBestFull >= 0.42f && globalBestCore >= 0.44f && margin >= 0.06f;
            bool strongLayoutHighMargin = globalBest >= 0.42f && globalBestFull >= 0.55f && globalBestCore >= 0.36f && margin >= 0.11f;
            if (standardMatch || strongLayoutHighMargin)
            {
                matchedItem = globalBestItem;
                return true;
            }

            return false;
        }

        private float MaxCoarseScore(float[] coarseVec, float[] coarseCoreVec)
        {
            float best = -1f;
            for (int t = 0; t < _templates.Count; t++)
            {
                CardTemplate tpl = _templates[t];
                float fullC = DotProduct(coarseVec, tpl.CoarseVec, CoarseLen);
                float coreC = DotProduct(coarseCoreVec, tpl.CoarseCoreVec, CoarseCoreLen);
                float d = fullC * 0.45f + coreC * 0.55f;
                if (d > best) best = d;
            }
            return best;
        }

        private void EvaluateFineBox(
            byte[] rgba, int texW, int texH,
            float axX, float axY, float axC, float ayX, float ayY, float ayC,
            float left, float right, float bottom, float top,
            float cosA, float sinA, bool flippedX,
            ref float globalBest, ref float globalSecond,
            ref float globalBestFull, ref float globalBestCore,
            ref CulturalItemData globalBestItem)
        {
            if (!SampleFineGridFast(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC,
                    left, right, bottom, top, cosA, sinA, flippedX, _scratchFull, _scratchCore, _scratchChroma))
            {
                return;
            }

            // Card structural guard: both left & right ivory frame flanks beside the circle
            // must be noticeably brighter than the dark nameplate bar below; rejects shifted half-sidebar false locks.
            if (!PassesCardFrameLuminanceGuard(_scratchFull))
            {
                return;
            }

            float boxBest = -1f;
            float boxSecond = -1f;
            float boxBestFull = 0f;
            float boxBestCore = 0f;
            CulturalItemData boxBestItem = null;

            for (int t = 0; t < _templates.Count; t++)
            {
                CardTemplate tpl = _templates[t];
                float fullZncc = DotProduct(_scratchFull, tpl.FullVec, FullLen);
                float coreZncc = DotProduct(_scratchCore, tpl.CoreVec, CoreLen);
                float chromaZncc = DotProduct(_scratchChroma, tpl.ChromaVec, ChromaLen);
                float combined = fullZncc * 0.35f + coreZncc * 0.45f + chromaZncc * 0.20f;

                if (combined > boxBest)
                {
                    boxSecond = boxBest;
                    boxBest = combined;
                    boxBestFull = fullZncc;
                    boxBestCore = coreZncc;
                    boxBestItem = tpl.Item;
                }
                else if (combined > boxSecond)
                {
                    boxSecond = combined;
                }
            }

            if (boxBest > globalBest)
            {
                globalBest = boxBest;
                globalSecond = boxSecond;
                globalBestFull = boxBestFull;
                globalBestCore = boxBestCore;
                globalBestItem = boxBestItem;
            }
        }

        private static bool SampleCoarsePairFast(
            byte[] rgba, int texW, int texH,
            float axX, float axY, float axC, float ayX, float ayY, float ayC,
            float left, float right, float bottom, float top,
            float[] outNormal, float[] outFlipped,
            float[] outCoreNormal, float[] outCoreFlipped)
        {
            float cellW = (right - left) / CoarseW;
            float cellH = (top - bottom) / CoarseH;
            for (int gy = 0; gy < CoarseH; gy++)
            {
                float ly = bottom + (gy + 0.5f) * cellH;
                for (int gx = 0; gx < CoarseW; gx++)
                {
                    float lx = left + (gx + 0.5f) * cellW;
                    SampleBox2x2Rgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx, ly, cellW * 0.25f, cellH * 0.25f, out float r, out float g, out float b);

                    int dst = (gy * CoarseW + gx) * 3;
                    outNormal[dst] = r;
                    outNormal[dst + 1] = g;
                    outNormal[dst + 2] = b;

                    int dstF = (gy * CoarseW + (CoarseW - 1 - gx)) * 3;
                    outFlipped[dstF] = r;
                    outFlipped[dstF + 1] = g;
                    outFlipped[dstF + 2] = b;
                }
            }

            if (!NormalizeZeroMeanUnitNorm(outNormal, CoarseLen, 0.045f) ||
                !NormalizeZeroMeanUnitNorm(outFlipped, CoarseLen, 0.045f))
            {
                return false;
            }

            float coreLeft = Mathf.Lerp(left, right, CoreUMin);
            float coreRight = Mathf.Lerp(left, right, CoreUMax);
            float coreBottom = Mathf.Lerp(bottom, top, CoreVMin);
            float coreTop = Mathf.Lerp(bottom, top, CoreVMax);
            float ccW = (coreRight - coreLeft) / CoarseCoreW;
            float ccH = (coreTop - coreBottom) / CoarseCoreH;

            for (int gy = 0; gy < CoarseCoreH; gy++)
            {
                float ly = coreBottom + (gy + 0.5f) * ccH;
                for (int gx = 0; gx < CoarseCoreW; gx++)
                {
                    float lx = coreLeft + (gx + 0.5f) * ccW;
                    SampleBox2x2Rgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx, ly, ccW * 0.25f, ccH * 0.25f, out float r, out float g, out float b);

                    int dst = (gy * CoarseCoreW + gx) * 3;
                    outCoreNormal[dst] = r;
                    outCoreNormal[dst + 1] = g;
                    outCoreNormal[dst + 2] = b;

                    int dstF = (gy * CoarseCoreW + (CoarseCoreW - 1 - gx)) * 3;
                    outCoreFlipped[dstF] = r;
                    outCoreFlipped[dstF + 1] = g;
                    outCoreFlipped[dstF + 2] = b;
                }
            }

            return NormalizeZeroMeanUnitNorm(outCoreNormal, CoarseCoreLen, 0.025f) &&
                   NormalizeZeroMeanUnitNorm(outCoreFlipped, CoarseCoreLen, 0.025f);
        }

        private static bool SampleFineGridFast(
            byte[] rgba, int texW, int texH,
            float axX, float axY, float axC, float ayX, float ayY, float ayC,
            float left, float right, float bottom, float top,
            float cosA, float sinA, bool flippedX,
            float[] outFull, float[] outCore, float[] outChroma)
        {
            float boxCx = (left + right) * 0.5f;
            float boxCy = (bottom + top) * 0.5f;
            float cellW = (right - left) / FullW;
            float cellH = (top - bottom) / FullH;

            for (int gy = 0; gy < FullH; gy++)
            {
                float rawY = Mathf.Lerp(bottom, top, (gy + 0.5f) / FullH) - boxCy;
                for (int gx = 0; gx < FullW; gx++)
                {
                    float nx = (gx + 0.5f) / FullW;
                    float rawX = Mathf.Lerp(left, right, flippedX ? (1f - nx) : nx) - boxCx;

                    float lx = boxCx + rawX * cosA - rawY * sinA;
                    float ly = boxCy + rawX * sinA + rawY * cosA;
                    SampleBox2x2Rgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx, ly, cellW * 0.25f, cellH * 0.25f, out float r, out float g, out float b);

                    int dst = (gy * FullW + gx) * 3;
                    outFull[dst] = r;
                    outFull[dst + 1] = g;
                    outFull[dst + 2] = b;
                }
            }

            if (!NormalizeZeroMeanUnitNorm(outFull, FullLen, 0.045f)) return false;

            float coreLeft = flippedX ? Mathf.Lerp(left, right, 1f - CoreUMax) : Mathf.Lerp(left, right, CoreUMin);
            float coreRight = flippedX ? Mathf.Lerp(left, right, 1f - CoreUMin) : Mathf.Lerp(left, right, CoreUMax);
            float coreBottom = Mathf.Lerp(bottom, top, CoreVMin);
            float coreTop = Mathf.Lerp(bottom, top, CoreVMax);
            float cCellW = Mathf.Abs(coreRight - coreLeft) / CoreW;
            float cCellH = (coreTop - coreBottom) / CoreH;

            for (int gy = 0; gy < CoreH; gy++)
            {
                float rawY = Mathf.Lerp(coreBottom, coreTop, (gy + 0.5f) / CoreH) - boxCy;
                for (int gx = 0; gx < CoreW; gx++)
                {
                    float nx = (gx + 0.5f) / CoreW;
                    float rawX = Mathf.Lerp(coreLeft, coreRight, flippedX ? (1f - nx) : nx) - boxCx;

                    float lx = boxCx + rawX * cosA - rawY * sinA;
                    float ly = boxCy + rawX * sinA + rawY * cosA;
                    SampleBox2x2Rgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx, ly, cCellW * 0.25f, cCellH * 0.25f, out float r, out float g, out float b);

                    int dst = (gy * CoreW + gx) * 3;
                    outCore[dst] = r;
                    outCore[dst + 1] = g;
                    outCore[dst + 2] = b;

                    int cDst = (gy * CoreW + gx) * 2;
                    outChroma[cDst] = r - b;
                    outChroma[cDst + 1] = g - b;
                }
            }

            return NormalizeZeroMeanUnitNorm(outCore, CoreLen, 0.020f) &&
                   NormalizeZeroMeanUnitNorm(outChroma, ChromaLen, 0.004f);
        }

        private static bool PassesCardFrameLuminanceGuard(float[] zeroMeanFull)
        {
            // Sample zero-mean RGB intensities from FullW (16) x FullH (22) grid:
            // Pure ivory band between bottom starburst tips & top of dark nameplate (gy=8, v ~ 0.38)
            // so starburst triangles never false-reject Merak / Batiks while shifted dark sidebars are rejected.
            float leftFlank = PixelLuma(zeroMeanFull, 3, 8) + PixelLuma(zeroMeanFull, 4, 8);
            float rightFlank = PixelLuma(zeroMeanFull, 11, 8) + PixelLuma(zeroMeanFull, 12, 8);
            float nameplate = PixelLuma(zeroMeanFull, 7, 4) + PixelLuma(zeroMeanFull, 8, 4);
            return leftFlank > nameplate + 0.015f && rightFlank > nameplate + 0.015f;
        }

        private static float PixelLuma(float[] vec, int gx, int gy)
        {
            int idx = (gy * FullW + gx) * 3;
            return vec[idx] * 0.299f + vec[idx + 1] * 0.587f + vec[idx + 2] * 0.114f;
        }

        private static void SampleBox2x2Rgb(
            byte[] rgba, int texW, int texH,
            float axX, float axY, float axC, float ayX, float ayY, float ayC,
            float lx, float ly, float hx, float hy,
            out float r, out float g, out float b)
        {
            SampleFastRgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx - hx, ly - hy, out float r0, out float g0, out float b0);
            SampleFastRgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx + hx, ly - hy, out float r1, out float g1, out float b1);
            SampleFastRgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx - hx, ly + hy, out float r2, out float g2, out float b2);
            SampleFastRgb(rgba, texW, texH, axX, axY, axC, ayX, ayY, ayC, lx + hx, ly + hy, out float r3, out float g3, out float b3);
            r = (r0 + r1 + r2 + r3) * 0.25f;
            g = (g0 + g1 + g2 + g3) * 0.25f;
            b = (b0 + b1 + b2 + b3) * 0.25f;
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

        private static bool SampleNormalizedTextureRegion(
            Texture2D tex, float uMin, float uMax, float vMin, float vMax, int gridW, int gridH, float[] dstVec, float[] dstChroma)
        {
            float cellU = (uMax - uMin) / gridW;
            float cellV = (vMax - vMin) / gridH;
            float hU = cellU * 0.25f;
            float hV = cellV * 0.25f;

            for (int gy = 0; gy < gridH; gy++)
            {
                float v = Mathf.Lerp(vMin, vMax, (gy + 0.5f) / gridH);
                for (int gx = 0; gx < gridW; gx++)
                {
                    float u = Mathf.Lerp(uMin, uMax, (gx + 0.5f) / gridW);
                    Color c = (tex.GetPixelBilinear(u - hU, v - hV)
                             + tex.GetPixelBilinear(u + hU, v - hV)
                             + tex.GetPixelBilinear(u - hU, v + hV)
                             + tex.GetPixelBilinear(u + hU, v + hV)) * 0.25f;

                    int idx = (gy * gridW + gx) * 3;
                    dstVec[idx] = c.r;
                    dstVec[idx + 1] = c.g;
                    dstVec[idx + 2] = c.b;

                    if (dstChroma != null)
                    {
                        int cIdx = (gy * gridW + gx) * 2;
                        dstChroma[cIdx] = c.r - c.b;
                        dstChroma[cIdx + 1] = c.g - c.b;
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
