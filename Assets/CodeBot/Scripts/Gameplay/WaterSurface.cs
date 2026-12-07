using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>Animează apa: deplasează textura (offset) și ușor înălțimea suprafeței.</summary>
    public class WaterSurface : MonoBehaviour
    {
        [SerializeField] private Renderer surface;
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.03f, 0.02f);
        [SerializeField] private float waveHeight = 0.03f;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private MaterialPropertyBlock _block;
        private float _baseY;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _baseY = transform.localPosition.y;
        }

        private void Update()
        {
            if (surface == null) return;
            var offset = scrollSpeed * Time.time;
            surface.GetPropertyBlock(_block);
            // _BaseMap_ST = (tiling.x, tiling.y, offset.x, offset.y)
            var mat = surface.sharedMaterial;
            Vector2 tiling = mat != null ? mat.GetTextureScale(BaseMapId) : Vector2.one;
            _block.SetVector("_BaseMap_ST", new Vector4(tiling.x, tiling.y, offset.x, offset.y));
            surface.SetPropertyBlock(_block);
            var p = transform.localPosition;
            p.y = _baseY + Mathf.Sin(Time.time * 0.8f) * waveHeight;
            transform.localPosition = p;
        }
    }
}
