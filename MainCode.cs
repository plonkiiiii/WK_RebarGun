using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using WKRebarGun.Scripts;
using WKRebarGun.Scripts.Mods;

namespace WKRebarGun
{
    public static class Plugin
    {
        public const string name = "Rebar Gun", guid = "plonk.wk.rebargun", version = "0.0.0";
    }

    [BepInPlugin(Plugin.guid, Plugin.name, Plugin.version)]
    public class PluginClass : BaseUnityPlugin
    {
        public void Awake()
        {
            MainCode.config = Config;
            GameObject mc = new GameObject(typeof(MainCode).FullName);
            DontDestroyOnLoad(mc);
            mc.hideFlags = HideFlags.HideAndDontSave;
            mc.AddComponent<MainCode>();

            Harmony harmony = new(Plugin.guid);
            harmony.PatchAll();
        }
    }

    public class MainCode : MonoBehaviour
    {
        public static MainCode instance;

        public static ConfigFile config;

        public static Transform prefabHolder;

        public static Dictionary<string, GameObject> customPrefabs = new();
        public static Dictionary<string, Trinket> customTrinkets = new(), customBindings = new();
        public static Dictionary<string, Item> customItems = new();
        public static Dictionary<string, Perk> customPerks = new();
        public static List<Item_Object> customArtifacts = new();
        public static List<ENV_ArtifactDevice.Artifact> artifactAssets = new();
        public static Dictionary<string, FacilityUpgrade> customUpgrades = new();
        public static Dictionary<string, string> motherQuotes = new()
        {
            {"eveD.RebarGunMod.RebarGun", "A killing machine. Once used on me.." },
            {"eveD.RebarGunMod.RebarAmmo", "Much explosive force in these." },
        };

        public static Dictionary<string, ConfigEntry<bool>> configs = new()
        {
            { "AllowCustomTiles", null },
            { "AllowCustomItems", null },
            { "AllowCustomPerks", null },
        };

        public Dictionary<string, string> configDescriptions = new()
        {
            { "AllowCustomTiles", "Whether or not to load custom tiles" },
            { "AllowCustomItems", "Whether or not to spawn custom items" },
            { "AllowCustomPerks", "Whether or not to add custom perks and custom perk combos (eg F-Implant + P-Awakening = Judgement)" },
        };

        public static Dictionary<string, M_Level> customLevels = new();

        public class Command
        {
            public string name;
            public Action<string[]> action;
            public bool cheat = true;
            public Command(string name, Action<string[]> action, bool cheat = true)
            {
                this.name = name;
                this.action = action;
                this.cheat = cheat;
            }
        }

        public static List<Command> commands = new();

        public static bool HasUpgrade(string upg, string fac = "GLOBAL")
        {
            return customUpgrades[upg].IsOwned(fac);
        }

        public static ENT_Player player
        {
            get
            {
                return ENT_Player.GetPlayer();
            }
        }

        public static AssetBundle bundle;

        public static T FetchFromBundle<T>(string path) where T : UnityEngine.Object
        {
            return bundle.LoadAsset<T>("Assets/formods/rebargun/" + path);
        }

        public void FixAudios(GameObject obj)
        {
            foreach (AudioSource src in obj.GetComponentsInChildren<AudioSource>())
            {
                
            }
        }

        public void Awake()
        {
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoad;
            bundle = AssetBundle.LoadFromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("WKRebarGun.Bundle.rebargun"));

            for (int i = 0; i < configs.Count; i++)
            {
                string key = configs.Keys.ToList()[i];
                if (configs[key] == null)
                {
                    configs[key] = config.Bind("", key, true, new ConfigDescription(configDescriptions[key]));
                }
            }

            SceneManager.sceneUnloaded += (_) => { ReloadConfigs(); config.Save(); };
            config.SettingChanged += (_, _) => 
            {
                ReloadConfigs(); 
                config.Save();
                if (SceneManager.GetActiveScene().name != "Main-Menu")
                {
                    SceneManager.LoadScene("Main-Menu");
                }
            };
        }

        static void OnApplicationQuit() => config.Save();

        public static class ICantBeFuckedToProperlySetUpUnityEvents
        {
            public static UT_ObjectSpawner spawner;
            public static void SpawnRebarGun()
            {
                spawner.Spawn(MainCode.customPrefabs["Item_rebargun"]);
            }
            public static void SpawnRebarGunAmmo()
            {
               spawner.Spawn(MainCode.customPrefabs["Item_rebargun_ammo"]);
            }

