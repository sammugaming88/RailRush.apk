using UnityEngine;
using RailRush.Core;

namespace RailRush.World
{
    /// <summary>
    /// Floating power-up token: a spinning icon on a glowing ring. Collected by
    /// the player's overlap query, same as coins, then returned to its pool.
    /// </summary>
    public class PowerUpPickup : MonoBehaviour
    {
        public bool Collected { get; private set; }
        public PowerUpType Type { get; private set; }

        Transform visual;
        readonly GameObject[] icons = new GameObject[4];
        float spin;

        public static PowerUpPickup Create(Transform parent)
        {
            GameObject root = new GameObject("PowerUp");
            root.transform.SetParent(parent, false);

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.75f;

            PowerUpPickup pickup = root.AddComponent<PowerUpPickup>();

            GameObject visualObject = new GameObject("Visual");
            visualObject.transform.SetParent(root.transform, false);
            pickup.visual = visualObject.transform;

            BuildRing(pickup.visual);
            pickup.icons[(int)PowerUpType.Magnet] = pickup.BuildIcon(pickup.visual, PowerUpType.Magnet);
            pickup.icons[(int)PowerUpType.Jetpack] = pickup.BuildIcon(pickup.visual, PowerUpType.Jetpack);
            pickup.icons[(int)PowerUpType.ScoreMultiplier] = pickup.BuildIcon(pickup.visual, PowerUpType.ScoreMultiplier);
            pickup.HideIcons();
            return pickup;
        }

        static void BuildRing(Transform parent)
        {
            MeshBuilder ring = new MeshBuilder();
            const int segments = 18;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                float thickness = 0.09f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.62f;
                Vector3 p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.62f;
                Vector3 inner0 = p0 * (1f - thickness);
                Vector3 inner1 = p1 * (1f - thickness);
                ring.AddQuad(inner0, p0, p1, inner1, new Vector3(0f, 0f, -1f),
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                ring.AddQuad(inner1, p1, p0, inner0, new Vector3(0f, 0f, 1f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f));
            }

            GameObject ringObject = new GameObject("Ring");
            ringObject.transform.SetParent(parent, false);
            MeshFilter filter = ringObject.AddComponent<MeshFilter>();
            filter.sharedMesh = ring.Build("PowerUpRing");
            MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Unlit_Get("power_ring", new Color(0.55f, 0.95f, 1f));
        }

        /// <summary>World-space bounds used for the geometry collision test.</summary>
        public Bounds WorldBounds
        {
            get { return new Bounds(transform.position, Vector3.one * 1.5f); }
        }

        public void Place(Vector3 worldPosition, PowerUpType type)
        {
            Type = type;
            Collected = false;
            transform.position = worldPosition;
            transform.rotation = Quaternion.identity;
            gameObject.SetActive(true);
            HideIcons();
            GameObject icon = icons[(int)type];
            if (icon != null) icon.SetActive(true);
        }

        void HideIcons()
        {
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null) icons[i].SetActive(false);
            }
        }

        GameObject BuildIcon(Transform parent, PowerUpType type)
        {
            GameObject icon = new GameObject("Icon_" + type);
            icon.transform.SetParent(parent, false);

            MeshBuilder mesh = new MeshBuilder();
            Color color;

            switch (type)
            {
                case PowerUpType.Magnet:
                    color = new Color(0.95f, 0.3f, 0.35f);
                    mesh.AddBox(new Vector3(-0.16f, 0f, 0f), new Vector3(0.12f, 0.34f, 0.12f));
                    mesh.AddBox(new Vector3(0.16f, 0f, 0f), new Vector3(0.12f, 0.34f, 0.12f));
                    mesh.AddBox(new Vector3(0f, 0.17f, 0f), new Vector3(0.44f, 0.12f, 0.12f));
                    mesh.AddBox(new Vector3(-0.16f, -0.2f, 0f), new Vector3(0.14f, 0.1f, 0.14f));
                    mesh.AddBox(new Vector3(0.16f, -0.2f, 0f), new Vector3(0.14f, 0.1f, 0.14f));
                    break;
                case PowerUpType.Jetpack:
                    color = new Color(1f, 0.72f, 0.18f);
                    mesh.AddBox(new Vector3(0f, 0f, 0f), new Vector3(0.28f, 0.44f, 0.2f));
                    mesh.AddBox(new Vector3(-0.18f, -0.05f, 0f), new Vector3(0.12f, 0.3f, 0.14f));
                    mesh.AddBox(new Vector3(0.18f, -0.05f, 0f), new Vector3(0.12f, 0.3f, 0.14f));
                    break;
                default:
                    color = new Color(0.55f, 0.9f, 0.35f);
                    mesh.AddBox(new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.14f, 0.12f));
                    mesh.AddBox(new Vector3(0f, 0.14f, 0f), new Vector3(0.14f, 0.16f, 0.12f));
                    break;
            }

            MeshFilter filter = icon.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh.Build("PowerIcon_" + type);
            MeshRenderer renderer = icon.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Lit_Get("power_" + type, color, 0.7f, 0.2f);
            icon.SetActive(false);
            return icon;
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            gameObject.SetActive(false);

            if (GameManager.Instance != null && GameManager.Instance.PowerUps != null)
            {
                GameManager.Instance.PowerUps.Activate(Type);
            }
        }

        void Update()
        {
            spin += Time.deltaTime * 120f;
            if (visual != null)
            {
                visual.localRotation = Quaternion.Euler(0f, spin, 0f);
                visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2.4f) * 0.12f, 0f);
            }
        }
    }
}
