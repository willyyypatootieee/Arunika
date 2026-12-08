using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>Resolution-independent hotbar pictograms.</summary>
    public sealed class EquipmentIcon : Graphic
    {
        public int kind;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            void Quad(float x, float y, float w, float h)
            {
                int n = vh.currentVertCount;
                Vector2 P(float a, float b) => new Vector2(rect.xMin + a * rect.width, rect.yMin + b * rect.height);
                vh.AddVert(P(x, y), color, Vector2.zero);
                vh.AddVert(P(x, y + h), color, Vector2.zero);
                vh.AddVert(P(x + w, y + h), color, Vector2.zero);
                vh.AddVert(P(x + w, y), color, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
            if (kind == 0)
            {
                Quad(.3f, .12f, .4f, .5f);
                Quad(.19f, .62f, .62f, .18f);
                Quad(.12f, .87f, .1f, .11f);
                Quad(.45f, .89f, .1f, .11f);
                Quad(.78f, .87f, .1f, .11f);
            }
            else if (kind == 1)
            {
                Quad(.15f, .18f, .16f, .28f);
                Quad(.42f, .18f, .16f, .48f);
                Quad(.69f, .18f, .16f, .7f);
            }
            else if (kind == 2)
            {
                Quad(.1f, .13f, .8f, .1f);
                Quad(.44f, .38f, .12f, .48f);
                Quad(.27f, .35f, .46f, .1f);
            }
            else if (kind == 3)
            {
                Quad(.43f, .48f, .14f, .45f);
                Quad(.18f, .22f, .14f, .46f);
                Quad(.68f, .22f, .14f, .46f);
                Quad(.3f, .12f, .4f, .14f);
            }
            else if (kind == 4) // water bottle
            {
                Quad(.31f, .10f, .38f, .60f);
                Quad(.38f, .70f, .24f, .16f);
                Quad(.43f, .87f, .14f, .08f);
            }
            else if (kind == 5) // compass
            {
                Quad(.20f, .20f, .60f, .60f);
                Quad(.46f, .28f, .08f, .45f);
                Quad(.31f, .47f, .38f, .08f);
            }
            else if (kind == 6) // field journal
            {
                Quad(.22f, .13f, .56f, .74f);
                Quad(.34f, .24f, .05f, .52f);
                Quad(.48f, .24f, .05f, .52f);
                Quad(.62f, .24f, .05f, .52f);
            }
            else if (kind == 7) // backpack
            {
                Quad(.25f,.16f,.50f,.60f);
                Quad(.36f,.77f,.28f,.10f);
                Quad(.16f,.27f,.08f,.37f);
                Quad(.76f,.27f,.08f,.37f);
                Quad(.34f,.08f,.09f,.08f);
                Quad(.57f,.08f,.09f,.08f);
            }
            else if(kind==8 || kind==9) // standing / crouched hiker
            {
                float head=kind==8?.78f:.55f;
                Quad(.43f,head,.16f,.16f);
                Quad(.38f,head-.28f,.24f,.24f);
                Quad(.23f,head-.20f,.15f,.07f);
                Quad(.62f,head-.20f,.15f,.07f);
                Quad(.32f,.10f,.12f,head-.39f);
                Quad(.58f,.10f,.12f,head-.39f);
            }
            else if(kind==10 || kind==11) // push / pull arrows
            {
                Quad(.43f,.18f,.14f,.56f);
                float tip=kind==10?.72f:.18f;
                Quad(.30f,tip,.40f,.10f);
                Quad(.37f,kind==10?.82f:.08f,.26f,.10f);
            }
            else // generic camping kit
            {
                Quad(.20f, .18f, .60f, .58f);
                Quad(.30f, .76f, .40f, .12f);
                Quad(.40f, .08f, .20f, .10f);
            }
        }
    }
}
