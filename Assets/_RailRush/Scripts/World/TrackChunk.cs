using System.Collections.Generic;
using UnityEngine;
using RailRush.Core;

namespace RailRush.World
{
    public enum ChunkStyle
    {
        OpenYard = 0,
        Station = 1,
        Tunnel = 2
    }

    /// <summary>
    /// One 32 m slice of railway. Static geometry - ballast, six rails, sleepers,
    /// graffiti walls or station platforms, city blocks, billboards, catenary and
    /// skyline - is merged into a handful of textured meshes the first time the
    /// chunk is built, then never rebuilt. Recycling only moves the transform and
    /// reshuffles the billboards, which is what keeps Android frame times flat.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class TrackChunk : MonoBehaviour
    {
        public float Length { get; private set; }
        public ChunkStyle Style { get; private set; }
        public float StartZ { get { return transform.position.z; } }
        public float EndZ { get { return transform.position.z + Length; } }

        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<CoinPickup> Coins = new List<CoinPickup>();
        public readonly List<PowerUpPickup> PowerUps = new List<PowerUpPickup>();

        GameSettings settings;
        readonly List<Transform> billboards = new List<Transform>();

        // Shared, cached materials - created once for the whole game.
        static Material gravelMat;
        static Material railMat;
        static Material sleeperMat;
        static Material concreteMat;
        static Material tileMat;
        static Material wallMat;
        static Material roofMat;
        static Material lampMat;
        static Material skylineMat;
        static Material[] facadeMats;
        static Material[] posterMats;

        static void EnsureMaterials()
        {
            if (gravelMat != null) return;

            gravelMat = MaterialLibrary.Lit_Get("gravel", new Color(0.92f, 0.92f, 0.92f), 0.05f, 0f,
                ProceduralTextures.Gravel(), 0.45f, 0.45f);
            railMat = MaterialLibrary.Lit_Get("rail", new Color(0.86f, 0.88f, 0.92f), 0.78f, 0.85f,
                ProceduralTextures.Steel(), 1.4f, 0.4f);
            sleeperMat = MaterialLibrary.Lit_Get("sleeper", new Color(0.8f, 0.76f, 0.72f), 0.12f, 0f,
                ProceduralTextures.Wood(), 0.5f, 0.5f);
            concreteMat = MaterialLibrary.Lit_Get("concrete", new Color(0.95f, 0.95f, 0.94f), 0.14f, 0f,
                ProceduralTextures.Concrete(), 0.28f, 0.28f);
            tileMat = MaterialLibrary.Lit_Get("tiles", new Color(0.97f, 0.97f, 0.95f), 0.28f, 0f,
                ProceduralTextures.Tiles(), 0.5f, 0.5f);
            wallMat = MaterialLibrary.Lit_Get("wall", new Color(0.95f, 0.95f, 0.95f), 0.1f, 0f,
                ProceduralTextures.Graffiti(), 0.11f, 0.11f);
            roofMat = MaterialLibrary.Lit_Get("roof", new Color(0.36f, 0.38f, 0.42f), 0.2f, 0.1f);
            lampMat = MaterialLibrary.Unlit_Get("lamp", new Color(1f, 0.95f, 0.8f));
            skylineMat = MaterialLibrary.Lit_Get("skyline", new Color(0.62f, 0.68f, 0.78f), 0.05f);

            facadeMats = new Material[3];
            posterMats = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                facadeMats[i] = MaterialLibrary.Lit_Get("facade" + i, Color.white, 0.18f, 0f,
                    ProceduralTextures.Facade(i), 0.2f, 0.045f);
                posterMats[i] = MaterialLibrary.Lit_Get("poster" + i, Color.white, 0.3f, 0f,
                    ProceduralTextures.Poster(i), 1f, 1f);
            }
        }

        public void Build(GameSettings gameSettings, ChunkStyle style, int seed)
        {
            EnsureMaterials();

            settings = gameSettings;
            Length = gameSettings.chunkLength;
            Style = style;
            name = "Chunk_" + style;

            System.Random rng = new System.Random(seed);

            BuildTrack();
            BuildBillboards(seed);
            BuildSkyline(rng);

            switch (Style)
            {
                case ChunkStyle.Station: BuildStation(rng); break;
                case ChunkStyle.Tunnel: BuildTunnel(); break;
                default: BuildOpenYard(rng); break;
            }

            RandomizeScenery(seed);
        }

