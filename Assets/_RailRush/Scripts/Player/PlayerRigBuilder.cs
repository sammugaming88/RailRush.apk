using UnityEngine;
using RailRush.Controls;
using RailRush.Core;

namespace RailRush.Player
{
    /// <summary>
    /// Builds the runner from primitives with cartoon proportions - oversized head,
    /// chunky shoes, backpack - and attaches an inactive jetpack. Swapping in a
    /// rigged model later means assigning CharacterDefinition.bodyPrefab; every
    /// other system talks to PlayerRig, not to the meshes.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public static PlayerController Create(GameManager game, SwipeInput input, CharacterDefinition character)
        {
            if (character == null) character = CharacterCatalog.Get(0);

            GameObject root = new GameObject("Player");
            PlayerController controller = root.AddComponent<PlayerController>();

            PlayerRig rig = root.AddComponent<PlayerRig>();

            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(root.transform, false);

            // Slot materials, not per-character ones: switching runners only changes colours.
            Material skin = MaterialLibrary.Lit_Get("player_skin", character.skinColor, 0.35f);
            Material shirt = MaterialLibrary.Lit_Get("player_shirt", character.shirtColor, 0.25f);
            Material trousers = MaterialLibrary.Lit_Get("player_trousers", character.trouserColor, 0.2f);
            Material shoes = MaterialLibrary.Lit_Get("player_shoes", character.shoeColor, 0.5f);
            Material accent = MaterialLibrary.Lit_Get("player_accent", character.accentColor, 0.55f);
            Material hair = MaterialLibrary.Lit_Get("player_hair", character.hairColor, 0.3f);

            Transform torso = new GameObject("Torso").transform;
            torso.SetParent(visualRoot, false);
            torso.localPosition = new Vector3(0f, 0.78f, 0f);

            Part(torso, PrimitiveType.Capsule, "Chest", new Vector3(0f, 0.34f, 0f), new Vector3(0.5f, 0.36f, 0.38f), shirt);
            Part(torso, PrimitiveType.Capsule, "Hips", new Vector3(0f, 0.06f, 0f), new Vector3(0.46f, 0.16f, 0.34f), trousers);
            Part(torso, PrimitiveType.Cube, "Backpack", new Vector3(0f, 0.34f, -0.26f), new Vector3(0.36f, 0.44f, 0.2f), accent);

            Transform head = Part(torso, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.9f, 0.01f), new Vector3(0.52f, 0.54f, 0.5f), skin);
            Part(head, PrimitiveType.Sphere, "Hair", new Vector3(0f, 0.18f, -0.02f), new Vector3(0.54f, 0.4f, 0.52f), hair);
            Part(head, PrimitiveType.Cube, "Fringe", new Vector3(0f, 0.19f, 0.22f), new Vector3(0.4f, 0.12f, 0.12f), hair);
            Part(head, PrimitiveType.Cube, "Eyes", new Vector3(0f, 0.02f, 0.245f), new Vector3(0.24f, 0.07f, 0.03f), MaterialLibrary.Lit_Get("eyes", new Color(0.12f, 0.13f, 0.16f), 0.6f));

