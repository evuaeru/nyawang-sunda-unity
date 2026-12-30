using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NyawangSunda.Data
{
    /// <summary>
    /// Plays an imported looping AnimationClip on a Generic-rigged cultural model using Playables
    /// so no separate AnimatorController asset is required per FBX.
    /// </summary>
    public sealed class CulturalModelAnimator : MonoBehaviour
    {
        [SerializeField] private AnimationClip clip;

        private PlayableGraph _graph;
        private Animator _animator;

        public AnimationClip Clip => clip;
        public bool IsPlaying => _graph.IsValid() && _graph.IsPlaying();

        public void Configure(AnimationClip animationClip)
        {
            clip = animationClip;
            EnsureAnimator();

            if (Application.isPlaying && isActiveAndEnabled && clip != null)
            {
                RestartGraph();
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying && clip != null)
            {
                RestartGraph();
            }
        }

        private void OnDisable()
        {
            DestroyGraph();
        }

        private void OnDestroy()
        {
            DestroyGraph();
        }

        private void EnsureAnimator()
        {
            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }
            if (_animator == null)
            {
                _animator = gameObject.AddComponent<Animator>();
            }
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.applyRootMotion = false;
        }

        private void RestartGraph()
        {
            DestroyGraph();
            if (clip == null)
            {
                return;
            }

            EnsureAnimator();
            _graph = PlayableGraph.Create("CulturalAnim_" + gameObject.name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "Animation", _animator);
            AnimationClipPlayable clipPlayable = AnimationClipPlayable.Create(_graph, clip);
            clipPlayable.SetSpeed(1.0);
            output.SetSourcePlayable(clipPlayable);
            _graph.Play();
        }

        private void DestroyGraph()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