        // ------------------------------------------------------------------
        // Track bed
        // ------------------------------------------------------------------

        void BuildTrack()
        {
            float length = Length;
            float laneWidth = settings.laneWidth;

            MeshBuilder ballast = new MeshBuilder();
            ballast.AddBox(new Vector3(0f, -0.16f, length * 0.5f), new Vector3(9.4f, 0.32f, length));
            AddMeshObject("Ballast", ballast, gravelMat);

            MeshBuilder rails = new MeshBuilder();
            MeshBuilder sleepers = new MeshBuilder();

            for (int lane = 0; lane < settings.LaneCount; lane++)
            {
                float laneX = (lane - 1) * laneWidth;

                rails.AddBox(new Vector3(laneX - 0.72f, 0.09f, length * 0.5f), new Vector3(0.13f, 0.18f, length));
                rails.AddBox(new Vector3(laneX + 0.72f, 0.09f, length * 0.5f), new Vector3(0.13f, 0.18f, length));

                for (float z = 0.6f; z < length; z += 1.7f)
                {
                    sleepers.AddBox(new Vector3(laneX, 0.02f, z), new Vector3(2.3f, 0.1f, 0.42f));
                }
            }

            AddMeshObject("Rails", rails, railMat);
            AddMeshObject("Sleepers", sleepers, sleeperMat);
        }

        void BuildOpenYard(System.Random rng)
        {
            float length = Length;

            MeshBuilder ground = new MeshBuilder();
            ground.AddBox(new Vector3(-8f, -0.24f, length * 0.5f), new Vector3(7f, 0.3f, length));
            ground.AddBox(new Vector3(8f, -0.24f, length * 0.5f), new Vector3(7f, 0.3f, length));
            AddMeshObject("SideGround", ground, concreteMat);

            MeshBuilder wall = new MeshBuilder();
            wall.AddBoxWalls(new Vector3(-6.9f, 1.25f, length * 0.5f), new Vector3(0.36f, 2.5f, length));
            wall.AddBoxWalls(new Vector3(6.9f, 1.25f, length * 0.5f), new Vector3(0.36f, 2.5f, length));
            AddMeshObject("TracksideWalls", wall, wallMat);

            MeshBuilder caps = new MeshBuilder();
            caps.AddBox(new Vector3(-6.9f, 2.56f, length * 0.5f), new Vector3(0.52f, 0.12f, length));
            caps.AddBox(new Vector3(6.9f, 2.56f, length * 0.5f), new Vector3(0.52f, 0.12f, length));
            AddMeshObject("WallCaps", caps, concreteMat);

            MeshBuilder catenary = new MeshBuilder();
            for (float z = 4f; z < length; z += 16f)
            {
                catenary.AddBox(new Vector3(-7.7f, 3.4f, z), new Vector3(0.24f, 6.8f, 0.24f));
                catenary.AddBox(new Vector3(7.7f, 3.4f, z), new Vector3(0.24f, 6.8f, 0.24f));
                catenary.AddBox(new Vector3(0f, 6.6f, z), new Vector3(15.4f, 0.16f, 0.16f));
            }
            AddMeshObject("Catenary", catenary, railMat);

            BuildCity(rng, 12f, 30f, 7);

            if (rng.NextDouble() < 0.34) BuildOverbridge();
        }

