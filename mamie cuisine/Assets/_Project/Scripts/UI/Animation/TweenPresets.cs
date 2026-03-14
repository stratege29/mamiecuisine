using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Static library of reusable DOTween animation presets for Mamie Cuisine.
    /// All one-shot tweens use SetAutoKill(true).
    /// Looping tweens (StartPulse) use SetAutoKill(false) — caller must call DOKill().
    ///
    /// Usage:
    ///   TweenPresets.PopIn(myTransform);
    ///   TweenPresets.PunchScale(myTransform).OnComplete(() => Debug.Log("done"));
    ///   var loop = TweenPresets.StartPulse(myTransform);
    ///   // Later:
    ///   TweenPresets.StopPulse(myTransform);
    /// </summary>
    public static class TweenPresets
    {
        // -----------------------------------------------------------------------
        // Duration constants — tune once, use everywhere
        // -----------------------------------------------------------------------
        public const float DURATION_POP_IN      = 0.25f;
        public const float DURATION_POP_OUT     = 0.15f;
        public const float DURATION_PUNCH       = 0.35f;
        public const float DURATION_SHAKE       = 0.40f;
        public const float DURATION_BOUNCE_IN   = 0.45f;
        public const float DURATION_ELASTIC_OUT = 0.50f;
        public const float DURATION_FADE        = 0.20f;

        // -----------------------------------------------------------------------
        // Scale animations
        // -----------------------------------------------------------------------

        /// <summary>Scale from 0 → 1 with OutBack overshoot (popup appear).</summary>
        public static Tween PopIn(Transform target, float duration = DURATION_POP_IN)
        {
            target.DOKill();
            target.localScale = Vector3.zero;
            return target.DOScale(Vector3.one, duration)
                         .SetEase(Ease.OutBack)
                         .SetAutoKill(true);
        }

        /// <summary>Scale from 1 → 0 with InBack (popup dismiss).</summary>
        public static Tween PopOut(Transform target, float duration = DURATION_POP_OUT)
        {
            target.DOKill();
            return target.DOScale(Vector3.zero, duration)
                         .SetEase(Ease.InBack)
                         .SetAutoKill(true);
        }

        /// <summary>One-shot punch scale — button tap, score change, landing.</summary>
        public static Tween PunchScale(Transform target,
                                       float strength = 0.2f,
                                       float duration = DURATION_PUNCH)
        {
            target.DOKill();
            return target.DOPunchScale(Vector3.one * strength, duration, 1, 0.5f)
                         .SetAutoKill(true);
        }

        /// <summary>Scale from 0 → 1 with OutElastic — combo text, badge appear.</summary>
        public static Tween ElasticOut(Transform target, float duration = DURATION_ELASTIC_OUT)
        {
            target.DOKill();
            target.localScale = Vector3.zero;
            return target.DOScale(Vector3.one, duration)
                         .SetEase(Ease.OutElastic)
                         .SetAutoKill(true);
        }

        /// <summary>
        /// Squash and stretch sequence:
        ///   X wide / Y flat  →  X thin / Y tall  →  1,1,1  (OutElastic settle).
        /// Call at the START of a swap, before the position tween.
        /// </summary>
        public static Sequence SquashStretch(Transform target, float duration = DURATION_ELASTIC_OUT)
        {
            target.DOKill();
            float h = duration * 0.4f;
            Sequence seq = DOTween.Sequence();
            seq.Append(target.DOScale(new Vector3(1.25f, 0.75f, 1f), h).SetEase(Ease.OutQuad));
            seq.Append(target.DOScale(new Vector3(0.75f, 1.25f, 1f), h).SetEase(Ease.OutElastic));
            seq.Append(target.DOScale(Vector3.one,                   h).SetEase(Ease.OutElastic));
            seq.SetAutoKill(true);
            return seq;
        }

        // -----------------------------------------------------------------------
        // Position / shake animations
        // -----------------------------------------------------------------------

        /// <summary>Shake world-space position (invalid swap, impact feedback).</summary>
        public static Tween ShakePosition(Transform target,
                                          float strength = 10f,
                                          float duration = DURATION_SHAKE)
        {
            target.DOKill();
            return target.DOShakePosition(duration, strength, 20, 90f, false, true)
                         .SetAutoKill(true);
        }

        /// <summary>Shake anchored position for UGUI RectTransforms.</summary>
        public static Tween ShakeAnchoredPosition(RectTransform target,
                                                  float strength = 10f,
                                                  float duration = DURATION_SHAKE)
        {
            target.DOKill();
            return target.DOShakePosition(duration, strength, 20, 90f, false, true)
                         .SetAutoKill(true);
        }

        /// <summary>Object drops from above and bounces at its current position.</summary>
        public static Sequence BounceIn(Transform target,
                                        float fromOffsetY = 80f,
                                        float duration    = DURATION_BOUNCE_IN)
        {
            target.DOKill();
            Vector3 end = target.localPosition;
            target.localPosition = end + Vector3.up * fromOffsetY;
            Sequence seq = DOTween.Sequence();
            seq.Append(target.DOLocalMove(end, duration).SetEase(Ease.OutBounce));
            seq.SetAutoKill(true);
            return seq;
        }

        /// <summary>Slide a RectTransform in from an offset to its current anchoredPosition.</summary>
        public static Tween SlideIn(RectTransform target, Vector2 fromOffset, float duration = 0.35f)
        {
            target.DOKill();
            Vector2 end = target.anchoredPosition;
            target.anchoredPosition = end + fromOffset;
            return DOTween.To(() => target.anchoredPosition,
                              v => target.anchoredPosition = v,
                              end, duration)
                          .SetEase(Ease.OutCubic)
                          .SetAutoKill(true);
        }

        /// <summary>Slide a RectTransform out by a delta from its current anchoredPosition.</summary>
        public static Tween SlideOut(RectTransform target, Vector2 toOffset, float duration = 0.25f)
        {
            target.DOKill();
            Vector2 dest = target.anchoredPosition + toOffset;
            return DOTween.To(() => target.anchoredPosition,
                              v => target.anchoredPosition = v,
                              dest, duration)
                          .SetEase(Ease.InCubic)
                          .SetAutoKill(true);
        }

        // -----------------------------------------------------------------------
        // Alpha / fade
        // -----------------------------------------------------------------------

        /// <summary>Fade a CanvasGroup in (alpha → 1).</summary>
        public static Tween FadeIn(CanvasGroup group, float duration = DURATION_FADE)
        {
            DOTween.Kill(group);
            return DOTween.To(() => group.alpha, a => group.alpha = a, 1f, duration)
                          .SetEase(Ease.Linear).SetAutoKill(true);
        }

        /// <summary>Fade a CanvasGroup out (alpha → 0).</summary>
        public static Tween FadeOut(CanvasGroup group, float duration = DURATION_FADE)
        {
            DOTween.Kill(group);
            return DOTween.To(() => group.alpha, a => group.alpha = a, 0f, duration)
                          .SetEase(Ease.Linear).SetAutoKill(true);
        }

        // -----------------------------------------------------------------------
        // Looping (caller must kill)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Starts an infinite ping-pong scale pulse.
        /// CALLER IS RESPONSIBLE for stopping via StopPulse() or target.DOKill().
        /// </summary>
        public static Tween StartPulse(Transform target,
                                       float pulseAmount = 0.08f,
                                       float duration    = 0.6f)
        {
            target.DOKill();
            target.localScale = Vector3.one;
            return target.DOScale(Vector3.one * (1f + pulseAmount), duration)
                         .SetEase(Ease.InOutSine)
                         .SetLoops(-1, LoopType.Yoyo)
                         .SetAutoKill(false);
        }

        /// <summary>Kills the pulse and resets scale to Vector3.one.</summary>
        public static void StopPulse(Transform target)
        {
            target.DOKill();
            target.localScale = Vector3.one;
        }

        // -----------------------------------------------------------------------
        // Counters / progress
        // -----------------------------------------------------------------------

        /// <summary>Animate an integer from fromValue to toValue, calling onUpdate each step.</summary>
        public static Tween AnimateCounter(int from, int to,
                                           System.Action<int> onUpdate,
                                           float duration = 0.5f)
        {
            int cur = from;
            return DOTween.To(() => cur,
                              x => { cur = x; onUpdate?.Invoke(x); },
                              to, duration)
                          .SetEase(Ease.OutCubic)
                          .SetAutoKill(true);
        }

        /// <summary>Animate a UI Image fillAmount smoothly.</summary>
        public static Tween AnimateRadialFill(Image fillImage, float targetFill, float duration = 0.4f)
        {
            DOTween.Kill(fillImage);
            return DOTween.To(() => fillImage.fillAmount,
                              x => fillImage.fillAmount = x,
                              targetFill, duration)
                          .SetEase(Ease.OutCubic)
                          .SetAutoKill(true);
        }

        // -----------------------------------------------------------------------
        // Stagger helpers
        // -----------------------------------------------------------------------

        /// <summary>Returns the delay for a top-to-bottom stagger cascade by row index.</summary>
        public static float StaggerDelay(int row, float delayPerRow = 0.02f) => row * delayPerRow;
    }
}
