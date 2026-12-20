using UnityEngine;

namespace Nora.Letter
{
    /// <summary>Alt nesnelerdeki bütün Renderer'ların çizim sırasını tek değerle kaydırır. SortingGroup yerine; editörde ve kayıtta anında uygulanır.</summary>
    public class RendererOrderGroup : MonoBehaviour
    {
        [SerializeField] int order;
        [SerializeField] Renderer[] renderers = new Renderer[0];
        [SerializeField] int[] offsets = new int[0];
        public int Order { get => order; set { order = value; Apply(); } }
        public void Capture(int baseOrder)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            offsets = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) offsets[i] = renderers[i].sortingOrder;
            order = baseOrder; Apply();
        }
        public void Apply()
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].sortingOrder = order + (i < offsets.Length ? offsets[i] : 0);
        }
        void OnEnable() => Apply();
    }
}