        void BuildStation(System.Random rng)
        {
            float length = Length;

            MeshBuilder platform = new MeshBuilder();
            platform.AddBoxTop(new Vector3(-5.9f, 0.8f, length * 0.5f), new Vector3(3.8f, 0.02f, length));
            platform.AddBox(new Vector3(-5.9f, 0.4f, length * 0.5f), new Vector3(3.8f, 0.8f, length));
            platform.AddBoxTop(new Vector3(5.9f, 0.8f, length * 0.5f), new Vector3(3.8f, 0.02f, length));
            platform.AddBox(new Vector3(5.9f, 0.4f, length * 0.5f), new Vector3(3.8f, 0.8f, length));
            AddMeshObject("Platform", platform, tileMat);

            MeshBuilder edge = new MeshBuilder();
            edge.AddBox(new Vector3(-4.02f, 0.82f, length * 0.5f), new Vector3(0.44f, 0.05f, length));
            edge.AddBox(new Vector3(4.02f, 0.82f, length * 0.5f), new Vector3(0.44f, 0.05f, length));
            AddMeshObject("PlatformEdge", edge, MaterialLibrary.Lit_Get("edge_yellow", new Color(0.98f, 0.8f, 0.2f), 0.3f));

            MeshBuilder pillars = new MeshBuilder();
            MeshBuilder canopy = new MeshBuilder();
            for (float z = 3f; z < length; z += 8f)
            {
                pillars.AddBox(new Vector3(-5.9f, 2.4f, z), new Vector3(0.36f, 3.2f, 0.36f));
                pillars.AddBox(new Vector3(5.9f, 2.4f, z), new Vector3(0.36f, 3.2f, 0.36f));
            }
            canopy.AddBox(new Vector3(-5.9f, 4.1f, length * 0.5f), new Vector3(4.4f, 0.24f, length));
            canopy.AddBox(new Vector3(5.9f, 4.1f, length * 0.5f), new Vector3(4.4f, 0.24f, length));
            AddMeshObject("Pillars", pillars, concreteMat);
            AddMeshObject("Canopy", canopy, roofMat);

            BuildCity(rng, 13f, 26f, 5);
        }

        void BuildTunnel()
        {
            float length = Length;

            MeshBuilder walls = new MeshBuilder();
            walls.AddBoxWalls(new Vector3(-6.9f, 2.7f, length * 0.5f), new Vector3(0.7f, 5.4f, length));
            walls.AddBoxWalls(new Vector3(6.9f, 2.7f, length * 0.5f), new Vector3(0.7f, 5.4f, length));
            AddMeshObject("TunnelWalls", walls, wallMat);

            MeshBuilder ceiling = new MeshBuilder();
            ceiling.AddBox(new Vector3(0f, 5.6f, length * 0.5f), new Vector3(14.5f, 0.4f, length));
            AddMeshObject("TunnelCeiling", ceiling, concreteMat);

            MeshBuilder lamps = new MeshBuilder();
            for (float z = 3f; z < length; z += 6.5f)
            {
                lamps.AddBox(new Vector3(-6.5f, 4.5f, z), new Vector3(0.14f, 0.24f, 1.1f));
                lamps.AddBox(new Vector3(6.5f, 4.5f, z), new Vector3(0.14f, 0.24f, 1.1f));
            }
            AddMeshObject("TunnelLamps", lamps, lampMat);
        }

        void BuildOverbridge()
        {
            float length = Length;
            float z = length * 0.5f;

            MeshBuilder deck = new MeshBuilder();
            deck.AddBox(new Vector3(0f, 6.2f, z), new Vector3(17f, 0.7f, 3.4f));
            deck.AddBox(new Vector3(0f, 6.75f, z - 1.55f), new Vector3(17f, 0.5f, 0.28f));
            deck.AddBox(new Vector3(0f, 6.75f, z + 1.55f), new Vector3(17f, 0.5f, 0.28f));
            deck.AddBox(new Vector3(-7.2f, 3.1f, z), new Vector3(0.9f, 6.2f, 0.9f));
            deck.AddBox(new Vector3(7.2f, 3.1f, z), new Vector3(0.9f, 6.2f, 0.9f));
            AddMeshObject("Overbridge", deck, concreteMat);
        }

        void BuildCity(System.Random rng, float minX, float maxX, int count)
        {
            MeshBuilder[] facades = new MeshBuilder[3];
            for (int i = 0; i < 3; i++) facades[i] = new MeshBuilder();
            MeshBuilder roofs = new MeshBuilder();

            for (int i = 0; i < count; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * Range(rng, minX, maxX);
                float z = Range(rng, 0f, Length);
                float width = Range(rng, 6f, 11f);
                float depth = Range(rng, 6f, 11f);
                float height = Range(rng, 9f, 26f);

                int variant = rng.Next(0, 3);
                Vector3 center = new Vector3(x, height * 0.5f - 0.3f, z);
                facades[variant].AddBoxWalls(center, new Vector3(width, height, depth));
                roofs.AddBoxTop(new Vector3(x, height - 0.29f, z), new Vector3(width * 1.02f, 0.02f, depth * 1.02f));
                roofs.AddBox(new Vector3(x, height - 0.2f, z), new Vector3(width * 0.3f, 0.5f, depth * 0.3f));
            }

            for (int i = 0; i < 3; i++)
            {
                if (facades[i].VertexCount == 0) continue;
                AddMeshObject("CityBlock_" + i, facades[i], facadeMats[i]);
            }
            AddMeshObject("Roofs", roofs, roofMat);
        }

