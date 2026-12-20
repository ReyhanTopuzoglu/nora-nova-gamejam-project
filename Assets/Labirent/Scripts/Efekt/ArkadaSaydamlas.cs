using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Nora büyük bir nesnenin (kemer, kapı, heykel) arkasına geçince nesne yarı saydam olur; oyuncu hiç kaybolmaz.</summary>
    public class ArkadaSaydamlas : MonoBehaviour
    {
        public float enAzSaydamlik = .4f; SpriteRenderer r; Transform oyuncu;
        void Start() { r = GetComponent<SpriteRenderer>(); oyuncu = OyunYoneticisi.Ornek.oyuncu.transform; }
        void Update()
        {
            var b = r.bounds; Vector2 p = oyuncu.position;
            bool arkada = p.y > transform.position.y && p.y < b.max.y - .4f && p.x > b.min.x - .5f && p.x < b.max.x + .5f;
            var c = r.color; c.a = Mathf.MoveTowards(c.a, arkada ? enAzSaydamlik : 1, Time.deltaTime * 4); r.color = c;
        }
    }
}
