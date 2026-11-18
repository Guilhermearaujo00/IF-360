using UnityEngine;
using UnityEngine.UI;

namespace RoleUI
{
    /// <summary>Inclina um Image/Graphic (efeito "italico" das caixas graffiti).</summary>
    [AddComponentMenu("RoleUI/Skew")]
    public class RoleSkew : BaseMeshEffect
    {
        public float inclinacao = 0.105f;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x += v.position.y * inclinacao;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
