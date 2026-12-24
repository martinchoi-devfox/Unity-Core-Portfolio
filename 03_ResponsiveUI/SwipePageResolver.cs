// Portfolio adaptation: PageLayout.cs (drag velocity and flick-biased page selection).
using UnityEngine;

namespace Portfolio.UI
{
    /// <summary>Pure page selection logic, independent from the ScrollRect view.</summary>
    public sealed class SwipePageResolver
    {
        private float lastX, lastTime, velocityX;
        public float VelocityX => velocityX;

        public void Begin(float positionX, float unscaledTime)
        {
            lastX = positionX;
            lastTime = unscaledTime;
            velocityX = 0f;
        }

        public void Sample(float positionX, float unscaledTime)
        {
            float dt = unscaledTime - lastTime;
            if (dt <= 0f) return;
            float instantaneous = (positionX - lastX) / dt;
            velocityX = Mathf.Lerp(velocityX, instantaneous, 0.35f);
            lastX = positionX;
            lastTime = unscaledTime;
        }

        // positionX is content.anchoredPosition.x (negative toward the next page).
        public int Resolve(float positionX, float pageStep, int pageCount, float unscaledTime,
            float minFlickSpeed = 300f, float maxFlickSpeed = 2000f, float maxBias = 0.4f)
        {
            if (pageCount <= 0) return -1;
            if (pageStep <= 0f) return 0;
            // A long pause before release should not count as a flick.
            float velocity = unscaledTime - lastTime > 0.12f ? 0f : velocityX;
            float page = -positionX / pageStep;
            float speed = Mathf.InverseLerp(minFlickSpeed, maxFlickSpeed, Mathf.Abs(velocity));
            float bias = Mathf.Clamp(maxBias, 0f, 0.49f) * speed;
            if (velocity < 0f) page += bias;
            else if (velocity > 0f) page -= bias;
            return Mathf.Clamp(Mathf.RoundToInt(page), 0, pageCount - 1);
        }
    }
}