            Transform leftArm = Limb(torso, "LeftArm", new Vector3(-0.31f, 0.56f, 0f), new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.5f, 0.18f), shirt);
            Transform rightArm = Limb(torso, "RightArm", new Vector3(0.31f, 0.56f, 0f), new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.5f, 0.18f), shirt);
            Part(leftArm, PrimitiveType.Sphere, "LeftHand", new Vector3(0f, -0.5f, 0f), new Vector3(0.17f, 0.17f, 0.17f), skin);
            Part(rightArm, PrimitiveType.Sphere, "RightHand", new Vector3(0f, -0.5f, 0f), new Vector3(0.17f, 0.17f, 0.17f), skin);

            Transform leftLeg = Limb(visualRoot, "LeftLeg", new Vector3(-0.15f, 0.8f, 0f), new Vector3(0f, -0.4f, 0f), new Vector3(0.21f, 0.8f, 0.23f), trousers);
            Transform rightLeg = Limb(visualRoot, "RightLeg", new Vector3(0.15f, 0.8f, 0f), new Vector3(0f, -0.4f, 0f), new Vector3(0.21f, 0.8f, 0.23f), trousers);
            Part(leftLeg, PrimitiveType.Cube, "LeftShoe", new Vector3(0f, -0.74f, 0.05f), new Vector3(0.23f, 0.16f, 0.36f), shoes);
            Part(rightLeg, PrimitiveType.Cube, "RightShoe", new Vector3(0f, -0.74f, 0.05f), new Vector3(0.23f, 0.16f, 0.36f), shoes);

            Transform jetpack = BuildJetpack(torso, accent);
            Transform flame = jetpack.Find("Flame");

            ProceduralRunAnimator animator = visualRoot.gameObject.AddComponent<ProceduralRunAnimator>();
            animator.Controller = controller;
            animator.Rig = rig;

            rig.VisualRoot = visualRoot;
            rig.Torso = torso;
            rig.Head = head;
            rig.LeftArm = leftArm;
            rig.RightArm = rightArm;
            rig.LeftLeg = leftLeg;
            rig.RightLeg = rightLeg;
            rig.Jetpack = jetpack;
            rig.Flame = flame;

            controller.Initialize(game, input, visualRoot, torso);
            ApplyCharacter(rig, character);
            return controller;
        }

        /// <summary>Recolours the existing rig, so a character change costs nothing.</summary>
        public static void ApplyCharacter(PlayerRig rig, CharacterDefinition character)
        {
            if (rig == null || character == null) return;

            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_skin", character.skinColor, 0.35f), character.skinColor);
            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_shirt", character.shirtColor, 0.25f), character.shirtColor);
            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_trousers", character.trouserColor, 0.2f), character.trouserColor);
            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_shoes", character.shoeColor, 0.5f), character.shoeColor);
            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_accent", character.accentColor, 0.55f), character.accentColor);
            MaterialLibrary.SetColor(MaterialLibrary.Lit_Get("player_hair", character.hairColor, 0.3f), character.hairColor);
        }

        static Transform BuildJetpack(Transform parent, Material accent)
        {
            Transform root = new GameObject("Jetpack").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(0f, 0.36f, -0.36f);

            Material body = MaterialLibrary.Lit_Get("jetpack_body", new Color(0.95f, 0.62f, 0.18f), 0.6f, 0.35f);
            Material nozzle = MaterialLibrary.Lit_Get("jetpack_nozzle", new Color(0.3f, 0.32f, 0.36f), 0.5f, 0.7f);

            Part(root, PrimitiveType.Cube, "Tank", new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.5f, 0.22f), body);
            Part(root, PrimitiveType.Cube, "TankL", new Vector3(-0.2f, -0.04f, 0f), new Vector3(0.14f, 0.34f, 0.18f), accent);
            Part(root, PrimitiveType.Cube, "TankR", new Vector3(0.2f, -0.04f, 0f), new Vector3(0.14f, 0.34f, 0.18f), accent);
            Part(root, PrimitiveType.Cylinder, "NozzleL", new Vector3(-0.14f, -0.32f, 0f), new Vector3(0.12f, 0.1f, 0.12f), nozzle);
            Part(root, PrimitiveType.Cylinder, "NozzleR", new Vector3(0.14f, -0.32f, 0f), new Vector3(0.12f, 0.1f, 0.12f), nozzle);

            Transform flame = new GameObject("Flame").transform;
            flame.SetParent(root, false);
            flame.localPosition = new Vector3(0f, -0.55f, 0f);

            MeshBuilder cone = new MeshBuilder();
            cone.AddCone(Vector3.zero, 0.17f, 0.55f, 8);

            GameObject flameObject = new GameObject("FlameMesh");
            flameObject.transform.SetParent(flame, false);
            flameObject.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            MeshFilter filter = flameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = cone.Build("JetFlame");
            MeshRenderer renderer = flameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Unlit_Get("jet_flame", new Color(1f, 0.72f, 0.25f));

            flame.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return root;
        }

        static Transform Limb(Transform parent, string name, Vector3 pivotLocalPosition, Vector3 meshLocalPosition, Vector3 meshScale, Material material)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotLocalPosition;
            Part(pivot, PrimitiveType.Cube, name + "Mesh", meshLocalPosition, meshScale, material);
            return pivot;
        }

        static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;

            return part.transform;
        }
    }
}