            public static void SpawnBugbait()
            {
                spawner.Spawn(MainCode.customPrefabs["Item_Artifact_Bugbait"]);
            }
        }
        public static void MakeBright(GameObject obj)
        {
            Renderer[] rends = obj.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                List<Material> mats = new();
                Material mat = null;
                foreach (Material m in rends[i].sharedMaterials)
                {
                    mats.Add(Instantiate(m));
                }
                mat = rends[i].sharedMaterial;
                foreach (Material m in mats)
                {
                    m.SetFloat("_Bright", 1f);
                }
                mat.SetFloat("_Bright", 1f);
                rends[i].sharedMaterial = mat;
                rends[i].sharedMaterials = mats.ToArray();
                rends[i].material = mat;
                rends[i].materials = mats.ToArray();
            }
        }

        public static bool FindByName<T>(List<T> list, string name, out T result) where T : UnityEngine.Object
        {
            result = list.Find(x => x.name == name);
            return result != null;
        }

        public static bool setup = false;

        public static void DisableScore()
        {
            CL_Leaderboard.WK_Leaderboard_Core.disableLeaderboards = true;
        }
        public static void EnableScore()
        {
            CL_Leaderboard.WK_Leaderboard_Core.disableLeaderboards = false;
        }

        public void SetupPrefabs()
        {
            if (setup) return;
            setup = true;
            GameObject obj = new GameObject("DO NOT ENABLE - WK_RebarGun Prefab Holder");
            obj.SetActive(false);
            obj.transform.parent = this.transform;
            prefabHolder = obj.transform;

            CL_AssetManager.WKDatabaseHolder database = new();
            WKAssetDatabase databasedb = new();
            database.database = databasedb;

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //items
            ///////////////////////////////////////////////////////////////////////////////////////////////

            GameObject flaregun = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Flaregun"), Vector3.zero, Quaternion.identity, prefabHolder).gameObject;

            flaregun.AddComponent<WKRebarGun_RebarGunWorldItemIdentifier>();

            GameObject flaregunHand = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Flaregun").itemData.handItemAsset, Vector3.zero, Quaternion.identity, prefabHolder).gameObject;
            flaregunHand.AddComponent<WKRebarGun_Modifier>();

            GameObject flaregun_ammo = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Flaregun_Ammo"), Vector3.zero, Quaternion.identity, prefabHolder).gameObject;

            GameObject flaregun_ammo_hand = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Flaregun_Ammo").itemData.handItemAsset, Vector3.zero, Quaternion.identity, prefabHolder).gameObject;

            Item newItem = new();
            newItem.handItemAsset = flaregunHand.GetComponent<HandItem>();
            newItem.itemAsset = flaregun.GetComponent<Item_Object>();
            newItem.prefabName = "Item_rebargun";
            newItem.itemName = "rebargun";
            newItem.itemTag = "rebargun";
            newItem.itemTags = new List<string>()
            {
                "rebargun", "eveD.RebarGunMod.RebarGun", "weapon", "gun", "tier3", "eveD.RebarGun.Item"
            };
            newItem.unlockType = Item.UnlockType.progression;
            newItem.worth = 7;
            newItem.upDirection = new Vector3(1, 0, 0);
            newItem.unlockSprite = FetchFromBundle<Sprite>("Sprites/prog_rebgun.png");
            newItem.SetFirstDataStringsofType("ammo", "6");
            newItem.dataModules = new();
            newItem.dataModuleSaves = new();
            newItem.executionModules = new();
            newItem.data ??= new();

            Item newItem1 = new();
            newItem1.handItemAsset = flaregun_ammo_hand.GetComponent<HandItem>();
            newItem1.itemAsset = flaregun_ammo.GetComponent<Item_Object>();
            newItem1.prefabName = "Item_rebargun_ammo";
            newItem1.itemName = "rebargun ammo";
            newItem1.itemTag = "rebarammo";
            newItem1.itemTags = new List<string>()
            {
                "rebarammo", "eveD.RebarGunMod.RebarAmmo", "ammo", "tier1", "eveD.RebarGun.Item"
            };
            newItem1.unlockType = Item.UnlockType.progression;
            newItem1.worth = 2;
            newItem1.unlockSprite = FetchFromBundle<Sprite>("Sprites/prog_rebammo.png");
            newItem1.dataModules = new();
            newItem1.dataModuleSaves = new();
            newItem1.executionModules = new();
            newItem1.data ??= new();

            newItem.progressionUnlockID = "vendor_item_flares";
            newItem1.progressionUnlockID = "vendor_item_flares";

            flaregun.GetComponent<Item_Object>().itemData = newItem;
            flaregunHand.GetComponent<HandItem>().item = newItem;

            flaregun_ammo.GetComponent<Item_Object>().itemData = newItem1;
            flaregun_ammo_hand.GetComponent<HandItem>().item = newItem1;

            flaregunHand.GetComponent<HandItem_Shoot>().ammoTag = "rebarammo";
            flaregunHand.GetComponent<HandItem_Shoot>().maxAmmo = 6;

            ParticleSystem system = flaregunHand.transform.Find("Root_Placement/Item_Hands_Flaregun/Effect_Eject").GetComponent<ParticleSystem>();
            ParticleSystem.Burst burst = new();
            burst.count = 6;
            system.emission.SetBurst(0, burst);

            flaregun.name = "Item_rebargun";
            flaregunHand.name = "Item_rebargun_hand";
            flaregun_ammo.name = "Item_rebargun_ammo";
            flaregun_ammo_hand.name = "Item_rebargun_ammo_hand";

            Transform gunSprite = flaregunHand.transform.Find("Root_Placement/Item_Hands_Flaregun");

            GameObject newGunSprite = Instantiate(gunSprite.gameObject, gunSprite.transform.position, gunSprite.transform.rotation, gunSprite.transform.parent);

            foreach (Transform t in newGunSprite.transform) Destroy(t.gameObject);

            RebarGunSpriteController cont = newGunSprite.AddComponent<RebarGunSpriteController>();

            cont.spriteRef = gunSprite.GetComponent<SpriteRenderer>();
            cont.sprite = newGunSprite.GetComponent<SpriteRenderer>();

            newGunSprite.transform.localPosition = new Vector3(0.3741f, 0.2759f, 0f);
            newGunSprite.transform.localEulerAngles = new Vector3(0, 0, 5.2724f);
            newGunSprite.transform.localScale = Vector3.one * 0.85f;

            GameObject newFirePart = Instantiate(FetchFromBundle<GameObject>("Prefabs/Muzzle.prefab"), cont.transform);

            cont.bulletPart = FetchFromBundle<GameObject>("Prefabs/Particle-Shoot.prefab");
            cont.hitPart = FetchFromBundle<GameObject>("Prefabs/Particle-Hit.prefab");
            cont.firePart = newFirePart.GetComponent<ParticleSystem>();
            cont.firePart2 = flaregunHand.transform.Find("Root_Placement/Item_Hands_Flaregun/Effect_Smoke").GetComponent<ParticleSystem>();

            newFirePart.transform.localPosition = new Vector3(0.427f, 0.654f, 0.4908f);
            newFirePart.transform.localEulerAngles = new Vector3(0, 15, 0);

            GameObject oldProj = ((HandItem_Shoot)(CL_AssetManager.GetItemObjectPrefab("Item_Handgun").itemData.handItemAsset)).projectile;

            GameObject newProj = Instantiate(oldProj, prefabHolder);

            newProj.GetComponent<Projectile>().damage = 10f;
            newProj.GetComponent<Projectile>().hitForceMultiplier *= 0.05f;

            flaregunHand.GetComponent<HandItem_Shoot>().projectile = newProj;

            flaregunHand.transform.Find("Root_Placement/Item_Hands_Flaregun/Effect_Eject").GetComponent<ParticleSystemRenderer>().material = FetchFromBundle<Material>("Sprites/FlaregunAmmoSpin.mat");

            flaregunHand.GetComponent<UT_AudioClipHandler>().groups[0].audioSets[0].clips[0] = FetchFromBundle<AudioClip>("Sounds/wrevfire.ogg");
            flaregunHand.GetComponent<UT_AudioClipHandler>().groups[0].audioSets[1].clips[0] = FetchFromBundle<AudioClip>("Sounds/wrevload.ogg");

            flaregun.GetComponent<MeshRenderer>().enabled = false;
            Transform iceGunModel = CL_AssetManager.GetItemObjectPrefab("Item_Cryogun").transform.Find("Artifact_item_Icegun");
            GameObject flaregunModel = Instantiate(FetchFromBundle<GameObject>("Prefabs/Item_Flaregun.prefab"), iceGunModel.transform.localPosition, iceGunModel.transform.localRotation, flaregun.transform);
            flaregunModel.GetComponent<MeshRenderer>().sharedMaterial = flaregun.GetComponent<MeshRenderer>().sharedMaterial;
            flaregunModel.GetComponent<MeshRenderer>().sharedMaterials = flaregun.GetComponent<MeshRenderer>().sharedMaterials;
            flaregunModel.GetComponent<MeshRenderer>().material = flaregun.GetComponent<MeshRenderer>().material;
            flaregunModel.GetComponent<MeshRenderer>().materials = flaregun.GetComponent<MeshRenderer>().materials;
            flaregun_ammo.transform.GetComponent<MeshRenderer>().materials[0].SetTexture("_MainTex", FetchFromBundle<Texture>("Materials/bunkersheet_01_0.png"));

            Transform flareAmmoHandsSprite = flaregun_ammo_hand.transform.Find("Root_Placement/Item_Hands_FlaregunAmmo");
            flareAmmoHandsSprite.GetComponent<SpriteRenderer>().sprite = FetchFromBundle<Sprite>("Sprites/Item_Hands_Flaregun_Ammo_1.asset");
            flareAmmoHandsSprite.localPosition = new Vector3(-0.1768f, 0.241f, 0f);
            flareAmmoHandsSprite.localEulerAngles = new Vector3(0, 0, 340.2151f);
            flareAmmoHandsSprite.localScale = Vector3.one * 1.2f;

            if (FindByName<GameObject>(CL_AssetManager.baseDatabase.entityPrefabs, "Denizen_Android_Light", out GameObject android))
            {
                if (android.transform.Find("UT_DeathDropAmmoTable"))
                {
                    if (android.transform.Find("UT_DeathDropAmmoTable").TryGetComponent<UT_SPT_Spawner>(out UT_SPT_Spawner spawner))
                    {
                        SpawnTable.SpawnTableAsset asset = spawner.spawnTable.spawnList[0].Copy();
                        SpawnTable.SpawnSettings settings = asset.spawnSettings.Copy();
                        settings.flagWhitelist = new() { "eveD.RebarGun.AllowCustomItems" };
                        settings.chanceMultiplier = 0.5f;
                        asset.spawnSettings = settings;
                        asset.prefabs = new() { flaregun_ammo };
                        asset.name = "357";
                        spawner.spawnTable.spawnList.Add(asset);
                    }
                }
            }

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //trinkets
            ///////////////////////////////////////////////////////////////////////////////////////////////

            Perk roachPerk = new();

            roachPerk.icon = FetchFromBundle<Sprite>("Sprites/Perk_Icon_Trinket_Roach.png");
            roachPerk.id = "Perk_Trinket_Woolly";
            roachPerk.perkType = Perk.PerkType.trinket;
            roachPerk.spawnPool = Perk.PerkPool.never;

            Trinket roachTrink = new();

            roachTrink.name = "Trinket_Woolly";

            roachTrink.title = "Woolly Hopper";
            roachTrink.description = "A domesticated woolly roach. All benefits from items eaten by it are transferred onto you.";
            roachTrink.flavorText = "Take care of her.";

            roachPerk.title = roachTrink.title;
            roachPerk.description = roachTrink.description;
            roachPerk.flavorText = roachTrink.flavorText;

            Item_Object roachObj = Instantiate(CL_AssetManager.GetItemObjectPrefab("Denizen_Roach_Woolly").gameObject, prefabHolder).GetComponent<Item_Object>();
            HandItem hRoach = Instantiate(roachObj.itemData.handItemAsset.gameObject, prefabHolder).GetComponent<HandItem>();

            Item roachItem = new();
            roachItem.inventoryScale = 0.75f;
            roachItem.handItemAsset = hRoach;
            roachItem.itemAsset = roachObj;
            roachItem.interactType = Item.InteractType.roach;
            roachItem.itemTags = new() { "roach", "denizen", "woolly", "fuzzy", "trinket" };
            roachItem.itemTag = "trinket";
            roachItem.pickupSounds = roachObj.itemData.pickupSounds;
            roachItem.pocketable = true;
            roachItem.pouchable = false;
            roachItem.prefabName = "Trinket_Woolly";
            roachItem.upDirection = new(0, 1f, 0);
            roachItem.worth = 0;
            roachObj.GetComponent<ObjectTagger>().tags.AddRange(new List<string>() { "trinket", "Trinket" });
            ItemExecutionModule_Denizen_Eater oldMod = roachObj.itemData.executionModules[0] as ItemExecutionModule_Denizen_Eater;
            ItemExecutionModule_Denizen_Eater_RG roachMod = new();
            roachMod.active = oldMod.active;
            roachMod.speed = oldMod.speed;
            roachMod.wanderAmount = oldMod.wanderAmount;
            roachMod.wanderRate = oldMod.wanderRate;
            roachMod.wanderTarget = oldMod.wanderTarget;
            roachMod.eatRate = oldMod.eatRate;
            roachMod.foodTags = oldMod.foodTags;
            roachMod.eatTimer = oldMod.eatTimer;
            roachMod.eatSounds = oldMod.eatSounds;
            roachMod.barkSounds = oldMod.barkSounds;
            roachMod.happySounds = oldMod.happySounds;
            roachMod.hungerSounds = oldMod.hungerSounds;
            roachMod.injectedSounds = oldMod.injectedSounds;
            roachMod.playChance = oldMod.playChance;
            roachMod.foodEatStat = oldMod.foodEatStat; 
            roachMod.barkRate = oldMod.barkRate;
            roachMod.explosivePrefab = oldMod.explosivePrefab;
            roachMod.domesticationHungerTimer = 60f;
            roachMod.foodThreshold = 0.25f;
            roachMod.sleepLength = 30f;
            roachItem.executionModules = new() { roachMod };
            roachItem.data ??= new() { "15\n", "hunger:0" };
            roachItem.dataModules ??= new();
            roachItem.dataModuleSaves ??= new();
            ((HandItem_Shoot)hRoach).active = false;
            roachItem.itemName = "Trinket_Woolly";

            roachObj.name = "Denizen_Trinket_Woolly";
            hRoach.name = "Item_Hands_Trinket_Woolly";

            roachObj.itemData = roachItem;
            hRoach.item = roachItem;

            roachTrink.itemsToGrant = new() 
            { 
                roachObj, 
                CL_AssetManager.GetItemObjectPrefab("Item_Food_Fruit"), 
                CL_AssetManager.GetItemObjectPrefab("Item_Food_Fruit")
            };

            ItemExecutionModule_PerkAdder padder = new();
            padder.GetPerks = new() { roachPerk };
            padder.onEnterInventory = true;

            roachItem.executionModules.Add(padder);

            roachTrink.icon = FetchFromBundle<Sprite>("Sprites/Perk_Icon_Trinket_Roach.png");
            roachTrink.lockIcon = FetchFromBundle<Sprite>("Sprites/Perk_Icon_Trinket_Roach_Locked.png");

            roachTrink.perksToGrant = new();
            roachTrink.pouchesToGrant = new();
            roachTrink.scoreMultiplierBonus = -0.1f;
            roachTrink.settingBlacklist = new();

            foreach (SkinnedMeshRenderer rend in roachObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material m = Instantiate(rend.sharedMaterial);
                m.color = new(1, 0.6f, 1, 1);
                rend.sharedMaterial = m;
                rend.material = m;
            }

            RoachSpriteArrays rsa = hRoach.GetComponentInChildren<RoachSpriteArrays>(true);

            Material m2 = Instantiate(rsa.roachMaterial);
            m2.color = new(1, 0.6f, 1, 1);
            rsa.roachMaterial = m2;

            GameObject pitonMesh = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Piton").transform.Find("Item_Piton_Mesh_Root/Item_Piton_Mesh_Enthusiast").gameObject, prefabHolder);

            pitonMesh.transform.parent = roachObj.transform.Find("DEN_Roach_Woolly/DEN_Roach_Woolly_Armature/root/body.root/body.001");
            pitonMesh.transform.localPosition = new(0.0825f, -0.0353f, -0.1571f);
            pitonMesh.transform.localEulerAngles = new(29.1448f, 144.0545f, 180f);
            pitonMesh.GetComponent<MeshRenderer>().sharedMaterials = new[] { pitonMesh.GetComponent<MeshRenderer>().sharedMaterials[0] };
            pitonMesh.GetComponent<MeshRenderer>().materials = new[] { pitonMesh.GetComponent<MeshRenderer>().materials[0] };
            pitonMesh.SetActive(true);

            DEN_Hopper_Thief thief = roachObj.GetComponent<DEN_Hopper_Thief>();

            ((DenizenAttackModule_Basic)thief.attackModule).attacks[0].useHitBuff = false;

            customItems.Add("Trinket_Woolly", roachItem);
            customTrinkets.Add("Trinket_Woolly", roachTrink);
            customPrefabs.Add("Denizen_Trinket_Woolly", roachObj.gameObject);

            Perk sins = Instantiate(CL_AssetManager.GetPerkAsset("Perk_Item_Heavy"));

            sins.buff.buffs = new() { sins.buff.buffs[0], sins.buff.buffs[2] };
            sins.buff.buffs[1].amount = 1;
            sins.buff.buffs[1].maxAmount = 1;

            sins.title = "Guilt";
            sins.description = "You feel as though you could've done something differently." +
                "\r\n(-) 10% Higher gravity" +
                "\r\n(-) -1 Move speed";

            sins.name = "Perk_Sins";

            customPerks.Add("Perk_Sins", sins);
            customPerks.Add("Perk_Trinket_Woolly", roachPerk);

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //bindigs
            ///////////////////////////////////////////////////////////////////////////////////////////////

            Perk binding2 = new();
            Trinket bindTrink2 = Instantiate(CL_AssetManager.GetTrinketAsset("Binding_HighGravity"));
            bindTrink2.itemsToGrant = new();
            bindTrink2.perksToGrant = new() { binding2 };
            bindTrink2.description = "Your hand has mutated into a weaker Barnacle Hook.";
            bindTrink2.flavorText = "Eeyikes!";
            bindTrink2.name = "Mutation";
            bindTrink2.title = "Mutation";
            bindTrink2.icon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG.png");
            bindTrink2.lockIcon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG_Outline.png");
            bindTrink2.scoreMultiplierBonus = 0.5f;
            binding2.useBuff = false;
            binding2.canStack = false;
            binding2.icon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG.png");
            binding2.description = bindTrink2.description;
            binding2.flavorText = bindTrink2.flavorText;
            binding2.name = bindTrink2.name;
            binding2.title = bindTrink2.title;
            binding2.perkType = Perk.PerkType.binding;
            binding2.id = "bind_grapple";
            binding2.tags = new() { "binding" };
            binding2.spawnPool = Perk.PerkPool.never;

            Perk binding3 = new();
            Trinket bindTrink3 = Instantiate(CL_AssetManager.GetTrinketAsset("Binding_HighGravity"));
            bindTrink3.itemsToGrant = new();
            bindTrink3.perksToGrant = new() { binding3 };
            bindTrink3.description = "Automated security systems have been mistakenly deployed across the facility.";
            bindTrink3.flavorText = "We are sorry for the inconvenience. Compensation awaits in your designated living quarters.";
            bindTrink3.name = "Android Hell";
            bindTrink3.title = "Android Hell";
            bindTrink3.icon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG 1.png");
            bindTrink3.lockIcon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG_Outline 1.png");
            bindTrink3.scoreMultiplierBonus = 0.3f;
            binding3.useBuff = false;
            binding3.canStack = false;
            binding3.icon = FetchFromBundle<Sprite>("Sprites/Binding_Icon_BG 1.png");
            binding3.description = bindTrink3.description;
            binding3.flavorText = bindTrink3.flavorText;
            binding3.name = bindTrink3.name;
            binding3.title = bindTrink3.title;
            binding3.perkType = Perk.PerkType.binding;
            binding3.id = "bind_androids";
            binding3.tags = new() { "binding" };
            binding3.spawnPool = Perk.PerkPool.never;

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //major artifacts
            ///////////////////////////////////////////////////////////////////////////////////////////////

            Item_Object glove = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Artifact_EVAGlove"), prefabHolder);
            HandItem gloveHand2 = Instantiate(CL_AssetManager.GetItemObjectPrefab("Denizen_SlugGrub").itemData.handItemAsset, prefabHolder);

            HandItem gloveHand = gloveHand2.gameObject.AddComponent<HandItem_BugBait>();
            Destroy(gloveHand2);

            Item mart1 = new();
            mart1.handItemAsset = gloveHand;
            mart1.itemAsset = glove;
            mart1.unlockType = Item.UnlockType.none;
            mart1.worth = 10;
            mart1.upDirection = new Vector3(1, 0, 0);
            mart1.dataModules = new();
            mart1.dataModuleSaves = new();
            mart1.executionModules = new();
            mart1.itemName = "Item_Artifact_Bugbait";
            mart1.prefabName = "Item_Artifact_Bugbait";
            mart1.itemTag = "";
            mart1.itemTags = new List<string>()
            {
                "artifact", "artifact_greater", "peripheral", "lambda", "savewithdisk", "contraband", "bugbait", "eveD.RebarGun.Item"
            };
            mart1.data ??= new();

            glove.gameObject.name = "Item_Artifact_Bugbait";
            gloveHand.gameObject.name = "Item_Hands_Artifact_Bugbait";

            glove.itemData = mart1;
            gloveHand.item = mart1;

            glove.GetComponent<MeshRenderer>().enabled = false;
            GameObject eye = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_BlinkEye_Marionette").gameObject, glove.transform);
            eye.transform.localPosition = new(0, 0, -0.045f);
            eye.transform.localEulerAngles = new();
            eye.transform.localScale = Vector3.one * 1.5f;
            eye.AddComponent<LambdaItem>().mrend = eye.GetComponent<MeshRenderer>();
            Destroy(eye.GetComponent<CL_Prop>());
            Destroy(eye.GetComponent<Item_Object>());
            Destroy(eye.GetComponent<ObjectTagger>());
            Destroy(eye.GetComponent<Rigidbody>());
            Destroy(eye.GetComponent<BoxCollider>());

            eye = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_BlinkEye_Marionette").gameObject, glove.transform);
            eye.transform.localPosition = new(0, 0, 0.045f);
            eye.transform.localRotation = Quaternion.Euler(new(0, 180, 180));
            eye.transform.localScale = Vector3.one * 1.5f;
            eye.AddComponent<LambdaItem>().mrend = eye.GetComponent<MeshRenderer>();
            Destroy(eye.GetComponent<CL_Prop>());
            Destroy(eye.GetComponent<Item_Object>());
            Destroy(eye.GetComponent<ObjectTagger>());
            Destroy(eye.GetComponent<Rigidbody>());
            Destroy(eye.GetComponent<BoxCollider>());

            gloveHand.item.SetFirstDataStringsofType("mothStam", 20f.ToString());
            ItemExecutionModule_RechargeAmount exmod = new();
            exmod.item = gloveHand.item;
            gloveHand.item.executionModules.Add(exmod);
            exmod.maxCharge = 20f;
            exmod.chargeWhenInHand = false;
            exmod.chargeStringName = "mothStam";
            exmod.rechargeRate = 0.75f;

            SpawnTable.SpawnSettings art1Settings = new();
            art1Settings.ascentMax = 1f;
            art1Settings.ascentMin = 0f;
            art1Settings.ascentSpawnModifier = UnityEngine.AnimationCurve.Constant(0f, 1f, 1f);
            art1Settings.chanceMultiplier = 1f;
            art1Settings.checkStatList = false;
            art1Settings.difficultyMax = 1f;
            art1Settings.difficultyMin = 0f;
            art1Settings.difficultySpawnModifier = UnityEngine.AnimationCurve.Constant(0f, 1f, 1f);
            art1Settings.flagBlacklist = new();
            art1Settings.flagUsesUnlockAll = false;
            art1Settings.flagWhitelist = new();
            art1Settings.forceIfUnlockAll = false;
            art1Settings.hardModeMin = 0;
            art1Settings.hardModeMult = 1;
            art1Settings.hardModeOnly = false;
            art1Settings.sessionStat = "";
            art1Settings.sessionStatMax = 1;
            art1Settings.sessionStatMin = 0;
            art1Settings.sessionStatModifier = UnityEngine.AnimationCurve.Constant(0f, 1f, 1f);
            art1Settings.settingModules = new();
            art1Settings.spawnChance = 1f;
            art1Settings.statCheckers = new();
            art1Settings.unlockName = "";
            art1Settings.useAscent = false;
            art1Settings.useDifficulty = false;
            art1Settings.useFlags = false;
            art1Settings.useHardMode = false;
            art1Settings.useProgressionUnlock = false;
            art1Settings.useStats = false;
            art1Settings.useXP = false;
            art1Settings.xpMax = 1;
            art1Settings.xpMin = 0;
            art1Settings.xpSpawnModifier = UnityEngine.AnimationCurve.Constant(0f, 1f, 1f);
            ENV_ArtifactDevice.Artifact artifact1 = new();
            artifact1.artifact = glove;
            artifact1.table = art1Settings;

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //levels
            ///////////////////////////////////////////////////////////////////////////////////////////////

            M_Level coreProd1Level = FetchFromBundle<GameObject>("Levels/m6_core_prodalt.prefab").GetComponent<M_Level>();

            customLevels.Add(coreProd1Level.levelName, coreProd1Level);

            M_Level.LevelAssetHolder coreProd1 = M_Level.LevelAssetHolder.GetNewHolderFromLevel(coreProd1Level);
            coreProd1.levelAssetReference = new("");
            coreProd1.spawnSettings = new();

            coreProd1.spawnSettings.flagWhitelist = new() { "eveD.RebarGun.AllowCustomTiles" };
            coreProd1.spawnSettings.useFlags = true;

            databasedb.levelAssets = new()
            {
                coreProd1
            };

            foreach (ReplaceWithPrefab rwp in coreProd1.level.GetComponentsInChildren<ReplaceWithPrefab>(true))
            {
                if (rwp.name == "DEN_Pseudopod_Active")
                {
                    GameObject pseudopod = null;
                    rwp.Replace(out pseudopod);
                    if (pseudopod != null)
                    {
                        if (pseudopod.TryGetComponent<FX_MetaballSystem>(out FX_MetaballSystem ballsdevice))
                        {
                            ballsdevice.cellsPerMeter = 0.25f;
                            ballsdevice.dimensions = new(64, 64, 32);
                        }
                    }
                }
            }

            if (FindByName<M_Subregion>(CL_AssetManager.baseDatabase.subRegionAssets, "Subregion_Core_MassProduction", out M_Subregion region))
            {
                foreach (M_Subregion.LevelGroup levelGroup in region.levelGroups)
                {
                    if (levelGroup.name == "Big")
                    {
                        levelGroup.levelReferences.Add(coreProd1);
                        break;
                    }
                }
            }

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //perks
            ///////////////////////////////////////////////////////////////////////////////////////////////

            Perk gunCarryPerk = new();
            gunCarryPerk.canStack = false;
            gunCarryPerk.competitive = false;
            gunCarryPerk.cost = 10;
            gunCarryPerk.perkType = Perk.PerkType.standard;
            gunCarryPerk.spawnPool = Perk.PerkPool.standard;
            gunCarryPerk.title = "Gorilla Arms";
            gunCarryPerk.flavorText = "";
            gunCarryPerk.description = "(+)Increases Encumberance Capacity by 3 Items\r\n(+)Heavy items, such as Machine Guns, no longer weight you down.\r\n(+)Machine Guns are 70% lighter.";
            gunCarryPerk.buff = new();
            gunCarryPerk.buff.buffTime = 1f;
            gunCarryPerk.buff.loseRate = 0;
            gunCarryPerk.buff.loseOverTime = false;
            gunCarryPerk.buff.loseRateEffectedByPerks = false;
            gunCarryPerk.buff.buffs = new() { new() };
            gunCarryPerk.buff.buffs[0].amount = 0.25f;
            gunCarryPerk.buff.buffs[0].maxAmount = 3;
            gunCarryPerk.buff.buffs[0].id = "addCapacity";

            gunCarryPerk.useBuff = true;
            gunCarryPerk.useBaseBuff = false;
            gunCarryPerk.perkWhitelist = new();
            gunCarryPerk.id = "perk_gorilla";
            gunCarryPerk.name = "Perk_T1_GorillaArms";
            gunCarryPerk.spawnSettings = new();
            gunCarryPerk.spawnSettings.spawnChance = 1f;
            gunCarryPerk.spawnSettings.statCheckers = new();
            gunCarryPerk.spawnSettings.flagWhitelist = new() { "eveD.RebarGun.AllowCustomPerks" };
            gunCarryPerk.perkCard = FetchFromBundle<Sprite>("Sprites/PerkCard_GorillaArms.png");
            gunCarryPerk.perkFrame = FetchFromBundle<Sprite>("Sprites/PerkCard_Frame_Basic.png");
            gunCarryPerk.icon = FetchFromBundle<Sprite>("Sprites/Perk_Icon_GorillaArms.png");
            gunCarryPerk.tags = new()
            {
                "standard",
                "tier1",
                "allowinrhochallenge"
            };
            gunCarryPerk.stackMax = 1;
            gunCarryPerk.perkBlacklist = new();
            gunCarryPerk.flags = new();
            gunCarryPerk.modules = new();
            gunCarryPerk.playerTag = new();
            gunCarryPerk.unlockProgressionID = "perk_t1";

            Perk newJudgement = Instantiate(CL_AssetManager.baseDatabase.perkAssets.Find(x => x.id == "Perk_Rho_Blessing_Judgement"));
            customPerks.Add("Judgement", newJudgement);

            PerkModule_PlayerHandCosmeticOverride @override = new();
            Cosmetic_HandItem cosmetics = new();
            Cosmetic_HandItem oldCosmetics = new();
            if (FindByName(CL_AssetManager.baseDatabase.cosmeticHands, "Cosmetic_Hand_Ghost", out oldCosmetics))
            {
                cosmetics = Instantiate(oldCosmetics);
                Cosmetic_HandItem.MaterialOverrides.ColorVariables var = new();
                var.name = "_Color";
                var.value = new(1f, 0.25f, 0.25f, 0.5f);
                cosmetics.cosmeticData.materialOverrides.colorVariables[0] = var;
                @override.cosmeticName = "artifact-ghost";
                @override.cosmetic = cosmetics;
                @override.removeCosmetics = false;
                newJudgement.modules.Add(@override);
            }
            PerkModule_Flight module = (PerkModule_Flight)newJudgement.modules[0];
            PerkModule_Flight_RG module2 = new();
            module2.buff = module.buff;
            module2.debuff = module.debuff;
            module2.debuffMultiplierCurve = module.debuffMultiplierCurve;
            module2.debuffMultiplierDecayRate = module.debuffMultiplierDecayRate;
            module2.flightBuildupTime = module.flightBuildupTime;
            module2.flightStartTime = module.flightStartTime;
            module2.flightStaminaDrainRate = module.flightStaminaDrainRate;
            module2.flightDamageRate = module.flightDamageRate;
            module2.flightDamageType = module.flightDamageType;
            module2.initialUpwardsBoost = module.initialUpwardsBoost;
            module2.minimumStamina = module.minimumStamina;
            module2.stopFlyStamina = module.stopFlyStamina;
            module2.holdTimer = module.holdTimer;
            module2.flySpeed = module.flySpeed;
            module2.ySinFrequency = module.ySinFrequency;
            module2.ySinAmplitude = module.ySinAmplitude;
            module2.ySinOffset = module.ySinOffset;
            module2.buffMultiplier = module.buffMultiplier;
            module2.debuffMultiplier = module.debuffMultiplier;
            module2.currentBuff = module.currentBuff;
            module2.currentDebuff = module.currentDebuff;
            module2.handEffectModule = module.handEffectModule;
            module2.flightEffectPrefab = module.flightEffectPrefab;
            module2.spawnedEffectObject = module.spawnedEffectObject;
            module2.flightEffectAnimator = module.flightEffectAnimator;
            module2.flightEffectAudioSource = module.flightEffectAudioSource;
            module2.flightEffectAudioSourceVolume = module.flightEffectAudioSourceVolume;
            module2.flightStartClip = module.flightStartClip;
            module2.flightEndClip = module.flightEndClip;
            module2.isFlying = module.isFlying;
            module2.flightTime = module.flightTime;
            newJudgement.modules[0] = module2;

            PerkModule_InteractionWhitelist whitelist = new();
            whitelist.itemWhitelist = new() { "scissors", "artifact", "trinket", "peripheral", "disk", "roach" };
            whitelist.whitelist = new() { "Roach", "Scissors", "Required", "Handhold", "Button", "HoldButton", "Insert", "Artifact", "Trinket", "Peripheral", "Prop" };
            newJudgement.modules.Add(whitelist);

            BuffContainer.Buff regenBuff = new();
            regenBuff.amount = 0.5f;
            regenBuff.id = "addHealthRegen";
            regenBuff.idHash = 0;
            regenBuff.maxAmount = 0.5f;
            newJudgement.buff.buffs.Add(regenBuff);

            newJudgement.id = "Perk_Rho_Blessing_Judgement_RebarGun";

            newJudgement.description = "(-) You are no longer human. You no longer belong to yourself." +
                "\r\n(+)You can fly, at the cost of stamina and health." +
                "\r\n(+)Improves your air control by {%addAirControl}%" +
                "\r\n(+)Health regenerates {%addHealthRegen}% faster";

            /*string[] judgementPerks = new string[] { "perk_fractalimplant", "perk_partialawakening", "perk_autotomousawakening" };

            List<Perk> judgementCombiners = CL_AssetManager.baseDatabase.perkAssets.Where(x => judgementPerks.Contains(x.id.ToLower())).ToList();

            foreach (Perk perk in judgementCombiners)
            {
                PerkModule_PerkCombiner_RG module = new();
                module.targetPerks = judgementCombiners.Where(x => x != perk).ToArray();
                module.replacementPerk = newJudgement;
                perk.modules.Add(module);
            }*/

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //commands
            ///////////////////////////////////////////////////////////////////////////////////////////////

            MakeBright(FetchFromBundle<GameObject>("Prefabs/Forklift/VEH_Forklift.prefab"));
            //MakeBright(FetchFromBundle<GameObject>("Prefabs/Forklift/Prop_Pallet.prefab"));

            commands.Add(
                new
                (
                    "forklift", 
                    (_) => 
                    { 
                        Instantiate(FetchFromBundle<GameObject>("Prefabs/Forklift/VEH_Forklift.prefab"), 
                        player.transform.position + player.transform.forward * 5, player.transform.rotation); 
                    },
                    false
                )
                );

            ///////////////////////////////////////////////////////////////////////////////////////////////
            //database bullshi
            ///////////////////////////////////////////////////////////////////////////////////////////////

            customItems.Add("rebargun", newItem);
            customItems.Add("rebarammo", newItem1);
            customItems.Add("artifactbugbait", mart1);

            customPrefabs.Add("Item_rebargun", flaregun);
            customPrefabs.Add("Item_rebargun_hand", flaregunHand);
            customPrefabs.Add("Item_rebargun_ammo", flaregun_ammo);
            customPrefabs.Add("Item_rebargun_ammo_hand", flaregun_ammo_hand);
            customPrefabs.Add("Item_Artifact_Bugbait", glove.gameObject);
            customPrefabs.Add("Item_Hands_Artifact_Bugbait", gloveHand.gameObject);

            customBindings.Add("bindbg", bindTrink2);
            customBindings.Add("bindah", bindTrink3);

            customArtifacts.Add(glove);

            artifactAssets.Add(artifact1);

            customPerks.Add("bindgrap", binding2);
            customPerks.Add("bindroid", binding3);
            customPerks.Add("perkgorarms", gunCarryPerk);

            databasedb.itemPrefabs = customPrefabs.Values.ToList();
            databasedb.trinketAssets = customTrinkets.Values.ToList();
            databasedb.trinketAssets.AddRange(customBindings.Values.ToList());
            databasedb.perkAssets = customPerks.Values.ToList();
            database.assetDictionary = customPrefabs;
            CL_AssetManager.databases.Add(database);
            CL_AssetManager.activeDatabases.Add("rebargun", database);
            foreach (CL_AssetManager.WKDatabaseHolder holder in CL_AssetManager.databases)
            {
                foreach (M_Gamemode mode in holder.database.gamemodeAssets)
                {
                    if (mode.availableTrinkets != null)
                    {
                        foreach (KeyValuePair<string, Trinket> trink in customTrinkets)
                        {
                            if (!mode.availableTrinkets.trinkets.Contains(trink.Value))
                            {
                                mode.availableTrinkets.trinkets.Add(trink.Value);
                            }
                        }
                    }
                }
            }
            if (FindByName<M_Gamemode>(CL_AssetManager.baseDatabase.gamemodeAssets, "GM_Campaign", out M_Gamemode campaign))
            {
                //campaign.regions
            }
        }

        public static void DumpHierarchy()
        {
            foreach (Transform obj in FindObjectsOfType<Transform>(true))
            {
                string path = obj.name;
                Transform parent = obj.parent;
                while (parent != null)
                {
                    path = parent.name + "/" + path;
                    parent = parent.parent;
                }
                Debug.Log(path);
            }

        }

        public void OnSceneLoad(Scene scene, LoadSceneMode mode)
        {
            switch (SceneManager.GetActiveScene().name)
            {
                case "Playground":
                    ModifyPlayground();
                    break;
                case "Main-Menu":
                    EnableScore();
                    break;
            }
        }

        public static void ModifyPlayground(GameObject level = null)
        {
            //DumpHierarchy();

            Transform spawners = null;
            if (level != null)
            {
                spawners = level.transform.Find("Spawners/Buttons/Start Room Spawners").transform;
            }
            else
            {
                spawners = GameObject.Find("World/MX_Playground/Spawners/Buttons/Start Room Spawners").transform;
            }
            Transform flareButton = spawners.Find("Items/Spawn Handgun");

            GameObject newButton1 = Instantiate(flareButton.gameObject);
            newButton1.transform.position = new Vector3(flareButton.position.x, 1.25f, flareButton.position.z + 1.35f);
            newButton1.transform.rotation = flareButton.rotation;
            newButton1.transform.parent = spawners;
            newButton1.GetComponentInChildren<CL_Button>().activeEvent = new UnityEngine.Events.UnityEvent();
            newButton1.GetComponentInChildren<CL_Button>().activeEvent.AddListener(ICantBeFuckedToProperlySetUpUnityEvents.SpawnRebarGun);
            newButton1.GetComponentInChildren<TextMeshPro>().text = "Revolver";

            GameObject newButton2 = Instantiate(flareButton.gameObject);
            newButton2.transform.position = new Vector3(flareButton.position.x, 2f, flareButton.position.z + 1.35f);
            newButton2.transform.rotation = flareButton.rotation;
            newButton2.transform.parent = spawners;
            newButton2.GetComponentInChildren<CL_Button>().activeEvent = new UnityEngine.Events.UnityEvent();
            newButton2.GetComponentInChildren<CL_Button>().activeEvent.AddListener(ICantBeFuckedToProperlySetUpUnityEvents.SpawnRebarGunAmmo);
            newButton2.GetComponentInChildren<TextMeshPro>().text = ".357";

            Transform artButton = spawners.Find("Items/Spawn Artifact");

            GameObject newButton3 = Instantiate(artButton.gameObject);
            newButton3.transform.position = new Vector3(artButton.position.x, 2.75f, artButton.position.z);
            newButton3.transform.rotation = artButton.rotation;
            newButton3.transform.parent = spawners;
            newButton3.GetComponentInChildren<CL_Button>().activeEvent = new UnityEngine.Events.UnityEvent();
            newButton3.GetComponentInChildren<CL_Button>().activeEvent.AddListener(ICantBeFuckedToProperlySetUpUnityEvents.SpawnBugbait);
            newButton3.GetComponentInChildren<TextMeshPro>().text = "Bugbait";

            ICantBeFuckedToProperlySetUpUnityEvents.spawner = spawners.Find("StartRoomSpawner").GetComponent<UT_ObjectSpawner>();

        }

        public static float carryCooldown;
        public void Update()
        {
            carryCooldown -= Time.deltaTime;
        }

        public void GivePerk(string perk)
        {
            ENT_Player.GetPlayer().AddPerk(customPerks[perk]);
        }

        public void GiveItem(string item)
        {
            Inventory.instance.AddItemToInventoryCenter(customItems[item]);
        }
        GameObject overlay;

        public void DoBarnaclePerkThing(bool has, float stamina = -1)
        {
            if (has)
            {
                UpdatePockets();
                foreach (Inventory.ItemHand h in Inventory.instance.itemHands)
                {
                    if (h.handModel.gameObject.TryGetComponent<BarnacleHand>(out BarnacleHand bh)) continue;
                    if (h.handModel.gameObject.name.ToLower().Contains(BarnaclePatches.hand == 0 ? "left" : "right"))
                    {
                        Inventory.instance.AddItemToHand(CL_AssetManager.GetItemObjectPrefab("Item_BarnacleHook").itemData, h.hand);
                        h.currentItem.handItem.gameObject.AddComponent<BarnacleHandBarnacle>().Awake();
                        BarnacleHandBarnacle.instance.setStamina = stamina <= -1f ? BarnacleHandBarnacle.instance.maxStamina : stamina;
                        h.handModel.gameObject.AddComponent<BarnacleHand>();
                        h.currentItem.itemTags.Add("grappleBinding");
                        DisableScore();
                        break;
                    }
                }
            }
        }

        public void UpdatePockets()
        {
            foreach (Inventory.Pocket p in Inventory.instance.pockets)
            {
                p.transform.gameObject.SetActive(true);
                p.pouch.pouchVisual.gameObject.SetActive(true);
                if (p.key.ToLower().Contains(BarnaclePatches.hand == 0 ? "left" : "right"))
                {
                    p.transform.gameObject.SetActive(false);
                    p.pouch.pouchVisual.gameObject.SetActive(false);

                    if (p.pouch.pouchItems != null && p.pouch.pouchItems.Count > 0 && p.pouch.pouchItems[0] != null)
                    {
                        //Inventory.instance.AddItemToInventoryCenter(p.pouch.pouchItems[0]);
                        /*foreach (Inventory.Pocket p2 in Inventory.instance.pockets)
                        {
                            if (p2.key.ToLower().Contains((1 - BarnaclePatches.hand) == 0 ? "left" : "right"))
                            {
                                if (!p2.HasItem()) 
                                {
                                    p2.pouch.AddItemToPouch(p.pouch.pouchItems[0], true);
                                    break;
                                }
                                else
                                {
                                    Inventory.instance.AddItemToInventoryCenter(p.pouch.pouchItems[0]);
                                    break;
                                }
                            }
                        }*/
                        //p.pouch.RemoveItemFromPouch(p.pouch.pouchItems[0]);
                    }
                }
                /*p.targetHandID = 1 - BarnaclePatches.hand;
                p.pouch.pouchVisual.transform.localPosition = new(BarnaclePatches.hand == 0 ? 1.5f : -1.5f, p.key.ToLower().Contains("left") ? 0.5f : -0.5f, 2f);
                p.pouch.pouchVisual.transform.localEulerAngles = new(0, BarnaclePatches.hand == 0 ? 36.8699f : 323.1301f, 0);
                p.transform.localPosition = new(BarnaclePatches.hand == 0 ? 1.5f : -1.5f, p.key.ToLower().Contains("left") ? 0.4f : -0.4f, 2f);
                p.transform.localEulerAngles = new(0, BarnaclePatches.hand == 0 ? 36.8699f : 323.1301f, 0);*/
                //p.key.ToLower().Contains(BarnaclePatches.hand == 0 ? "left" : "right")
            }
        }
        
        public class Spin : MonoBehaviour
        {
            public float updateTime = 999f;
            float ut = 0f;
            public void Update()
            {
                ut += Time.deltaTime;
                if (ut > updateTime) 
                {
                    transform.localEulerAngles += new Vector3(0, 0, 90f);
                    ut = 0;
                }
            }
        }

        public static void ReloadConfigs()
        {
            config.Reload();
        }
    }
}
