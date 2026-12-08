using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>Unscaled, controller-safe paper turn. Only the leaf moves, never the XR canvas.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArunikaPageTurn : MaskableGraphic
    {
        float started = -10;
        bool needsFinalClear;
        public void Turn()
        {
            // This graphic has no captured front/back content. Drawing opaque
            // parchment here hides live controls and looks like a stuck page.
            // Physical books own their actual printed leaf animation instead.
            started=-10; needsFinalClear=false;
            canvasRenderer.Clear(); SetVerticesDirty();
        }
        public bool Turning => Time.unscaledTime - started < .55f;
        protected override void Awake() { base.Awake(); raycastTarget = false; }
        void Update()
        {
            if(!needsFinalClear) return;
            SetVerticesDirty();
            // A slow frame can skip the old .55–.65 second cleanup window,
            // leaving the last opaque leaf mesh over the controls indefinitely.
            if(!Turning) needsFinalClear=false;
        }
        protected override void OnDisable()
        {
            started=-10; needsFinalClear=false;
            base.OnDisable();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float t = (Time.unscaledTime - started) / .55f;
            if (t < 0 || t >= 1) return;
            var r = rectTransform.rect;
            float angle = Mathf.SmoothStep(0, Mathf.PI, t);
            const int strips = 24;
            for (int i = 0; i < strips; i++)
            {
                float a = i / (float)strips, b = (i + 1) / (float)strips;
                Vector2 P(float u, float y) => new Vector2(r.center.x + u * r.width * .5f * Mathf.Cos(angle),
                    y + Mathf.Sin(u * Mathf.PI) * Mathf.Sin(angle) * 18);
                var tint = Color.Lerp(new Color(.96f,.89f,.73f), new Color(.57f,.43f,.26f), Mathf.Sin(angle) * a * .55f);
                int n = vh.currentVertCount;
                vh.AddVert(P(a,r.yMin+22),tint,Vector2.zero); vh.AddVert(P(a,r.yMax-22),tint,Vector2.zero);
                vh.AddVert(P(b,r.yMax-22),tint,Vector2.zero); vh.AddVert(P(b,r.yMin+22),tint,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
