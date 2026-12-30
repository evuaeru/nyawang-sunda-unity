using UnityEngine;

namespace NyawangSunda.Data
{
    /// <summary>
    /// Instantiates and normalizes imported .fbx models cleanly onto either the ARResult inspection
    /// turntable pedestal or a physical Vuforia ImageTarget plane. Preserves prefab root transforms
    /// (e.g. Blender -90 X axis conversion & 100x scale) by transforming an outer pivot node.
    /// </summary>
    public static class ModelStageUtility
    {
        public static Vector3 GetDefaultShowcaseEuler(CulturalCategory category)
        {
            switch (category)
            {
                case CulturalCategory.Senjata:
                    return new Vector3(0f, -20f, 0f);
                case CulturalCategory.Batik:
                    return new Vector3(0f, 155f, 0f);
                case CulturalCategory.RumahAdat:
                    return new Vector3(0f, 155f, 0f);
                default:
                    return Vector3.zero;
            }
        }

        public static float GetDefaultStageExtent(CulturalCategory category)
        {
            switch (category)
            {
                case CulturalCategory.Senjata:
                    return 0.95f;
                case CulturalCategory.Batik:
                    return 1.28f;
                case CulturalCategory.RumahAdat:
                    return 1.32f;
                default:
                    return 1.25f;
            }
        }

        /// <summary>
        /// Spawns a normalized instance of <paramref name="prefab"/> parented to <paramref name="parent"/>,
        /// uniformly scaled so its largest bound extent equals <paramref name="targetExtent"/> with its base flush at <paramref name="baseYOffset"/>.
        /// </summary>
        public static GameObject SpawnNormalizedModel(
            GameObject prefab,
            Transform parent,
            string instanceName,
            float targetExtent,
            float baseYOffset,
            Vector3 eulerOffset,
            Texture2D optionalSwatchTexture = null,
            AnimationClip animationClip = null)
        {
            if (prefab == null || parent == null)
            {
                return null;
            }

            GameObject container = new GameObject(instanceName);
            container.transform.SetParent(parent, false);

            // Pivot wraps the untouched instantiated FBX prefab so any baked root rotation/scale
            // (such as Blender euler 270,0,0 / scale 100,100,100) stays completely preserved!
            GameObject pivot = new GameObject("ModelPivot");
            pivot.transform.SetParent(container.transform, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.Euler(eulerOffset);
            pivot.transform.localScale = Vector3.one;

            GameObject raw = Object.Instantiate(prefab, pivot.transform, false);
            raw.name = prefab.name;

            Collider[] colliders = raw.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(colliders[i]);
                }
                else
                {
                    Object.DestroyImmediate(colliders[i]);
                }
            }

            SkinnedMeshRenderer[] skinnedRenderers = raw.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                if (skinnedRenderers[i] != null)
                {
                    skinnedRenderers[i].updateWhenOffscreen = true;
                }
            }

            if (animationClip != null)
            {
                CulturalModelAnimator modelAnimator = raw.GetComponent<CulturalModelAnimator>();
                if (modelAnimator == null)
                {
                    modelAnimator = raw.AddComponent<CulturalModelAnimator>();
                }
                modelAnimator.Configure(animationClip);
            }

            Renderer[] renderers = raw.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                ApplyOptionalSwatchTexture(renderers, optionalSwatchTexture);
            }

            if (!TryComputeContainerLocalBounds(container.transform, raw, out Bounds localBounds))
            {
                return container;
            }

            float maxExtent = Mathf.Max(localBounds.size.x, localBounds.size.y, localBounds.size.z);
            if (maxExtent <= 0.0001f)
            {
                return container;
            }

            float scale = targetExtent / maxExtent;
            pivot.transform.localScale = Vector3.one * scale;

            if (TryComputeContainerLocalBounds(container.transform, raw, out Bounds scaledBounds))
            {
                pivot.transform.localPosition = new Vector3(
                    -scaledBounds.center.x,
                    baseYOffset - scaledBounds.min.y,
                    -scaledBounds.center.z);
            }

            return container;
        }

        private static bool TryComputeContainerLocalBounds(Transform container, GameObject rawRoot, out Bounds combined)
        {
            combined = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            Matrix4x4 containerInv = container.worldToLocalMatrix;

            MeshFilter[] filters = rawRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                AccumulateTransformedBounds(containerInv * mf.transform.localToWorldMatrix, mf.sharedMesh.bounds, ref combined, ref hasBounds);
            }

            SkinnedMeshRenderer[] skinned = rawRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                SkinnedMeshRenderer smr = skinned[i];
                if (smr == null || smr.sharedMesh == null) continue;
                Mesh baked = new Mesh();
                try
                {
                    // useScale: true keeps baked vertices in unscaled local space so multiplying by
                    // smr.transform.localToWorldMatrix below never double-applies Blender's 100x scale.
                    smr.BakeMesh(baked, true);
                    Bounds b = baked.bounds;
                    if (b.size.sqrMagnitude < 1e-6f)
                    {
                        b = smr.sharedMesh.bounds;
                    }
                    if (b.size.sqrMagnitude >= 1e-6f)
                    {
                        AccumulateTransformedBounds(containerInv * smr.transform.localToWorldMatrix, b, ref combined, ref hasBounds);
                    }
                }
                finally
                {
                    if (Application.isPlaying)
                    {
                        Object.Destroy(baked);
                    }
                    else
                    {
                        Object.DestroyImmediate(baked);
                    }
                }
            }

            return hasBounds;
        }

        private static void AccumulateTransformedBounds(Matrix4x4 matrix, Bounds meshBounds, ref Bounds combined, ref bool hasBounds)
        {
            Vector3 c = meshBounds.center;
            Vector3 e = meshBounds.extents;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 corner = matrix.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (!hasBounds)
                        {
                            combined = new Bounds(corner, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            combined.Encapsulate(corner);
                        }
                    }
                }
            }
        }

        private static void ApplyOptionalSwatchTexture(Renderer[] renderers, Texture2D swatchTexture)
        {
            if (swatchTexture == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                Material[] updated = new Material[mats.Length];
                bool changed = false;

                for (int m = 0; m < mats.Length; m++)
                {
                    Material srcMat = mats[m];
                    if (srcMat == null)
                    {
                        updated[m] = null;
                        continue;
                    }

                    string lowerName = srcMat.name.ToLowerInvariant();
                    if (lowerName.Contains("wood"))
                    {
                        Material woodClone = new Material(srcMat);
                        if (woodClone.HasProperty("_Color"))
                        {
                            woodClone.color = new Color(0.36f, 0.17f, 0.08f, 1f);
                        }
                        updated[m] = woodClone;
                        changed = true;
                        continue;
                    }

                    bool isClothTarget = lowerName.Contains("banner")
                        || lowerName.Contains("cloth")
                        || lowerName.Contains("scroll")
                        || lowerName.Contains("paper")
                        || lowerName.Contains("flag")
                        || lowerName.Contains("material");

                    if (isClothTarget)
                    {
                        Material clone = new Material(srcMat);
                        clone.mainTexture = swatchTexture;
                        if (clone.HasProperty("_Color"))
                        {
                            clone.color = Color.white;
                        }
                        updated[m] = clone;
                        changed = true;
                    }
                    else
                    {
                        updated[m] = srcMat;
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = updated;
                }
            }
        }
    }
}