        void BuildSkyline(System.Random rng)
        {
            if (Style == ChunkStyle.Tunnel) return;

            MeshBuilder skyline = new MeshBuilder();
            for (int i = 0; i < 12; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * Range(rng, 34f, 62f);
                float z = Range(rng, -10f, Length + 10f);
                float width = Range(rng, 8f, 18f);
                float depth = Range(rng, 8f, 18f);
                float height = Range(rng, 16f, 46f);
                skyline.AddBoxWalls(new Vector3(x, height * 0.5f, z), new Vector3(width, height, depth));
            }
            AddMeshObject("Skyline", skyline, skylineMat);
        }

        // ------------------------------------------------------------------
        // Billboards (repositioned on every recycle for variety)
        // ------------------------------------------------------------------

        void BuildBillboards(int seed)
        {
            System.Random rng = new System.Random(seed + 991);

            for (int i = 0; i < 3; i++)
            {
                GameObject root = new GameObject("Billboard_" + i);
                root.transform.SetParent(transform, false);

                MeshBuilder face = new MeshBuilder();
                face.AddQuad(new Vector3(-3f, -1.5f, 0f), new Vector3(3f, -1.5f, 0f),
                             new Vector3(3f, 1.5f, 0f), new Vector3(-3f, 1.5f, 0f),
                             new Vector3(0f, 0f, -1f),
                             new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));

                GameObject faceObject = new GameObject("Face");
                faceObject.transform.SetParent(root.transform, false);
                MeshFilter filter = faceObject.AddComponent<MeshFilter>();
                filter.sharedMesh = face.Build("BillboardFace");
                MeshRenderer renderer = faceObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = posterMats[i % posterMats.Length];

                MeshBuilder frame = new MeshBuilder();
                frame.AddBox(new Vector3(0f, 0f, 0.08f), new Vector3(6.2f, 3.2f, 0.16f));
                frame.AddBox(new Vector3(0f, -2.4f, 0.08f), new Vector3(0.24f, 1.6f, 0.24f));
                frame.AddBox(new Vector3(0f, 1.9f, 0.08f), new Vector3(6.2f, 0.18f, 0.2f));

                GameObject frameObject = new GameObject("Frame");
                frameObject.transform.SetParent(root.transform, false);
                MeshFilter frameFilter = frameObject.AddComponent<MeshFilter>();
                frameFilter.sharedMesh = frame.Build("BillboardFrame");
                MeshRenderer frameRenderer = frameObject.AddComponent<MeshRenderer>();
                frameRenderer.sharedMaterial = roofMat;

                billboards.Add(root.transform);
                PositionBillboard(root.transform, rng, i);
            }
        }

        void PositionBillboard(Transform billboard, System.Random rng, int index)
        {
            bool visible = Style != ChunkStyle.Tunnel && rng.NextDouble() < 0.8;
            billboard.gameObject.SetActive(visible);
            if (!visible) return;

            float side = (index % 2 == 0) ? -1f : 1f;
            float x = side * Range(rng, 8.6f, 10.4f);
            float z = Range(rng, 4f, Length - 4f);
            float height = Range(rng, 2.6f, 4.2f);

            billboard.localPosition = new Vector3(x, height, z);
            billboard.localRotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        }

        /// <summary>Re-places the billboards for this chunk. No allocation, no instantiation.</summary>
        public void RandomizeScenery(int seed)
        {
            System.Random rng = new System.Random(seed + 4411);
            for (int i = 0; i < billboards.Count; i++) PositionBillboard(billboards[i], rng, i);
        }

        static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        void AddMeshObject(string objectName, MeshBuilder builder, Material material)
        {
            if (builder.VertexCount == 0) return;

            GameObject go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = builder.Build(objectName + "_Mesh");
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }
    }
}
