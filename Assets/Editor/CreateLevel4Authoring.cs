using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateLevel4Authoring
{
    private const string TargetSceneName = "FinalScene";
    private const float LevelWidth = 100f;

    [MenuItem("Tools/When Pigs Fly/Create Level 4")]
    public static void CreateLevel4()
    {
        Scene scene = EnsureFinalSceneOpen();

        GameObject controllerObj = GameObject.Find("Controller");
        if (controllerObj == null)
            throw new System.InvalidOperationException("Could not find 'Controller' in FinalScene.");

        Variables variables = controllerObj.GetComponent<Variables>();
        if (variables == null)
            throw new System.InvalidOperationException("'Controller' is missing the Variables component.");

        Transform level3 = controllerObj.transform.Find("Level3");
        if (level3 == null)
            throw new System.InvalidOperationException("Could not find 'Level3' under 'Controller'.");

        // Idempotent rebuild: remove any previously authored Level4 and helper ground tiles.
        Transform existingLevel4 = controllerObj.transform.Find("Level4");
        if (existingLevel4 != null)
            Object.DestroyImmediate(existingLevel4.gameObject);

        DestroyRootIfExists("Level4_Ground");
        DestroyRootIfExists("Level4_WinPad");

        // Clone Level3 to preserve tags, layers, active state, and any level-local visuals.
        GameObject level4Obj = Object.Instantiate(level3.gameObject, controllerObj.transform);
        level4Obj.name = "Level4";
        level4Obj.transform.position = level3.transform.position + new Vector3(LevelWidth, 0f, 0f);
        level4Obj.transform.SetSiblingIndex(level3.GetSiblingIndex() + 1);

        // Configure Level4 lvlSettings explicitly so it works both from Level3 and START_ON_LVL = 4.
        lvlSettings settings = level4Obj.GetComponent<lvlSettings>();
        if (settings == null)
            settings = level4Obj.AddComponent<lvlSettings>();
        settings.PIG_LAUNCH_DIST = 10f;
        settings.PIG_LAUNCH_HEIGHT = 10f;
        settings.PIG_LAUNCH_TIME = 1f;
        settings.CAT_LAUNCH_DIST = 20f;
        settings.CAT_LAUNCH_HEIGHT = 15f;

        // Ensure runtime containers exist and are empty at edit time.
        EnsureEmptyContainer(level4Obj.transform, "Pigs");
        EnsureEmptyContainer(level4Obj.transform, "Catapults");
        EnsureEmptyContainer(level4Obj.transform, "Rails");
        EnsureEmptyContainer(level4Obj.transform, "Carrots");
        EnsureEmptyContainer(level4Obj.transform, "Trees");

        // Rebuild Spawners with the exact 3-level hierarchy expected by Variables.LoadLvl & Spawn.Generate.
        Transform spawnersRoot = EnsureEmptyContainer(level4Obj.transform, "Spawners");
        Transform pigGroup = CreateChild(spawnersRoot, "Pig Spawners");
        Transform carrotGroup = CreateChild(spawnersRoot, "Carrot Spawners");
        Transform catapultGroup = CreateChild(spawnersRoot, "Catapult Spawners");
        Transform treeGroup = CreateChild(spawnersRoot, "Tree Spawners");

        // --- Zone 1: Entry Courtyard (x: 300..338, z: -14..+14) ---
        // Level 3 handoff enters around (302, 0, 0); Restart() spawns at (325, 0, 0).
        AddPig(pigGroup, "Pig Spawner (L4_1)", 316f, 5f);
        AddPig(pigGroup, "Pig Spawner (L4_2)", 316f, -5f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_1)", 320f, 2.5f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_2)", 320f, -2.5f);
        AddCatapult(catapultGroup, "Catapult Spawner (L4_Entry)", 332f, 0f,
            Spawn.Orientation.Horizontal, Spawn.Orientation.Vertical, 12f, 0f);

        // --- Zone 2: Central Switchyard Island (x: 342..364, z: -9..+9) ---
        AddPig(pigGroup, "Pig Spawner (L4_3)", 348f, 4f);
        AddPig(pigGroup, "Pig Spawner (L4_4)", 348f, -4f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_3)", 351f, 2.5f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_4)", 351f, -2.5f);
        AddCatapult(catapultGroup, "Catapult Spawner (L4_Switch)", 356f, 0f,
            Spawn.Orientation.Vertical, Spawn.Orientation.Horizontal, 8f, 0f);

        // --- Zone 3N: North Flanking Wing (x: 342..376, z: +12..+28) ---
        AddPig(pigGroup, "Pig Spawner (L4_5N)", 350f, 22f);
        AddPig(pigGroup, "Pig Spawner (L4_6N)", 360f, 24f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_5N)", 354f, 17f);
        AddCatapult(catapultGroup, "Catapult Spawner (L4_WingN)", 368f, 20f,
            Spawn.Orientation.Horizontal, Spawn.Orientation.Vertical, 10f, 0f);

        // --- Zone 3S: South Flanking Wing (x: 342..376, z: -28..-12) ---
        AddPig(pigGroup, "Pig Spawner (L4_5S)", 350f, -22f);
        AddPig(pigGroup, "Pig Spawner (L4_6S)", 360f, -24f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_5S)", 354f, -17f);
        AddCatapult(catapultGroup, "Catapult Spawner (L4_WingS)", 368f, -20f,
            Spawn.Orientation.Horizontal, Spawn.Orientation.Vertical, 10f, 0f);

        // --- Zone 4: Final Rampart (x: 380..396, z: -28..+28) -> Victory past x = 400 ---
        AddPig(pigGroup, "Pig Spawner (L4_7)", 385f, 6f);
        AddPig(pigGroup, "Pig Spawner (L4_8)", 385f, -6f);
        AddCarrot(carrotGroup, "Carrot Spawner (L4_6)", 387f, 0f);
        AddCatapult(catapultGroup, "Catapult Spawner (L4_Finale)", 392f, 0f,
            Spawn.Orientation.Horizontal, Spawn.Orientation.Vertical, 14f, 0f);

        // --- Tree Walls (spaced from WideTree collider diameter to prevent squeeze-through) ---
        float step = ComputeTreeStep();
        int treeIndex = 0;

        // Outer North & South perimeters (x: 300..398)
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(300f, 0f, 30f), new Vector3(398f, 0f, 30f), step);
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(300f, 0f, -30f), new Vector3(398f, 0f, -30f), step);

        // Zone 1 North & South funnel walls (keeps x = 300 open for Level 3 handoff at z in [-14, +14])
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(300f, 0f, 14f), new Vector3(340f, 0f, 14f), step);
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(300f, 0f, -14f), new Vector3(340f, 0f, -14f), step);

        // Stage 1 Barrier (x = 340, full span z: -30..+30)
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(340f, 0f, -28f), new Vector3(340f, 0f, 28f), step);

        // Zone 2 Enclosure (North/South walls at z = ±10, East wall at x = 366)
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(342f, 0f, 10f), new Vector3(376f, 0f, 10f), step);
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(342f, 0f, -10f), new Vector3(376f, 0f, -10f), step);
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(366f, 0f, -8f), new Vector3(366f, 0f, 8f), step);

        // Stage 3 Barrier (x = 378, separates wings from Final Rampart)
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(378f, 0f, -28f), new Vector3(378f, 0f, 28f), step);

        // Final Rampart Wall (x = 398, blocks walking across x = 400 win line)
        AddTreeLine(treeGroup, ref treeIndex, new Vector3(398f, 0f, -28f), new Vector3(398f, 0f, 28f), step);

        // Ensure walkable ground exists across Level 4 (300..400) and the win landing (400..420).
        EnsureGroundCoverage();

        // Update inspector value (Variables.Start() also recomputes MAX_LVL = transform.childCount - 2).
        variables.MAX_LVL = controllerObj.transform.childCount - 2;
        EditorUtility.SetDirty(variables);
        EditorUtility.SetDirty(level4Obj);

        var levelHud = Object.FindAnyObjectByType<Level>(FindObjectsInactive.Include);
        if (levelHud == null || levelHud.transform.childCount < 3)
            throw new System.InvalidOperationException("Existing level HUD was not found.");
        var previousHud = levelHud.transform.Find("Level4");
        if (previousHud == null)
        {
            var nextHud = Object.Instantiate(levelHud.transform.GetChild(2).gameObject, levelHud.transform);
            nextHud.name = "Level4";
            nextHud.SetActive(false);
            foreach (var graphic in nextHud.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphic.enabled = false;
            var label = new GameObject("Level 4 Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            label.transform.SetParent(nextHud.transform, false);
            var rect = (RectTransform)label.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "LEVEL 4";
            text.color = Color.white;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 56;
            text.raycastTarget = false;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log(
            $"[CreateLevel4] Authored Level4 at sibling index {level4Obj.transform.GetSiblingIndex()} " +
            $"(MAX_LVL={variables.MAX_LVL}). Spawners -> Pigs:{pigGroup.childCount}, " +
            $"Carrots:{carrotGroup.childCount}, Catapults:{catapultGroup.childCount}, Trees:{treeGroup.childCount}."
        );
    }

    private static Scene EnsureFinalSceneOpen()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.name == TargetSceneName)
            return active;

        string[] guids = AssetDatabase.FindAssets($"{TargetSceneName} t:Scene");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith($"/{TargetSceneName}.unity") || path == $"{TargetSceneName}.unity")
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        throw new System.InvalidOperationException($"Could not locate '{TargetSceneName}.unity' in the project.");
    }

    private static Transform EnsureEmptyContainer(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            for (int i = existing.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(existing.GetChild(i).gameObject);
            existing.gameObject.SetActive(true);
            return existing;
        }
        return CreateChild(parent, name);
    }

    private static Transform CreateChild(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        return go.transform;
    }

    private static void AddPig(Transform parent, string name, float x, float z)
    {
        Spawn sp = CreateSpawner(parent, name, x, z);
        sp.type = Spawn.SpawnType.Pig;
    }

    private static void AddCarrot(Transform parent, string name, float x, float z)
    {
        Spawn sp = CreateSpawner(parent, name, x, z);
        sp.type = Spawn.SpawnType.Carrot;
    }

    private static void AddCatapult(
        Transform parent, string name, float x, float z,
        Spawn.Orientation catDir, Spawn.Orientation railDir, float length, float strengthOffset)
    {
        Spawn sp = CreateSpawner(parent, name, x, z);
        sp.type = Spawn.SpawnType.Catapult;
        sp.catapultDirection = catDir;
        sp.railDirection = railDir;
        sp.Length = length;
        sp.strengthOffset = strengthOffset;
    }

    private static void AddTreeLine(Transform parent, ref int index, Vector3 start, Vector3 end, float step)
    {
        float dist = Vector3.Distance(start, end);
        int count = Mathf.Max(1, Mathf.CeilToInt(dist / step));
        for (int i = 0; i <= count; i++)
        {
            Vector3 pos = Vector3.Lerp(start, end, (float)i / count);
            Spawn sp = CreateSpawner(parent, $"Tree Spawner (L4_{index++})", pos.x, pos.z);
            sp.type = Spawn.SpawnType.Tree;
        }
    }

    private static Spawn CreateSpawner(Transform parent, string name, float x, float z)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, 0f, z);
        go.transform.rotation = Quaternion.identity;
        return go.AddComponent<Spawn>();
    }

    private static float ComputeTreeStep()
    {
        GameObject wideTree = Resources.Load<GameObject>("WideTree");
        if (wideTree != null)
        {
            SphereCollider sc = wideTree.GetComponent<SphereCollider>();
            if (sc != null)
            {
                float diameter = sc.radius * wideTree.transform.localScale.x * 2f;
                if (diameter > 0.5f)
                    return Mathf.Clamp(diameter * 0.9f, 1.8f, 4.5f);
            }
        }
        return 3.0f;
    }

    private static void EnsureGroundCoverage()
    {
        bool hasLevel4Ground = HasGroundAt(350f, 0f);
        bool hasWinGround = HasGroundAt(412f, 0f);
        if (hasLevel4Ground && hasWinGround)
            return;

        GameObject level3Ground = FindGroundObjectAt(250f, 0f);
        if (level3Ground == null)
            return;

        if (!hasLevel4Ground)
        {
            GameObject clone = Object.Instantiate(level3Ground, level3Ground.transform.parent);
            clone.name = "Level4_Ground";
            clone.transform.position = level3Ground.transform.position + new Vector3(LevelWidth, 0f, 0f);
        }

        if (!HasGroundAt(412f, 0f))
        {
            GameObject winClone = Object.Instantiate(level3Ground, level3Ground.transform.parent);
            winClone.name = "Level4_WinPad";
            winClone.transform.position = level3Ground.transform.position + new Vector3(LevelWidth * 2f, 0f, 0f);
        }
    }

    private static bool HasGroundAt(float x, float z)
    {
        return FindGroundObjectAt(x, z) != null;
    }

    private static GameObject FindGroundObjectAt(float x, float z)
    {
        foreach (Collider col in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (col.isTrigger || col.GetComponent<Spawn>() != null)
                continue;
            Bounds b = col.bounds;
            if (b.size.x >= 20f && b.size.z >= 20f &&
                x >= b.min.x && x <= b.max.x &&
                z >= b.min.z && z <= b.max.z)
            {
                return col.gameObject;
            }
        }
        return null;
    }

    private static void DestroyRootIfExists(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null)
            Object.DestroyImmediate(existing);
    }
}
