using UnityEngine;
using UnityEngine.UI;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Zero-draw, zero-overdraw raycast-only UI graphic for invisible touch zones.
    /// Emits 0 vertices so transparent full-screen touch areas never trigger fragment shader fillrate cost.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NonDrawingGraphic : MaskableGraphic
    {
        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
        }
    }
}
