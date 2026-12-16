using UnityEngine;
using RailRush.Core;

namespace RailRush.World
{
    public enum HazardType
    {
        /// <summary>Low barrier - jump over it.</summary>
        Barrier = 0,
        /// <summary>Overhead gantry - slide under it.</summary>
        OverheadBar = 1,
        /// <summary>Concrete block - change lane.</summary>
        Blocker = 2,
        /// <summary>Parked train - change lane.</summary>
        Train = 3,
        /// <summary>Train running toward the player - change lane, quickly.</summary>
        OncomingTrain = 4
    }

    /// <summary>
    /// One obstacle. The collider is a trigger box tested by the player's overlap
    /// query; the visual is a small set of merged meshes. Dimensions are tied to
    /// the player's stand/slide heights: a barrier tops out at 0.85 m and an
    /// overhead gantry starts at 1.3 m, so each one has exactly one answer.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        public HazardType Type { get; private set; }
        public BoxCollider Box { get; private set; }
        public float ApproachSpeed { get; set; }
        /// <summary>Set once the player has passed this train, so missions count it once.</summary>
        public bool DodgedCounted { get; set; }

        /// <summary>
        /// World-space bounds used for the geometry collision test. Computed from the
        /// transform and the box size rather than from Collider.bounds, so it is exact
        /// in the same frame the object moved (hazards are never rotated).
        /// </summary>
        public Bounds WorldBounds
        {
            get
            {
                if (Box == null) return new Bounds(transform.position, Vector3.one);
                return new Bounds(transform.position + Box.center, Box.size);
            }
        }
        public bool IsTrain { get { return Type == HazardType.Train || Type == HazardType.OncomingTrain; } }

        float length;

        public static Hazard Create(Transform parent, HazardType type)
        {
            GameObject root = new GameObject("Hazard_" + type);
            root.transform.SetParent(parent, false);
            Hazard hazard = root.AddComponent<Hazard>();
            hazard.Build(type);
            return hazard;
        }

        void Build(HazardType type)
        {
            Type = type;
            ApproachSpeed = 0f;
            DodgedCounted = false;
            Box = gameObject.AddComponent<BoxCollider>();
            Box.isTrigger = true;

            switch (type)
            {
                case HazardType.Barrier: BuildBarrier(); break;
                case HazardType.OverheadBar: BuildGantry(); break;
                case HazardType.Blocker: BuildBlocker(); break;
                default: BuildTrain(type == HazardType.OncomingTrain); break;
            }
        }

        void SetBox(Vector3 center, Vector3 size)
        {
            Box.center = center;
            Box.size = size;
        }

