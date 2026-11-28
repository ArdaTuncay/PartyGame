using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Sahnenin oyuncu doğma noktaları (alt nesneler, oyuncu sırasına göre). Her mini oyun sahnesinde bir tane olur;
    /// PlayerSpawner sahne yüklenince bunu arar, yoksa kendi varsayılan noktalarını kullanır.
    /// </summary>
    public sealed class SpawnPoints : MonoBehaviour
    {
        public int Count => transform.childCount;

        public Transform Get(int index) => transform.GetChild(index % Mathf.Max(1, transform.childCount));

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            foreach (Transform point in transform)
            {
                Gizmos.DrawWireSphere(point.position + Vector3.up, 0.5f);
                Gizmos.DrawLine(point.position + Vector3.up, point.position + Vector3.up + point.forward);
            }
        }
    }
}
