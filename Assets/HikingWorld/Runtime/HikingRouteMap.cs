using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>Low-cost, north-up schematic derived from the playable scene's real landmarks.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HikingRouteMap : MaskableGraphic, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IPointerClickHandler, UnityEngine.EventSystems.IScrollHandler
    {
        public MountainPlayer player;
        public int selectedLandmark;
        float zoom = 1;
        public float ZoomLevel => zoom;
        Vector2 pan;
        bool centerOnPlayer;
        Vector2[] markerPositions;
        HikingWorldMapAtlas atlas;
        public override Texture mainTexture => atlas != null && atlas.image != null ? atlas.image : Texture2D.whiteTexture;
        protected override void OnEnable()
        {
            atlas=HikingWorldMapAtlas.Load();
            base.OnEnable();
        }
        public bool TryGetMarker(int index, out Vector2 position)
        {
            position = default;
            if (markerPositions == null || index < 0 || index >= markerPositions.Length) return false;
            position = markerPositions[index]; return true;
        }
        public System.Action<int> onSelectLandmark;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {
            if (data.dragging || markerPositions == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, data.position, data.pressEventCamera, out var position)) return;
            SelectAtLocal(position);
        }
        public int SelectAtLocal(Vector2 position)
        {
            if (markerPositions == null) return -1;
            int closest = -1;
            float distance = 22 * 22;
            for (int i = 0; i < markerPositions.Length; i++)
            {
                if (player == null || player.landmarks[i] == null) continue;
                float candidate = (position - markerPositions[i]).sqrMagnitude;
                if (candidate < distance) { closest = i; distance = candidate; }
            }
            if (closest >= 0) { selectedLandmark = closest; onSelectLandmark?.Invoke(closest); SetVerticesDirty(); }
            return closest;
        }
        public void PanBy(Vector2 delta) { if (delta.sqrMagnitude > .001f) { centerOnPlayer = false; pan += delta; SetVerticesDirty(); } }
        public void Zoom(float factor) { zoom = Mathf.Clamp(zoom * factor, 1, 5); SetVerticesDirty(); }
        public void Recenter() { centerOnPlayer = true; pan = Vector2.zero; SetVerticesDirty(); }
        public void OnScroll(UnityEngine.EventSystems.PointerEventData data)
        {
            Zoom(Mathf.Pow(1.15f,data.scrollDelta.y));
        }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData data)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera, out var a) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position-data.delta, data.pressEventCamera, out var b))
                PanBy(a-b);
            SetVerticesDirty();
        }
        float nextRefresh;
        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .25f;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (player == null || player.landmarks == null || player.landmarks.Length == 0) return;
            if (markerPositions == null || markerPositions.Length != player.landmarks.Length)
                markerPositions = new Vector2[player.landmarks.Length];
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (var point in player.landmarks)
            {
                if (point == null) continue;
                var p = new Vector2(point.position.x, point.position.z);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            if (min.x == float.MaxValue) return;
            if (atlas != null && atlas.image != null) { min=atlas.minimum; max=atlas.maximum; }
            var rect = rectTransform.rect;
            // Fill the map window; letterboxing with Clamp sampling stretches
            // the atlas border into long stripes outside the surveyed extent.
            float scale = Mathf.Max(rect.width / Mathf.Max(1, max.x - min.x),
                rect.height / Mathf.Max(1, max.y - min.y));
            Vector2 center = (min + max) * .5f;
            Vector2 Project(Vector3 p) => rect.center + (new Vector2(p.x, p.z) - center) * scale * zoom + pan;
            if (centerOnPlayer)
                center = new Vector2(player.Position.x, player.Position.z);
            Vector2 anchorCenter=center;
            Vector2 halfView = rect.size / (2 * scale * zoom);
            Vector2 viewCenter = center - pan / (scale * zoom);
            viewCenter.x = Mathf.Clamp(viewCenter.x,min.x+halfView.x,max.x-halfView.x);
            viewCenter.y = Mathf.Clamp(viewCenter.y,min.y+halfView.y,max.y-halfView.y);
            pan=(anchorCenter-viewCenter)*(scale*zoom);
            center=anchorCenter;
            Vector2 inkUV=atlas != null ? new Vector2(.9995f,.9995f) : Vector2.zero;
            if (atlas != null && atlas.image != null)
            {
                // Clip by adjusting UVs rather than stretching the survey when panning/zooming.
                Vector2 WorldAt(Vector2 p) => center+(p-rect.center-pan)/(scale*zoom);
                Vector2 UV(Vector2 p) => (WorldAt(p)-min)/(max-min);
                vh.AddVert(new Vector2(rect.xMin,rect.yMin),Color.white,UV(new Vector2(rect.xMin,rect.yMin)));
                vh.AddVert(new Vector2(rect.xMin,rect.yMax),Color.white,UV(new Vector2(rect.xMin,rect.yMax)));
                vh.AddVert(new Vector2(rect.xMax,rect.yMax),Color.white,UV(new Vector2(rect.xMax,rect.yMax)));
                vh.AddVert(new Vector2(rect.xMax,rect.yMin),Color.white,UV(new Vector2(rect.xMax,rect.yMin)));
                vh.AddTriangle(0,1,2); vh.AddTriangle(0,2,3);
            }
            void Diamond(Vector2 p, float radius, Color tint)
            {
                int n = vh.currentVertCount;
                vh.AddVert(p + Vector2.up * radius, tint, inkUV);
                vh.AddVert(p + Vector2.right * radius, tint, inkUV);
                vh.AddVert(p - Vector2.up * radius, tint, inkUV);
                vh.AddVert(p - Vector2.right * radius, tint, inkUV);
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
            }
            void Line(Vector2 a, Vector2 b, Color tint)
            {
                Vector2 side = new Vector2(-(b-a).y,(b-a).x).normalized * .6f;
                int n = vh.currentVertCount;
                vh.AddVert(a-side,tint,inkUV); vh.AddVert(a+side,tint,inkUV);
                vh.AddVert(b+side,tint,inkUV); vh.AddVert(b-side,tint,inkUV);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
            // Survey grid is a reading aid, not fabricated terrain contours or routes.
            var grid = new Color(.3f,.35f,.25f,.15f);
            for (int i=1;i<5;i++)
            {
                float x=Mathf.Lerp(rect.xMin,rect.xMax,i/5f), y=Mathf.Lerp(rect.yMin,rect.yMax,i/5f);
                Line(new Vector2(x,rect.yMin),new Vector2(x,rect.yMax),grid);
                Line(new Vector2(rect.xMin,y),new Vector2(rect.xMax,y),grid);
            }
            // Only real landmark coordinates belong here. Array order is not a trail network,
            // and synthetic sine waves are not topographic contour data.
            for (int i = 0; i < player.landmarks.Length; i++)
            {
                var point = player.landmarks[i];
                if (point == null) continue;
                Vector2 p = Project(point.position);
                markerPositions[i] = p;
                Diamond(p, i == selectedLandmark ? 10 : 6, new Color(.30f,.20f,.10f));
                Diamond(p, i == selectedLandmark ? 7 : 4,
                    i == selectedLandmark ? new Color(.68f,.19f,.09f) : new Color(.96f,.84f,.53f));
            }
            Vector2 location = Project(player.Position);
            location.x = Mathf.Clamp(location.x, rect.xMin + 6, rect.xMax - 6);
            location.y = Mathf.Clamp(location.y, rect.yMin + 6, rect.yMax - 6);
            Diamond(location, 10, new Color(.98f,.91f,.70f));
            Diamond(location, 7, new Color(.08f,.28f,.29f));
            if (player.ActiveCamera != null)
            {
                var forward=player.ActiveCamera.transform.forward;
                Vector2 direction=new Vector2(forward.x,forward.z).normalized;
                Vector2 side=new Vector2(-direction.y,direction.x);
                int n=vh.currentVertCount;
                var tint=new Color(.76f,.24f,.10f);
                vh.AddVert(location+direction*16,tint,inkUV);
                vh.AddVert(location-direction*3+side*5,tint,inkUV);
                vh.AddVert(location-direction*3-side*5,tint,inkUV);
                vh.AddTriangle(n,n+1,n+2);
            }
        }
    }
}
