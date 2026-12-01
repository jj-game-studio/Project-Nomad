using UnityEngine;
using UnityEngine.UI;

namespace Nomad.Game
{
    // 크기가 바뀌어도 모서리와 테두리 두께가 유지되는 석재/금속 프레임입니다.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FantasyFrameGraphic : MaskableGraphic
    {
        public Color Border = FantasyUi.Gold;
        public float Thickness = 2;
        public float Corner = 12;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Polygon(vh, rect, Border);
            rect.xMin += Thickness; rect.xMax -= Thickness;
            rect.yMin += Thickness; rect.yMax -= Thickness;
            Polygon(vh, rect, color);
        }

        private void Polygon(VertexHelper vh, Rect r, Color tint)
        {
            float c = Mathf.Min(Corner, Mathf.Min(r.width, r.height) * 0.25f);
            Vector2[] points = { new(r.xMin+c,r.yMin), new(r.xMax-c,r.yMin), new(r.xMax,r.yMin+c),
                new(r.xMax,r.yMax-c), new(r.xMax-c,r.yMax), new(r.xMin+c,r.yMax), new(r.xMin,r.yMax-c), new(r.xMin,r.yMin+c) };
            int first = vh.currentVertCount;
            vh.AddVert(r.center, tint, Vector2.zero);
            foreach (Vector2 point in points) vh.AddVert(point, tint, Vector2.zero);
            for (int i = 0; i < points.Length; i++) vh.AddTriangle(first, first+1+(i+1)%points.Length, first+1+i);
        }
    }
}
