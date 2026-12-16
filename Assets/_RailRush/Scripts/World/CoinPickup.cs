using UnityEngine;
using RailRush.Core;

namespace RailRush.World
{
    /// <summary>
    /// One collectible coin. The trigger sphere is the only physics on it; the
    /// player finds it with an overlap query. While the magnet is active the coin
    /// flies to the runner on its own, which is why the attraction lives here
    /// rather than in a separate manager.
    /// </summary>
    public class CoinPickup : MonoBehaviour
    {
        public bool Collected { get; private set; }

        Transform visual;

        public static CoinPickup Create(Transform parent)
        {
            GameObject root = new GameObject("Coin");
            root.transform.SetParent(parent, false);

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;

            CoinPickup coin = root.AddComponent<CoinPickup>();

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mesh.name = "CoinMesh";
            Collider meshCollider = mesh.GetComponent<Collider>();
            if (meshCollider != null) Destroy(meshCollider);
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mesh.transform.localScale = new Vector3(0.46f, 0.04f, 0.46f);

            Renderer renderer = mesh.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialLibrary.Lit_Get("coin", new Color(1f, 0.82f, 0.22f), 0.92f, 0.85f);
            }

            coin.visual = mesh.transform;
            return coin;
        }

        /// <summary>World-space bounds used for the geometry collision test.</summary>
        public Bounds WorldBounds
        {
            get { return new Bounds(transform.position, Vector3.one); }
        }

        public void Place(Vector3 worldPosition)
        {
            transform.position = worldPosition;
            Collected = false;
            gameObject.SetActive(true);
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            gameObject.SetActive(false);

            GameManager game = GameManager.Instance;
            if (game == null) return;

            game.AddCoin(game.Settings.coinValue);
            if (game.Audio != null) game.Audio.PlayCoin();
        }

        void Update()
        {
            if (visual != null) visual.Rotate(0f, 220f * Time.deltaTime, 0f, Space.Self);

            GameManager game = GameManager.Instance;
            if (game == null || game.PowerUps == null || !game.PowerUps.MagnetActive) return;
            if (game.PowerUps.Player == null) return;

            Vector3 target = game.PowerUps.Player.transform.position + Vector3.up * 1.1f;
            Vector3 delta = target - transform.position;
            float distance = delta.magnitude;
            if (distance > game.Settings.magnetRadius) return;

            transform.position = Vector3.MoveTowards(transform.position, target, (18f + (game.Settings.magnetRadius - distance) * 2.5f) * Time.deltaTime);
            if (distance < 0.9f) Collect();
        }
    }
}