        void BuildBarrier()
        {
            float width = 2.0f;
            float height = 0.85f;
            SetBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.5f));

            MeshBuilder red = new MeshBuilder();
            MeshBuilder white = new MeshBuilder();
            const int stripes = 7;
            float stripeWidth = width / stripes;

            for (int i = 0; i < stripes; i++)
            {
                float x = -width * 0.5f + stripeWidth * (i + 0.5f);
                MeshBuilder target = (i % 2 == 0) ? red : white;
                target.AddBox(new Vector3(x, height * 0.66f, 0f), new Vector3(stripeWidth, height * 0.5f, 0.14f));
            }

            red.AddBox(new Vector3(-width * 0.44f, height * 0.3f, 0f), new Vector3(0.11f, height * 0.6f, 0.11f));
            red.AddBox(new Vector3(width * 0.44f, height * 0.3f, 0f), new Vector3(0.11f, height * 0.6f, 0.11f));
            red.AddBox(new Vector3(0f, 0.06f, 0f), new Vector3(width * 0.96f, 0.12f, 0.16f));

            AddMesh("BarrierRed", red, MaterialLibrary.Lit_Get("hazard_red", new Color(0.92f, 0.22f, 0.2f), 0.35f));
            AddMesh("BarrierWhite", white, MaterialLibrary.Lit_Get("hazard_white", new Color(0.97f, 0.97f, 0.94f), 0.35f));
        }

        void BuildGantry()
        {
            float width = 2.3f;
            float bottom = 1.3f;
            float thickness = 0.6f;
            SetBox(new Vector3(0f, bottom + thickness * 0.5f, 0f), new Vector3(width, thickness, 0.45f));

            MeshBuilder frame = new MeshBuilder();
            frame.AddBox(new Vector3(0f, bottom + thickness * 0.5f, 0f), new Vector3(width, thickness, 0.34f));
            frame.AddBox(new Vector3(-width * 0.5f + 0.1f, 2.8f, 0f), new Vector3(0.2f, 2.8f, 0.2f));
            frame.AddBox(new Vector3(width * 0.5f - 0.1f, 2.8f, 0f), new Vector3(0.2f, 2.8f, 0.2f));
            frame.AddBox(new Vector3(0f, 2.75f, 0f), new Vector3(width, 0.16f, 0.2f));

            MeshBuilder warning = new MeshBuilder();
            warning.AddBox(new Vector3(0f, bottom + thickness * 0.5f, -0.18f), new Vector3(width * 0.92f, thickness * 0.5f, 0.05f));

            AddMesh("GantryFrame", frame, MaterialLibrary.Lit_Get("hazard_metal", new Color(0.55f, 0.58f, 0.62f), 0.6f, 0.55f,
                ProceduralTextures.Steel(), 1f, 0.5f));
            AddMesh("GantryWarning", warning, MaterialLibrary.Lit_Get("hazard_yellow", new Color(1f, 0.8f, 0.14f), 0.45f));
        }

        void BuildBlocker()
        {
            float width = 2.0f;
            float height = 2.4f;
            SetBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.95f));

            MeshBuilder body = new MeshBuilder();
            body.AddBoxWalls(new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.9f));
            body.AddBoxTop(new Vector3(0f, height + 0.01f, 0f), new Vector3(width, 0.02f, 0.9f));
            body.AddBox(new Vector3(0f, height + 0.07f, 0f), new Vector3(width * 1.05f, 0.14f, 0.98f));

            MeshBuilder stripe = new MeshBuilder();
            stripe.AddBox(new Vector3(0f, height * 0.66f, -0.46f), new Vector3(width * 0.88f, 0.3f, 0.04f));
            stripe.AddBox(new Vector3(0f, height * 0.34f, -0.46f), new Vector3(width * 0.88f, 0.3f, 0.04f));

            AddMesh("BlockerBody", body, MaterialLibrary.Lit_Get("blocker_wall", Color.white, 0.12f, 0f,
                ProceduralTextures.Graffiti(), 0.3f, 0.3f));
            AddMesh("BlockerStripe", stripe, MaterialLibrary.Lit_Get("hazard_black", new Color(0.16f, 0.16f, 0.18f), 0.25f));
        }

        void BuildTrain(bool oncoming)
        {
            float width = 2.1f;
            float height = 3.2f;
            length = oncoming ? 16f : 14f;

            SetBox(new Vector3(0f, height * 0.5f, length * 0.5f), new Vector3(width, height, length));

            Color bodyColor = oncoming ? new Color(0.95f, 0.55f, 0.16f) : new Color(0.86f, 0.28f, 0.24f);
            string bodyKey = oncoming ? "train_orange" : "train_red";

            MeshBuilder body = new MeshBuilder();
            body.AddBox(new Vector3(0f, height * 0.5f + 0.2f, length * 0.5f), new Vector3(width, height - 0.6f, length));
            body.AddBox(new Vector3(0f, height - 0.05f, length * 0.5f), new Vector3(width * 0.94f, 0.18f, length * 0.99f));
            body.AddBox(new Vector3(0f, 0.32f, length * 0.5f), new Vector3(width * 0.92f, 0.4f, length * 0.98f));

            MeshBuilder glass = new MeshBuilder();
            int windowCount = oncoming ? 5 : 4;
            for (int i = 0; i < windowCount; i++)
            {
                float z = 1.5f + i * (length - 3f) / windowCount;
                glass.AddBox(new Vector3(0f, height * 0.74f, z), new Vector3(width * 1.01f, 0.8f, 1.9f));
            }

            MeshBuilder trim = new MeshBuilder();
            trim.AddBox(new Vector3(0f, height * 0.5f, length - 0.02f), new Vector3(width * 0.9f, height * 0.72f, 0.12f));
            trim.AddBox(new Vector3(0f, height * 0.5f, 0.02f), new Vector3(width * 0.9f, height * 0.72f, 0.12f));

            MeshBuilder undercarriage = new MeshBuilder();
            for (int i = 0; i < 2; i++)
            {
                float z = length * (0.22f + i * 0.5f);
                undercarriage.AddBox(new Vector3(0f, 0.16f, z), new Vector3(width * 0.8f, 0.32f, 2.4f));
            }

            MeshBuilder headlights = new MeshBuilder();
            headlights.AddBox(new Vector3(-width * 0.3f, height * 0.34f, oncoming ? -0.02f : length + 0.02f), new Vector3(0.34f, 0.22f, 0.06f));
            headlights.AddBox(new Vector3(width * 0.3f, height * 0.34f, oncoming ? -0.02f : length + 0.02f), new Vector3(0.34f, 0.22f, 0.06f));

            AddMesh("TrainBody", body, MaterialLibrary.Lit_Get(bodyKey, bodyColor, 0.55f, 0.35f));
            AddMesh("TrainGlass", glass, MaterialLibrary.Lit_Get("train_glass", new Color(0.09f, 0.14f, 0.2f), 0.9f, 0.25f));
            AddMesh("TrainTrim", trim, MaterialLibrary.Lit_Get("train_trim", new Color(0.95f, 0.95f, 0.93f), 0.4f));
            AddMesh("TrainBogies", undercarriage, MaterialLibrary.Lit_Get("train_gear", new Color(0.2f, 0.21f, 0.24f), 0.3f, 0.4f));
            AddMesh("TrainLights", headlights, MaterialLibrary.Unlit_Get("headlight", new Color(1f, 0.96f, 0.78f)));
        }

        void AddMesh(string objectName, MeshBuilder builder, Material material)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = builder.Build(objectName);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        /// <summary>Places the hazard on a lane at an absolute Z along the track.</summary>
        public void Place(float laneX, float worldZ)
        {
            transform.position = new Vector3(laneX, 0f, worldZ);
            transform.rotation = Quaternion.identity;
        }

        public float Length { get { return length; } }
    }
}
