using UnityEngine;
using UnityEditor;
using System.Collections;

/// <summary>
/// GameSetupEditor.cs - Editor tools for quickly setting up 
/// the Outlets Rush game scene and testing.
/// 
/// Adds menu items under "Outlets Rush" in the top menu bar.
/// </summary>
public class GameSetupEditor : EditorWindow
{
    #region ─── MENU ITEMS ──────────────────────────────────────
    [MenuItem("Outlets Rush/Create Game Manager")]
    static void CreateGameManager()
    {
        if (GameManager.Instance != null)
        {
            Debug.Log("[Editor] GameManager already exists in scene.");
            Selection.activeGameObject = GameManager.Instance.gameObject;
            return;
        }

        GameObject go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
        Debug.Log("[Editor] GameManager created in scene.");
        Selection.activeGameObject = go;
    }

    [MenuItem("Outlets Rush/Create Basic Store Scene")]
    static void CreateBasicStore()
    {
        // Create floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "StoreFloor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(20f, 0.2f, 15f);
        floor.GetComponent<Renderer>().material.color = new Color(0.8f, 0.8f, 0.8f);

        // Create walls
        CreateWall("Wall_Left", new Vector3(-10f, 2f, 0f), new Vector3(0.2f, 4f, 15f));
        CreateWall("Wall_Right", new Vector3(10f, 2f, 0f), new Vector3(0.2f, 4f, 15f));
        CreateWall("Wall_Back", new Vector3(0f, 2f, -7.5f), new Vector3(20f, 4f, 0.2f));

        // Create player
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = Constants.TAG_PLAYER;
        player.transform.position = new Vector3(0f, 0.5f, -2f);
        player.AddComponent<PlayerController>();
        // Remove capsule collider and add proper 2D collider
        DestroyImmediate(player.GetComponent<Collider>());
        player.AddComponent<BoxCollider2D>();
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // Create storage room zone
        CreateInteractionZone("StorageRoom", new Vector3(-6f, 0f, 4f), new Vector3(3f, 0.2f, 2f), InteractionZone.ZoneType.StorageRoom);

        // Create shelf zones
        CreateInteractionZone("Shelf_1", new Vector3(-3f, 0f, -3f), new Vector3(2f, 0.2f, 1f), InteractionZone.ZoneType.Shelf);
        CreateInteractionZone("Shelf_2", new Vector3(0f, 0f, -3f), new Vector3(2f, 0.2f, 1f), InteractionZone.ZoneType.Shelf);
        CreateInteractionZone("Shelf_3", new Vector3(3f, 0f, -3f), new Vector3(2f, 0.2f, 1f), InteractionZone.ZoneType.Shelf);

        // Create cash counter
        CreateInteractionZone("CashCounter", new Vector3(0f, 0f, 4f), new Vector3(3f, 0.2f, 1.5f), InteractionZone.ZoneType.CashCounter);

        // Create exit zone
        CreateInteractionZone("ExitZone", new Vector3(8f, 0f, 5f), new Vector3(1f, 0.2f, 1f), InteractionZone.ZoneType.ExitZone);

        // Add camera
        if (Camera.main == null)
        {
            GameObject cameraObj = new GameObject("MainCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cameraObj.transform.position = new Vector3(0f, 2f, -10f);
            cameraObj.AddComponent<CameraController>();
            cameraObj.tag = "MainCamera";
        }

        Debug.Log("[Editor] Basic store scene created!");
    }

    [MenuItem("Outlets Rush/Create Product Data Asset")]
    static void CreateProductData()
    {
        ProductData asset = ScriptableObject.CreateInstance<ProductData>();
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Resources/ProductData.asset");
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;
        Debug.Log($"[Editor] Product Data asset created at: {path}");
    }

    [MenuItem("Outlets Rush/Debug/Add 10000 Coins")]
    static void DebugAddCoins()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddCoins(10000);
            Debug.Log("[Editor] Added 10,000 coins.");
        }
    }

    [MenuItem("Outlets Rush/Debug/Level Up")]
    static void DebugLevelUp()
    {
        if (GameManager.Instance?.LevelSystem != null)
        {
            GameManager.Instance.LevelSystem.AddXP(5000);
            Debug.Log("[Editor] Added 5000 XP.");
        }
    }

    [MenuItem("Outlets Rush/Debug/Add Gems")]
    static void DebugAddGems()
    {
        if (GameManager.Instance?.MoneyManager != null)
        {
            GameManager.Instance.MoneyManager.AddGems(100);
            Debug.Log("[Editor] Added 100 gems.");
        }
    }

    [MenuItem("Outlets Rush/Debug/Trigger Shoplifter")]
    static void DebugTriggerShoplifter()
    {
        ShoplifterEvent shoplifter = FindObjectOfType<ShoplifterEvent>();
        if (shoplifter != null)
        {
            shoplifter.TriggerEvent();
        }
    }

    [MenuItem("Outlets Rush/Debug/Spawn Customer")]
    static void DebugSpawnCustomer()
    {
        CustomerSpawner spawner = FindObjectOfType<CustomerSpawner>();
        if (spawner != null)
        {
            // Access via reflection or public method
            Debug.Log("[Editor] Use CustomerSpawner's internal methods.");
        }
    }
    #endregion

    #region ─── HELPERS ─────────────────────────────────────────
    static void CreateWall(string name, Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material.color = new Color(0.7f, 0.7f, 0.7f);
    }

    static GameObject CreateInteractionZone(string name, Vector3 position, Vector3 colliderSize, InteractionZone.ZoneType type)
    {
        GameObject zone = new GameObject(name);
        zone.transform.position = position;
        zone.tag = Constants.TAG_INTERACTION_ZONE;

        BoxCollider2D collider = zone.AddComponent<BoxCollider2D>();
        collider.size = colliderSize;
        collider.isTrigger = true;

        InteractionZone interaction = zone.AddComponent<InteractionZone>();

        // Add sprite renderer for visual floor marker
        SpriteRenderer sr = zone.AddComponent<SpriteRenderer>();
        sr.color = type switch
        {
            InteractionZone.ZoneType.StorageRoom => new Color(0f, 0f, 1f, 0.3f),
            InteractionZone.ZoneType.Shelf => new Color(0f, 1f, 0f, 0.3f),
            InteractionZone.ZoneType.CashCounter => new Color(1f, 1f, 0f, 0.3f),
            InteractionZone.ZoneType.ExitZone => new Color(1f, 0f, 0f, 0.3f),
            _ => new Color(1f, 1f, 1f, 0.3f)
        };
        sr.sortingOrder = -1;

        // Add shelf manager if shelf type
        if (type == InteractionZone.ZoneType.Shelf)
        {
            zone.AddComponent<ShelfManager>();
        }

        // Add cash counter if counter type
        if (type == InteractionZone.ZoneType.CashCounter)
        {
            zone.AddComponent<CashCounter>();
        }

        return zone;
    }
    #endregion

    #region ─── WINDOW ──────────────────────────────────────────
    [MenuItem("Outlets Rush/Game Setup Window")]
    static void ShowWindow()
    {
        GetWindow<GameSetupEditor>("Outlets Rush Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("Outlets Rush - Quick Setup", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("1. Create Game Manager"))
        {
            CreateGameManager();
        }

        if (GUILayout.Button("2. Create Basic Store"))
        {
            CreateBasicStore();
        }

        if (GUILayout.Button("3. Create Product Data"))
        {
            CreateProductData();
        }

        GUILayout.Space(20);
        GUILayout.Label("Debug Tools", EditorStyles.boldLabel);

        if (GUILayout.Button("Add 10,000 Coins"))
        {
            DebugAddCoins();
        }

        if (GUILayout.Button("Level Up (+5000 XP)"))
        {
            DebugLevelUp();
        }

        if (GUILayout.Button("Add 100 Gems"))
        {
            DebugAddGems();
        }

        if (GUILayout.Button("Trigger Shoplifter"))
        {
            DebugTriggerShoplifter();
        }

        GUILayout.Space(20);
        GUILayout.Label("Save Operations", EditorStyles.boldLabel);

        if (GUILayout.Button("Save Game"))
        {
            if (GameManager.Instance?.SaveManager != null)
                GameManager.Instance.SaveManager.SaveGame();
        }

        if (GUILayout.Button("Load Game"))
        {
            if (GameManager.Instance?.SaveManager != null)
                GameManager.Instance.SaveManager.LoadGame();
        }

        if (GUILayout.Button("Delete Save"))
        {
            if (GameManager.Instance?.SaveManager != null)
                GameManager.Instance.SaveManager.DeleteSave();
        }
    }
    #endregion
}
