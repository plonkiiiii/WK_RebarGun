using BepInEx.Configuration;
using HarmonyLib;
using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;
using static WKRebarGun.MainCode;

namespace WKRebarGun
{
    [HarmonyPatch]
    public class Patches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(CL_AssetManager), nameof(CL_AssetManager.InitializeAssetManager))]
        public static void SetupPrefabs()
        {
            MainCode.instance.SetupPrefabs();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CommandConsole), nameof(CommandConsole.Awake))]
        public static void SetupCommands()
        {
            foreach (Command c in commands)
            {
                CommandConsole.instance.RegisterCommand(c.name, c.action, c.cheat);
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_Shoot), nameof(HandItem_Shoot.Shoot))]
        public static bool ReplaceFlareGunFire(HandItem_Shoot __instance)
        {
            if (!__instance.TryGetComponent<WKRebarGun_Modifier>(out WKRebarGun_Modifier mod)) return true;
            HandItem_Shoot s = __instance;
            s.transform.Find("Root_Placement/Item_Hands_Flaregun/Effect_Eject").gameObject.SetActive(s.ammo == 0);
            //PlayFireParticles(Vector3 forward)
            int frameCount = Time.frameCount;
            if (frameCount - s.lastShotFrame <= 2)
            {
                return false;
            }
            s.lastShotFrame = frameCount;
            RaycastHit raycastHit;
            Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out raycastHit, float.PositiveInfinity, s.aimMask);
            Vector3 vector = Vector3.Lerp(s.transform.position, Camera.main.transform.position, 0.8f) + -Camera.main.transform.forward * 0.4f;
            GameObject chargeProjectile = s.projectile;
            if (s.useChargeShot && s.curChargeShot != null)
            {
                chargeProjectile = s.curChargeShot.chargeProjectile;
                s.curChargeShot.shotFireEvent.Invoke();
            }
            ENT_Player.playerObject.AddQuickRotationVelocity(new Vector3(s.cameraRecoil.x, s.cameraRecoil.y, 0f));
            if (chargeProjectile != null)
            {
                Vector3 vector2 = UnityEngine.Random.insideUnitSphere * Mathf.Max(s.curShotInaccuracy, s.initialShotInaccuracy);
                vector2 = Vector3.ClampMagnitude(vector2, s.maxShotInaccuracyMagnitude);
                GameObject gameObject = UnityEngine.Object.Instantiate<GameObject>(chargeProjectile, vector, Quaternion.LookRotation(s.transform.forward));
                Projectile component = gameObject.GetComponent<Projectile>();
                component.damageTags.Add("player");
                ParticleSystem.EmitParams emitParams = default(ParticleSystem.EmitParams);
                if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out raycastHit, float.PositiveInfinity, s.aimMask))
                {
                    Vector3 normalized = ((raycastHit.point - gameObject.transform.position).normalized + vector2).normalized;
                    component.Initialize(normalized * s.shootSpeed, ENT_Player.GetPlayer(), s.item);
                }
                else
                {
                    Vector3 normalized2 = (Camera.main.transform.forward + vector2).normalized;
                    component.Initialize(normalized2 * s.shootSpeed, ENT_Player.GetPlayer(), s.item);
                }
                emitParams.velocity = component.velocity.normalized * 300f;
                emitParams.startLifetime = raycastHit.distance / 300f;
                if (ENT_Player.GetPlayer().curBuffs.GetBuff(s.damageBuff) > 0f)
                {
                    component.damage *= s.damageBuffMult * ENT_Player.GetPlayer().curBuffs.GetBuff(s.damageBuff) + 1f;
                }
                if (s.tracerParticle != null)
                {
                    s.tracerParticle.Emit(emitParams, 1);
                }
                Projectile projectile = component;
                projectile.AddIgnore(ENT_Player.GetPlayer().gameObject);
                projectile._OnProjectileHit = (Action<Projectile, RaycastHit, ObjectTagger>)Delegate.Combine(projectile._OnProjectileHit, new Action<Projectile, RaycastHit, ObjectTagger>(s.OnProjectileHit));
                if (s.GetComponentInChildren<RebarGunSpriteController>())
                {
                    s.GetComponentInChildren<RebarGunSpriteController>().PlayFireParticles(projectile.transform.position, projectile.transform.transform.forward);
                }
            }
            s.curShotInaccuracy += s.addedShotInaccuracy;
            s.UpdateStats();
            CL_CameraControl.Shake.Invoke(s.shootShake);
            if (s.recoilJumpStat != "" && s.hand.GetPlayer().cCon.velocity.y > 1f)
            {
                StatManager.sessionStats.UpdateStatistic(s.recoilJumpStat, 1, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Add);
            }
            if (s.hand.GetPlayer().cCon.isGrounded)
            {
                s.hand.GetPlayer().AddForce(-Camera.main.transform.forward * s.recoil * 0.2f, "");
            }
            else
            {
                s.hand.GetPlayer().AddForce(-Camera.main.transform.forward * s.recoil * 1f, s.maxRecoilMagnitude, "", 0.5f);
                if (!s.canUseWhileHanging)
                {
                    s.hand.GetPlayer().DropHang(0.3f, 1f, false, "drop", false);
                }
            }
            s.curChargeShot = null;
            s.lastChargeShot = null;
            if (s.destroyItemAfterShoot)
            {
                s.item.Destroy(true);
            }
            ENT_Player.GetPlayer().FOVShock(s.shootPunchFOV, false);
            return false;
        }
        public static List<ENV_VendingMachine.Purchase> list;
        [HarmonyPrefix, HarmonyPatch(typeof(ENV_VendingMachine), nameof(ENV_VendingMachine.GenerateOptions))]
        public static void AddPurchasesForRebarGun(ENV_VendingMachine __instance)
        {
            if (configs["AllowCustomItems"].Value)
            {
                if (list == null)
                {
                    ENV_VendingMachine.Purchase purc = new();
                    purc.price = 7;
                    purc.itemObject = MainCode.customPrefabs["Item_rebargun"].GetComponent<Item_Object>();
                    purc.purchaseSprite = FetchFromBundle<Sprite>("Sprites/vend_rebgun.png");
                    purc.chance = 0.5f;
                    purc.competitive = false;

                    purc.requiredItemTag = "";

                    ENV_VendingMachine.Purchase purc2 = new();
                    purc2.price = 5;
                    purc2.itemObject = MainCode.customPrefabs["Item_rebargun_ammo"].GetComponent<Item_Object>();
                    purc2.spawnAssets = new() { MainCode.customPrefabs["Item_rebargun_ammo"], MainCode.customPrefabs["Item_rebargun_ammo"] };
                    purc2.purchaseSprite = FetchFromBundle<Sprite>("Sprites/vend_rebammo.png");
                    purc2.chance = 1;
                    purc2.competitive = false;

                    purc2.requiredItemTag = "";

                    SpawnTable.SpawnSettings settings1 = new();
                    settings1.useFlags = true;
                    settings1.spawnChance = 1;
                    settings1.flagBlacklist = new() { "pitonandbeans_only" };
                    settings1.flagWhitelist = new();
                    settings1.useProgressionUnlock = true;
                    settings1.unlockName = "vendor_item_flares";

                    SpawnTable.SpawnSettings settings2 = new();
                    settings2.useFlags = true;
                    settings2.spawnChance = 1;
                    settings2.flagBlacklist = new() { "pitonandbeans_only" };
                    settings2.flagWhitelist = new();
                    settings2.useProgressionUnlock = true;
                    settings2.unlockName = "vendor_item_flares";

                    purc.spawnSettings = settings1;
                    purc2.spawnSettings = settings2;

                    list = new System.Collections.Generic.List<ENV_VendingMachine.Purchase>() { purc, purc2 };
                }
                foreach (ENV_VendingMachine.Purchase purchase in list)
                {
                    if (purchase == null || purchase.spawnAssets == null || purchase.itemObject == null) continue;
                    if (!__instance.purchaseList.Contains(purchase)) __instance.purchaseList.Add(purchase);
                }
            }
        }
        [HarmonyPrefix, HarmonyPatch(typeof(ENV_VendingMachine), nameof(ENV_VendingMachine.UpdateButtons))]
        public static void RefreshPurchasesIfMissing(ENV_VendingMachine __instance)
        {
            foreach (ENV_VendingMachine.VendingButton button in __instance.buttons)
            {
                if (button.purchase.itemObject == null || button.purchase.purchaseSprite == null)
                {
                    if(__instance.purchaseList != null && __instance.purchaseList.Count > 0)
                        __instance.RegenerateOptions();
                    break;
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(UT_SpawnChance), nameof(UT_SpawnChance.Check))]
        public static bool ReplaceItemWithGun(UT_SpawnChance __instance)
        {
            if (!configs["AllowCustomItems"].Value) return true;
            __instance.gameObject.SetActive(true);
            Debug.Log(__instance.gameObject.name);
            if (!__instance.spawnSettings.RandomCheck(ref __instance.rng, true, 1f))
            {
                __instance.gameObject.SetActive(false);
                if (UnityEngine.Random.Range(0, 100) < 75)
                {
                    __instance.onFail.Invoke();
                    return false;
                }
                if (__instance.TryGetComponent<Item_Object>(out Item_Object s))
                {
                    if (WKRebarGun_RebarGunWorldItemIdentifier.CanReplaceItemWithRebarGun())
                    {
                        if (WKRebarGun_RebarGunWorldItemIdentifier.activeRebarGuns <= 0)
                        {
                            UnityEngine.Object.Instantiate(MainCode.customPrefabs["Item_rebargun"], __instance.transform.position, __instance.transform.rotation, __instance.transform.parent);
                        }
                        if (WKRebarGun_RebarGunWorldItemIdentifier.activeRebarGuns > 0)
                            UnityEngine.Object.Instantiate(MainCode.customPrefabs[UnityEngine.Random.Range(0, 100) > 75 ? "Item_rebargun" : "Item_rebargun_ammo"], __instance.transform.position, __instance.transform.rotation, __instance.transform.parent);
                        UnityEngine.Object.Destroy(__instance.gameObject);
                        return false;
                    }
                }
                __instance.onFail.Invoke();
                return false;
            }
            __instance.onSuccess.Invoke();
            return false;
        }

        public class MiscSoundPitchThing : MonoBehaviour
        {
            public Vector2 pitch = Vector2.zero;
            public float recoil = 0;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(UI_TrinketPicker), nameof(UI_TrinketPicker.OnEnable))]
        [HarmonyPatch(typeof(UI_TrinketPicker), nameof(UI_TrinketPicker.ReloadTrinkets))]
        public static void AddTrinketsAndBindings(UI_TrinketPicker __instance)
        {
            M_Gamemode mode = __instance.currentGamemode;
            if (mode != null)
            {
                if (mode.availableTrinkets != null)
                {
                    foreach (KeyValuePair<string, Trinket> newTrinket in MainCode.customTrinkets)
                    {
                        if (mode.availableTrinkets.trinkets != null)
                            if (!mode.availableTrinkets.trinkets.Contains(newTrinket.Value))
                            {
                                mode.availableTrinkets.trinkets.Add(newTrinket.Value);
                            }
                    }
                    foreach (KeyValuePair<string, Trinket> newTrinket in MainCode.customBindings)
                    {
                        if (mode.availableTrinkets.bindings != null)
                            if (!mode.availableTrinkets.bindings.Contains(newTrinket.Value))
                            {
                                mode.availableTrinkets.bindings.Add(newTrinket.Value);
                            }
                    }
                    __instance.descriptionText.GetComponent<RectTransform>().anchorMax = new(0.7f, 1f);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ENT_Player), nameof(ENT_Player.OrganizePerkIconOrder))]
        [HarmonyPostfix, HarmonyPatch(typeof(ENT_Player), nameof(ENT_Player.Start))]
        public static void CheckPerkIsThere(ENT_Player __instance)
        {
            MainCode.instance?.DoBarnaclePerkThing(__instance.HasPerk("bind_grapple"));
            if (__instance.HasPerk("bind_androids"))
            {
                CL_GameManager.gMan.allowScores = false;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Mother), nameof(DEN_Mother.ExamineItem))]
        public static bool ReplaceExamineRG(DEN_Mother __instance)
        {
            DEN_Mother s = __instance;
            if (s.heldItem == null) return true;
            foreach (KeyValuePair<string, string> kvp in motherQuotes)
            {
                if (s.heldItem.HasTag(kvp.Key))
                {
                    s.psychicCommunicator.PlayString(kvp.Value);
                    return false;
                }
            }
            return true;
        }
    }

    /*[HarmonyPatch]
    public class SuitPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(ENT_Player), nameof(ENT_Player.Damage))]
        public static void ReduceDamagePerk(ENT_Player __instance, ref Damageable.DamageInfo info)
        {
            if (!__instance.HasPerk("perk_suit")) return;
            info.amount *= 0.25f;
            string comment = "This makes it ONLY disable scores if the player is damaged. yada yada if the player doesn't get damaged it's like they don't have it blah blah blah i wrote it like 50 times already";
            if (CL_GameManager.gMan)
                CL_GameManager.gMan.allowScores = false;
        }

        public static void StripSuit(Vector3 force = default(Vector3))
        {
            CL_GameManager.gMan.localPlayer.RemovePerk("perk_suit");
            CL_GameManager.gMan.localPlayer.transform.position += force == default(Vector3) ? Vector3.up * 1f : force * 3f;
            CL_GameManager.gMan.localPlayer.vel = Vector3.zero;
            CL_GameManager.gMan.localPlayer.correctedVelocity = Vector3.zero;
            CL_GameManager.gMan.localPlayer.trueVelocity = Vector3.zero;
            CL_GameManager.gMan.localPlayer.AddForce(force == default(Vector3) ? Vector3.up * 3f : force * 3f, "");
            CL_GameManager.gMan.FreezeForTime(0.25f, 0f);
            CL_CameraControl.Shake.Invoke(0.5f);
            GameObject obj = GameObject.Instantiate(FetchFromBundle<GameObject>("Prefabs/RemoveSuit.prefab"), CL_GameManager.gMan.localPlayer.transform.position, Quaternion.identity);
            GameObject.Destroy(obj, 5f);
            AudioManager.PlaySound(FetchFromBundle<AudioClip>("Sounds/RemoveSound.ogg"), CL_GameManager.gMan.localPlayer.
               transform.position, 0.6f, 1f, 0f, false, 1f, null, "");
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_DeathFloor), nameof(DEN_DeathFloor.Update))]
        public static bool StopGoopDeathOnce(DEN_DeathFloor __instance)
        {
            DEN_DeathFloor s = __instance;
            if (s.player == null) return true;
            if (CL_GameManager.gMan.isPaused) return true;
            if (!s.active) return true;
            if (s.resetTime > 0f) return true;
            if (s.canKill && s.player.transform.position.y < s.transform.position.y && CL_GameManager.gMan.localPlayer.HasPerk("perk_suit"))
            {
                StripSuit();
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Face), nameof(DEN_Face.TargetCollisionCheck))]
        public static bool StopFaceDeathOnce(DEN_Face __instance)
        {
            DEN_Face s = __instance;
            if (s.targetEntity == ENT_Player.GetPlayer() && s.damageTime <= 0 && ENT_Player.GetPlayer().HasPerk("perk_suit"))
            {
                float num2 = 1f;
                if (s.aggression > 6f)
                {
                    num2 = 2.3f;
                }
                s.headDistance = Vector3.Distance(s.transform.position, s.target.position);
                if (s.headDistance < num2)
                {
                    //s.targetEntity.Kill(s.damageTag);
                    StripSuit();
                    s.damageTime = 5f;
                }
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Hunter), nameof(DEN_Hunter.TargetCollisionCheck))]
        public static bool StopHunterDeathOnce(DEN_Hunter __instance)
        {
            DEN_Hunter s = __instance;
            if (s.damageTime <= 0 && player.HasPerk("perk_suit"))
            {
                int num = 3;
                for (int i = 0; i < s.bodySegments.Count; i++)
                {
                    if ((i + s.collisionCheckOffset) % num == 0)
                    {
                        float num2 = s.bodySegments[i].transform.localScale.y * s.segmentDamageRadius;
                        if (Vector3.Distance(s.bodySegments[i].transform.position, player.transform.position) < num2 + 1f)
                        {
                            StripSuit(-(s.bodySegments[i].transform.position - player.transform.position).normalized);
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Hunter), nameof(DEN_Hunter.Movement))]
        public static bool StopHunterDeathOncePart2ElectricBoogaloo(DEN_Hunter __instance)
        {
            DEN_Hunter s = __instance;
            if (player.HasPerk("perk_suit"))
            {
                if (s.playerTrackPositions.Count > 0)
                {
                    Vector3 vector = s.playerTrackPositions.Peek();
                    float num4 = Vector3.Distance(s.target.position, s.transform.position);
                    if (num4 < 3f)
                    {
                        StripSuit(-(s.transform.position - s.target.position).normalized);
                    }
                }
            }
            return true;
        }
    }*/

    [HarmonyPatch]
    public class BarnaclePatches
    {
        public static int hand = 0;

        [HarmonyPrefix, HarmonyPatch(typeof(ENT_Player.Hand), nameof(ENT_Player.Hand.DropItem))]
        [HarmonyPatch(new Type[] { typeof(Vector3) })]
        public static bool StopDrop(ENT_Player.Hand __instance)
        {
            if (!player.HasPerk("bind_grapple")) return true;
            if (__instance.handModel.TryGetComponent<BarnacleHand>(out BarnacleHand bh))
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ENT_Player.Hand), nameof(ENT_Player.Hand.DropItem))]
        [HarmonyPatch(new Type[] { })]
        public static bool StopDrop2(ENT_Player.Hand __instance)
        {
            if (!player.HasPerk("bind_grapple")) return true;
            if (__instance.handModel.TryGetComponent<BarnacleHand>(out BarnacleHand bh))
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.DropItemFromHand))]
        public static bool StopDrop3(Inventory __instance, ref Vector3 pos, ref int h, ref bool addtoInventory, ref bool force)
        {
            if (!player.HasPerk("bind_grapple")) return true;
            if (h == hand)
            {
                return false;
            }
            return true;
        }
        [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.DestroyItemInHand))]
        public static bool StopDrop4(Inventory __instance, ref int h)
        {
            if (!player.HasPerk("bind_grapple")) return true;
            if (h == hand)
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Inventory.Pocket), nameof(Inventory.Pocket.HasItem))]
        public static bool StopPocket(Inventory.Pocket __instance, ref bool __result)
        {
            if (player.HasPerk("bind_grapple") && __instance.key.ToLower().Contains(hand == 0 ? "left" : "right"))
            {
                __result = true;
                return false;
            }
            return true;
        }

        static class BarnacleSave
        {
            public static float curStamina;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.SwapHands))]
        public static bool SwapPrefix(Inventory __instance)
        {
            if (player.HasPerk("bind_grapple") && BarnacleHandBarnacle.instance != null)
            {

                Item currentItem = __instance.itemHands[1 - hand].currentItem;
                if (!__instance.itemHands[hand].hand.CanHoldItem(currentItem)) 
                    return true;
                if (currentItem != null && !currentItem.GetHandItem().CanDrop(false))
                    return true;

                BarnacleSave.curStamina = BarnacleHandBarnacle.instance.barnacle.curStamina;
                Destroy(BarnacleHandBarnacle.instance.interact.gameObject);
                Inventory.instance.ClearItemFromHand(BarnacleHandBarnacle.instance.barnacle.item);
                Inventory.instance.itemHands[hand].currentItem = null;
                BarnacleHandBarnacle.instance = null;

                if (currentItem != null)
                {
                    __instance.DropItemFromHand(Vector3.zero, 1 - hand, false, false, false);
                    __instance.AddItemToHand(currentItem, __instance.itemHands[hand].hand);
                }

                player.hands[hand].gripStrength = player.hands[1 - hand].gripStrength;
                hand = 1 - hand;
                MainCode.instance.DoBarnaclePerkThing(true, BarnacleSave.curStamina);
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_GrapplingHook), nameof(HandItem_GrapplingHook.Start))]
        public static async void NerfGrapple(HandItem_GrapplingHook __instance)
        {
            await Task.Yield();
            await Task.Yield();
            HandItem_GrapplingHook s = __instance;
            if (!s.TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return;
            b.barnacle = s;
            s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Background_Sprite").gameObject.SetActive(false);
            s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Hook_Handle").GetComponent<SpriteRenderer>().enabled = false;
            s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Hook_Handle/Hook_Handl_Over").gameObject.SetActive(false);
            s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Hook_Handle/Barnacle_Body_Pivot/Barnacle_Body_Root/Item_Hands_Hook_Barnacle/Barnacle_Head_Root/Item_Hands_Hook_Barnacle/Root").transform.localPosition = new(0.15f, 0f, -0.08f);
            s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Hook_Handle/Barnacle_Body_Pivot/Barnacle_Body_Root/Item_Hands_Hook_Barnacle/Barnacle_Head_Root/Item_Hands_Hook_Barnacle/Root").transform.localScale = Vector3.one * 1.2f;
            Transform root = s.transform.Find("Root_Placement/Grapple_Root/Item_Hands_Hook_Handle/Barnacle_Body_Pivot/Barnacle_Body_Root/Item_Hands_Hook_Barnacle/Barnacle_Head_Root/Item_Hands_Hook_Barnacle");
            GameObject obj2 = Instantiate(root).gameObject;
            obj2.transform.parent = root.parent;
            obj2.transform.localPosition = new(-0.0091f, -0.1527f, -0.0895f);
            obj2.transform.localEulerAngles = new(0, 0, 0);
            obj2.transform.localScale = new(-1, -1, 1);
            obj2.GetComponent<SpriteRenderer>().sortingOrder = -1;
            obj2.GetComponent<SpriteRenderer>().color = new(1, 1, 1, 1);
            Destroy(obj2.transform.Find("Hook_L").gameObject);
            Destroy(obj2.transform.Find("Hook_R").gameObject);
            Destroy(obj2.transform.Find("Root").gameObject);

            s.GetComponent<ViewSway>().initialPosition = new(0.38f * (hand == 0 ? -1 : 1), -0.22f, -0.08f);

            GameObject obj = Instantiate(s.hand.uiInteract.gameObject, s.hand.uiInteract.transform.parent);
            obj.transform.localScale = s.hand.uiInteract.transform.localScale;
            obj.transform.localPosition = s.hand.uiInteract.transform.localPosition;
            obj.transform.localRotation = s.hand.uiInteract.transform.localRotation;
            b.interact = obj.GetComponent<Image>();
            obj.transform.GetChild(0).gameObject.SetActive(false);
            b.interactRef = s.hand.uiInteract;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_GrapplingHook), nameof(HandItem_GrapplingHook.Update))]
        public static bool ShowGrappleStam(HandItem_GrapplingHook __instance)
        {
            HandItem_GrapplingHook s = __instance;
            if (!s.TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return true;
            
            s.hand.gripStrength = Mathf.Max(0.1f, (s.curStamina / s.maxStamina) * player.GetCurrentGripStrengthTimer(0));
            b.canHit = false;
            if (Physics.SphereCast(Camera.main.transform.position, 0.1f, Camera.main.transform.forward, out RaycastHit raycastHit, s.grappleDistance, s.grappleMask))
            {
                if (Mathf.Abs(Camera.main.transform.position.y - raycastHit.point.y) > s.grappleDistance * 0.75f) return false;
                b.canHit = true;
            }

            if (s.item.HasTag("unpurchased"))
            {
                CL_UIManager.instance.SetDescription("<color=red>SHOP ITEM");
            }
            s.isCurrentlyInteracting = false;
            if (!ENT_Player.CanHoldItems())
            {
                ENT_Player.GetPlayer().StashItemsInHand(true);
            }
            if (ENT_Player.GetPlayer().IsInFullSprint() && s.useSprintViewSway)
            {
                if (s.sway != null)
                {
                    s.sway.SetCustomParameters(ENT_Player.GetPlayer().itemViewSwayParameters);
                }
            }
            else if (s.sway != null)
            {
                s.sway.UnsetCustomParameters();
            }

            if (player.infiniteStamina)
            {
                s.curStamina = s.maxStamina;
            }

            if (s.tempStaminaBoost > 0f)
            {
                s.tempStaminaBoost -= Time.deltaTime;
                s.curStamina = s.maxStamina;
            }
            if (s.isUsing && !s.isGrappling && s.readyTime <= 0f && s.curStamina > s.minimumRecoveryStamina)
            {
                s.curGrapplingTime = 0f;
                s.isGrappling = true;
                s.anim.SetBool("Primed", true);
                s.clipHandler.PlaySound("grapple:prime");
            }
            s.readyTime -= Time.deltaTime;
            if (s.isGrappling)
            {
                s.Grapple();
            }
            else
            {
                if (!player.IsGrounded(true))
                    s.curStamina += Time.deltaTime * s.staminaRecoveryRate * 0.5f;
                else
                    s.curStamina += Time.deltaTime * s.staminaRecoveryRate * (1f + player.curBuffs.GetBuff("groundedRegeneration"));
                s.curStamina += Time.deltaTime * player.curBuffs.GetBuff("regenerateGripStrength");
            }
            s.curStamina = Mathf.Clamp(s.curStamina, 0, s.maxStamina);
            for (int i = 0; i < s.staminaRenderers.Count; i++)
            {
                SpriteRenderer spriteRenderer = s.staminaRenderers[i];
                Color color = Color.Lerp(new Color(1, 0.6f, 1, 1), Color.red, s.staminaRendererCurve.Evaluate((float)(i + 1) / (float)s.staminaRenderers.Count));
                spriteRenderer.color = Color.Lerp(DarkMachineCrayons.skyBlue, Color.Lerp(color, new Color(1, 0.6f, 1, 1), s.curStamina / s.maxStamina), 1f - s.tempStaminaBoost * (Mathf.Sin(Time.time * 2f) / 2f + 0.5f));
            }
            if (!s.isGrappling && s.curStamina < s.minimumRecoveryStamina)
            {
                s.anim.SetBool("Drained", true);
                return false;
            }
            s.anim.SetBool("Drained", false);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_GrapplingHook), nameof(HandItem_GrapplingHook.Grapple))]
        public static bool ChangeEatingALittleBit(HandItem_GrapplingHook __instance)
        {
            HandItem_GrapplingHook s = __instance;
            if (!s.TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return true;
            //if()
            if (!s.hasGrappledPoint)
            {
                RaycastHit raycastHit;
                if (Physics.SphereCast(Camera.main.transform.position, 0.1f, Camera.main.transform.forward, out raycastHit, s.grappleDistance, s.grappleMask))
                {
                    if (Mathf.Abs(Camera.main.transform.position.y - raycastHit.point.y) > s.grappleDistance * 0.75f) return false;
                    s.hookWiggle = s.reachWiggleAmount;
                    s.ScaleHookToPosition(raycastHit.point);
                    GameObject gameObject = raycastHit.collider.gameObject;
                    Item_Object component = raycastHit.collider.gameObject.GetComponent<Item_Object>();
                    float num = 0f;
                    if (component != null)
                    {
                        bool flag = false;
                        if (!component.itemData.HasTag("inlocker"))
                        {
                            if (component.itemData.HasTag("staminabooster"))
                            {
                                HandItem_Buff buffitem = Instantiate(component.itemData.handItemAsset) as HandItem_Buff;
                                CL_CameraControl.Shake.Invoke(0.115f);
                                buffitem.buff.Initialize();
                                player.Buff(buffitem.buff);
                                if (buffitem.useSecondaryBuffs)
                                {
                                    foreach (BuffContainer buffContainer in buffitem.secondaryBuffs)
                                    {
                                        buffContainer.Initialize();
                                        player.Buff(buffContainer);
                                    }
                                }
                                buffitem.applyBuffEvent.Invoke();
                                player.Heal(buffitem.healAmount);
                                Destroy(buffitem.gameObject);
                                s.tempStaminaBoost += Mathf.Min(10f, 15f-s.tempStaminaBoost);
                                flag = true;
                            }
                            if (component.itemData.HasTag("food"))
                            {
                                HandItem handitem = Instantiate(component.itemData.handItemAsset);
                                if (handitem.TryGetComponent<HandItem_Food>(out HandItem_Food fooditem))
                                {
                                    player.AddGripStrength(fooditem.gripAmountAdded, false, false);
                                    player.OnEat("food");
                                    player.Heal(fooditem.healAmount);
                                    if (fooditem.useBuff)
                                    {
                                        fooditem.buff.Initialize();
                                    }
                                    player.Buff(fooditem.buff);
                                }
                                Destroy(handitem.gameObject);
                                flag = true;
                            }
                            if (flag)
                            {
                                num = s.maxStamina;
                                Destroy(gameObject.gameObject);
                            }
                        }
                    }
                    ObjectTagger component2 = raycastHit.collider.gameObject.GetComponent<ObjectTagger>();
                    if (component2 != null)
                    {
                        if (component2.HasTagInList(s.foodTags))
                        {
                            UnityEngine.Object.Destroy(gameObject.gameObject);
                            num = s.maxStamina;
                        }
                        else if (component2.HasTagInList(s.lesserFoodTags))
                        {
                            UnityEngine.Object.Destroy(gameObject.gameObject);
                            num = s.maxStamina / 4f;
                        }
                    }
                    if (num > 0f)
                    {
                        s.clipHandler.PlaySound("grapple:eat");
                        s.clipHandler.PlaySound("grapple:latch");
                        s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                        s.hookWiggle = s.yoinkWiggleAmount;
                        s.isGrappling = false;
                        s.anim.SetTrigger("Yoink");
                        s.LetGo();
                        s.curStamina = Mathf.Clamp(s.curStamina + num, 0f, s.maxStamina);
                        return false;
                    }
                    Rigidbody component3 = gameObject.GetComponent<Rigidbody>();
                    if (component3 != null && (component2 == null || (component2 != null && !component2.HasTag("glass"))))
                    {
                        component3.isKinematic = false;
                        component3.AddForce((s.startRoot.position - raycastHit.point).normalized * s.rigidbodyWhipForce + Vector3.up * s.rigidbodyVerticalWhipForce);
                        component3.AddTorque(UnityEngine.Random.insideUnitSphere * s.rigidbodyWhipRandomTorque);
                        s.clipHandler.PlaySound("grapple:latch");
                        s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                        s.anim.SetTrigger("Yoink");
                        s.LetGo();
                        s.isGrappling = false;
                        s.hookWiggle = s.yoinkWiggleAmount;
                        return false;
                    }
                    CL_Button component4 = gameObject.GetComponent<CL_Button>();
                    if (component4 != null && component4.projectilesCanPress)
                    {
                        component4.Interact();
                        s.clipHandler.PlaySound("grapple:latch");
                        s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                        s.anim.SetTrigger("Yoink");
                        s.hookWiggle = s.yoinkWiggleAmount;
                        s.LetGo();
                        return false;
                    }
                    CL_ToggleButton component5 = gameObject.GetComponent<CL_ToggleButton>();
                    if (component5 != null && (component5.projectilesCanPress || component5.GetComponentInParent<OS_Computer_Interface>() != null))
                    {
                        component5.Interact();
                        s.clipHandler.PlaySound("grapple:latch");
                        s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                        s.anim.SetTrigger("Yoink");
                        s.hookWiggle = s.yoinkWiggleAmount;
                        s.LetGo();
                        return false;
                    }
                    CL_HoldLever lever = gameObject.GetComponent<CL_HoldLever>();
                    if (lever != null)
                    {
                        if (lever.snapPoints != null && lever.snapPoints.Length > 1)
                        {
                            float dist = 9999f;
                            float ang = 0;
                            for(int i = 0; i < lever.snapPoints.Length; i++) 
                            {
                                CL_HoldLever.SnapPoint point = lever.snapPoints[i];
                                float dist2 = Mathf.Abs(Mathf.Abs(point.angle) - Mathf.Abs(lever.currentAngle));
                                if (dist2 > dist)
                                {
                                    dist = dist2;
                                    ang = point.angle + (point.angle > lever.currentAngle ? 10f : -10f);
                                }
                            }
                            lever.currentAngle = ang;
                        }
                        if (lever.snapPoints != null && lever.snapPoints.Length == 1)
                        {
                            lever.currentAngle = lever.snapPoints[0].angle;
                        }
                        if (lever.snapPoints == null || (lever.snapPoints != null && lever.snapPoints.Length == 0))
                        {
                            if (lever.maxAngle != lever.minAngle && lever.rotationMode != CL_HoldLever.RotationMode.Unlimited)
                            {
                                float dist = Mathf.Abs(Mathf.Abs(lever.maxAngle) - Mathf.Abs(lever.currentAngle));
                                float dist2 = Mathf.Abs(Mathf.Abs(lever.minAngle) - Mathf.Abs(lever.currentAngle));
                                if (dist >= dist2)
                                {
                                    lever.currentAngle = lever.maxAngle + 10;
                                }
                                else
                                {
                                    lever.currentAngle = lever.minAngle-10;
                                }
                            }
                            else
                            {
                                if (raycastHit.point.y > lever.transform.position.y)
                                {
                                    lever.targetAngle += 180f;
                                }
                                else
                                {
                                    lever.targetAngle -= 180f;
                                }
                            }
                        }

                        s.clipHandler.PlaySound("grapple:latch");
                        s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                        s.anim.SetTrigger("Yoink");
                        s.hookWiggle = s.yoinkWiggleAmount;
                        s.LetGo();
                        return false;
                    }
                    s.hasGrappledPoint = true;
                    s.grapplePoint = raycastHit.point;
                    BarnacleHandBarnacle.instance.grappleObject = raycastHit.transform;
                    BarnacleHandBarnacle.instance.relativePosition = raycastHit.transform.InverseTransformPoint(raycastHit.point);
                    s.anim.SetBool("Latched", true);
                    s.clipHandler.PlaySound("grapple:latch");
                    s.clipHandler.PlaySound("grapple:latchhit", raycastHit.point);
                    return false;
                }
            }
            else
            {
                /*if (InputManager.GetButton("Jump").Down)
                {
                    s.OnJump();
                    return false;
                }*/
                Vector3 vector = s.grapplePoint - s.startRoot.position;
                //float num2 =  s.grappleForceCurve.Evaluate(Mathf.Clamp01(s.curGrapplingTime / s.grappleForceTime));
                if (vector.magnitude < s.grappleDeadzone)
                {
                    vector = vector.normalized * s.grappleDeadzone;
                }
                s.curGrapplingTime += Time.deltaTime;
                vector = Vector3.Scale(vector, s.grappleForceMult);
                vector = Vector3.ClampMagnitude(vector, s.grappleForce);

                if (BarnacleHandBarnacle.instance.grappleObject != null)
                {
                    s.grapplePoint = BarnacleHandBarnacle.instance.grappleObject.TransformPoint(BarnacleHandBarnacle.instance.relativePosition);
                }

                player.AddForce(vector * Time.deltaTime * Mathf.Lerp(1f, 0.5f, (float)b.repeatGrapples / 3f), "");
                if (!ENT_Player.GetPlayer().IsGrounded(false) && !ENT_Player.GetPlayer().IsHanging() && s.tempStaminaBoost <= 0f)
                {
                    s.curStamina = Mathf.Clamp(s.curStamina - Time.deltaTime * Mathf.Lerp(1f, 2f, (float)b.repeatGrapples / 3f), 0f, s.maxStamina);
                }
                if (s.curStamina <= 0f)
                {
                    s.LetGo();
                }
            }
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_Food), nameof(HandItem_Food.Eat))]
        public static void ChangeEatingALittleBitPart2(HandItem_Food __instance)
        {
            if (!player.HasPerk("bind_grapple")) return;
            /*if (__instance.item.HasTag("staminabooster"))
            {
                BarnacleHandBarnacle.instance.barnacle.tempStaminaBoost += 10f;
            }*/
            BarnacleHandBarnacle.instance.barnacle.curStamina = BarnacleHandBarnacle.instance.barnacle.maxStamina;
        }
        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_Buff), nameof(HandItem_Buff.Activate))]
        public static void ChangeDruggingALittleBit(HandItem_Buff __instance)
        {
            if (!player.HasPerk("bind_grapple")) return;
            BuffContainer.Buff pillBuff = __instance.buff.buffs.Find(x => x.id == "pilled");
            if (pillBuff != null)
            {
                BarnacleHandBarnacle.instance.barnacle.tempStaminaBoost += Mathf.Min(10f, 15f-BarnacleHandBarnacle.instance.barnacle.tempStaminaBoost);
            }
            BuffContainer.Buff gripBuff = __instance.buff.buffs.Find(x => x.id == "addGripStrength");
            if (gripBuff != null)
            {
                BarnacleHandBarnacle.instance.barnacle.curStamina += gripBuff.maxAmount;
            }
        }
        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_GrapplingHook), nameof(HandItem_GrapplingHook.OnJump))]
        public static bool StopJump(HandItem_GrapplingHook __instance)
        {
            HandItem_GrapplingHook s = __instance;
            if (!s.TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return true;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(HandItem_GrapplingHook), nameof(HandItem_GrapplingHook.StopUse))]
        public static bool SlightlyReduceStaminaWhenLettingGo(HandItem_GrapplingHook __instance)
        {
            HandItem_GrapplingHook s = __instance;
            if (s == null) return true;
            if (!s.TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return true;
            if (!s.canUseWhileHanging)
            {
                s.hand.GetPlayer().IsHanging();
                return false;
            }
            if (s.isGrappling)
            {
                if (!player.IsGrounded(true) && !player.IsHanging() && s.hasGrappledPoint)
                {
                    s.curStamina -= s.jumpStaminaDrain;
                }
                s.LetGo();
            }
            s.isUsing = false;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Mother), nameof(DEN_Mother.ExamineItem))]
        public static bool ReplaceExamineGB(DEN_Mother __instance)
        { 
            DEN_Mother s = __instance;
            if(s.heldItem == null) return true;
            if (!s.heldItem.HasTag("grappleBinding")) return true;
            if (!s.heldItem.GetHandItem().TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b)) return true;
            switch (b.tries)
            {
                case 0:
                    s.psychicCommunicator.PlayString("Young but... why on your arm?"); break;
                case 1:
                    s.psychicCommunicator.PlayString("Strange.."); break;
                case 2:
                    s.psychicCommunicator.PlayString("Thats... Great.. child."); break;
                case int a when a > 2:
                    return false;
            }
            b.tries++;
            s.itemInteractor.transform.parent.gameObject.SetActive(true);
            s.itemInteractor.gameObject.SetActive(true);
            s.ReadyToGrabItem();
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_Mother), nameof(DEN_Mother.GrabItem))]
        public static bool KillPlayerBrutally(DEN_Mother __instance, ref Item item)
        {
            DEN_Mother s = __instance;
            if (item != null && item.GetHandItem() != null && item.GetHandItem().TryGetComponent<BarnacleHandBarnacle>(out BarnacleHandBarnacle b) && b?.tries > 2)
            {
                if (player.TryGetComponent<EvilKillThePlayer>(out EvilKillThePlayer ektp)) return false;
                player.gameObject.AddComponent<EvilKillThePlayer>();
                b.barnacle.hand.handModel.parent.gameObject.SetActive(false);
                b.gameObject.SetActive(false);
                AudioManager.PlaySound(FetchFromBundle<AudioClip>("Sounds/RemoveSound.ogg"), CL_GameManager.gMan.localPlayer.
                transform.position, 0.6f, 1f, 0f, false, 1f, null, "");
                CL_AssetManager.GetItemObjectPrefab("Item_BarnacleHook").itemData.GetDropObject(true).gameObject.SetActive(true);
                s.GrabItem(CL_AssetManager.GetItemObjectPrefab("Item_BarnacleHook").itemData);
                s.psychicCommunicator.PlayString("Why..");
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(PerkModule_AutoConsumer), nameof(PerkModule_AutoConsumer.Consume))]
        public static bool Oops_ExclamationMark(PerkModule_AutoConsumer __instance)
        {
            if (!player.HasPerk("bind_grapple")) return true;
            List<Item> itemsByTag = Inventory.instance.GetItemsByTag(__instance.itemTag, true, true, true);
            if (itemsByTag.Count > 0)
            {
                Inventory.instance.ClearItemFromInventory(itemsByTag[0]);
                if (__instance.restoreGrip > 0f)
                {
                    __instance.perk.player.AddGripStrength(__instance.restoreGrip, false, false);
                    BarnacleHandBarnacle.instance.barnacle.curStamina += __instance.restoreGrip;
                }
                __instance.currentMultiplier = 1f;
                if (__instance.consumeAudio != null)
                {
                    AudioManager.PlaySound(__instance.consumeAudio, __instance.perk.player.transform.position, 1f, 1f, 0.3f, false, 1f, null, "");
                }
                if (__instance.invokeOnEat)
                {
                    ENT_Player.GetPlayer().OnEat("food");
                    BarnacleHandBarnacle.instance.barnacle.curStamina = BarnacleHandBarnacle.instance.maxStamina;
                }
                CL_CameraControl.Shake(__instance.consumeShake);
            }
            return false;
        }
    }

    [HarmonyPatch]
    public class ArtifactPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(ENV_ArtifactDevice), nameof(ENV_ArtifactDevice.Start))]
        public static void AddArtifacts(ENV_ArtifactDevice __instance)
        {
            if (!configs["AllowCustomItems"].Value) return;
            __instance.artifacts.AddRange(MainCode.artifactAssets);
        }
    }

    [HarmonyPatch]
    public class AndroidHellPatches
    {
        public class GantryRestrictor : MonoBehaviour
        {
            public Vector2 restriction;
            public DEN_GantryTurret turret;
            public void Update()
            {
                if (!turret) return;
                if (turret.transform.parent)
                {
                    if (turret.transform.localPosition.y > restriction.y)
                    {
                        turret.transform.localPosition = new Vector3(turret.transform.localPosition.x, restriction.y, turret.transform.localPosition.z);
                    }
                    if (turret.transform.localPosition.y < restriction.x)
                    {
                        turret.transform.localPosition = new Vector3(turret.transform.localPosition.x, restriction.x, turret.transform.localPosition.z);
                    }
                }
            }
        }

        public enum EnemyType
        {
            LAndroid, HAndroid, Turret, HTurret, RTurret, GTurret, Drone, GDrone, HDrone
        }

        public class EnemyPlacement
        {
            public EnemyType type = EnemyType.LAndroid;
            public Vector3 position;
            public Vector3 rotation;
            public Vector2 gantryHeightRestriction = new();
            public float minChance = 0f, maxChance = 0f, minHeight = 0f, maxHeight = 0f;
            public float chance
            {
                get
                {
                    float ascent = (CL_GameManager.GetPlayerTravelDistance() - minHeight)/(maxHeight-minHeight);
                    if (CL_GameManager.GetPlayerTravelDistance() < minHeight) return 0f;
                    if (CL_GameManager.GetPlayerTravelDistance() > maxHeight) return this.maxChance;
                    return Mathf.Lerp(this.minChance, this.maxChance, ascent);
                }
            }
            public EnemyPlacement(EnemyType type, Vector3 pos, Vector3 rot = new(), float chanceMin = 5f, float chanceMax = 20f, float heightMin = 0f, float heightMax = 1f)
            {
                this.type = type;
                this.position = pos;
                this.rotation = rot;
                this.minChance = chanceMin; 
                this.maxChance = chanceMax;
                this.minHeight = heightMin;
                this.maxHeight = heightMax;
            }
            public EnemyPlacement(Vector3 pos, Vector2 heightRestriction, float chanceMin = 5f, float chanceMax = 20f, float heightMin = 0f, float heightMax = 1f)
            {
                this.position = pos;
                this.gantryHeightRestriction = heightRestriction;
                this.type = EnemyType.GTurret;
                this.minChance = chanceMin;
                this.maxChance = chanceMax;
                this.minHeight = heightMin;
                this.maxHeight = heightMax;
            }

        }

        public static Dictionary<string, List<EnemyPlacement>> placements = new()
        {
            /*
            ////// Gantries
            //DS
            { "M1_Silos_Storage_01", new()
                {
                    new(new(), new(10, 25), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_02", new()
                {
                    new(new(), new(38, 42), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_04", new()
                {
                    new(new(), new(10, 37), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_07", new()
                {
                    new(new(), new(10, 69), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_09", new()
                {
                    new(new(), new(10, 37.5f), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_11", new()
                {
                    new(new(), new(10, 48), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_12", new()
                {
                    new(new(), new(10, 32), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Storage_15", new()
                {
                    new(new(), new(14, 37.5f), 10, 30, 50, 2500) 
                } },
            { "M1_Silos_Construct_01", new()
                {
                    new(new(), new(10, 51.5f), 10, 30, 50, 2500)
                } },
            //Airex
            { "M1_Silos_Air_01", new()
                {
                    new(new(), new(34, 37), 10, 30, 50, 2500)
                } },
            { "M1_Silos_Air_03", new()
                {
                    new(new(), new(27, 29), 10, 30, 50, 2500)
                } },
            { "M1_Silos_Air_04", new()
                {
                    new(new(), new(10, 37), 10, 30, 50, 2500)
                } },
            { "M1_Silos_Air_10", new()
                {
                    new(new(), new(10, 48), 10, 30, 50, 2500)
                } },
            */
        };

        public static bool GetEnemy(EnemyType type, out GameObject enemy)
        {
            string name = "";
            switch (type)
            {
                case EnemyType.LAndroid:
                    name = "Denizen_Android_Light";
                    break;
                case EnemyType.HAndroid:
                    name = "Denizen_Android_Heavy";
                    break;
                case EnemyType.Turret:
                    name = "Denizen_Turret_Basic";
                    break;
                case EnemyType.HTurret:
                    name = "Denizen_Turret_Heavy";
                    break;
                case EnemyType.RTurret:
                    name = "Denizen_Turret_Rocket";
                    break;
                case EnemyType.GTurret:
                    name = "Denizen_GantryTurret";
                    break;
                case EnemyType.Drone:
                    name = "Denizen_Drone_Core";
                    break;
                case EnemyType.GDrone:
                    name = "Denizen_Drone_Gun";
                    break;
                case EnemyType.HDrone:
                    name = "Denizen_Drone_Heavy";
                    break;
            }
            if (name != "")
            {
                if (FindByName<GameObject>(CL_AssetManager.baseDatabase.denizenPrefabs, name, out enemy))
                {
                    return true;
                }
            }
            enemy = null;
            return false;
        }

        public static void AddPlacements(M_Level level)
        {
            if (!level) return;
            if (level.safeArea) return;
            Debug.Log(level.name);
            if (placements.TryGetValue(level.levelName, out List<EnemyPlacement> placement))
            {
                foreach (EnemyPlacement p in placement)
                {
                    if (UnityEngine.Random.Range(0f, 100f) > p.chance)
                        continue;
                    GameObject enemyPrefab = null;
                    if (!GetEnemy(p.type, out enemyPrefab))
                        continue;
                    switch (p.type) 
                    {
                        case EnemyType.LAndroid:
                            break;
                        case EnemyType.HAndroid:
                            break;
                        case EnemyType.Turret:
                            break;
                        case EnemyType.HTurret:
                            break;
                        case EnemyType.RTurret:
                            break;
                        case EnemyType.GTurret:
                            GameObject turret = Instantiate(enemyPrefab, level.transform.TransformPoint(p.position), Quaternion.Euler(p.rotation));
                            turret.transform.parent = level.transform;
                            if(turret.TryGetComponent<DEN_GantryTurret>(out DEN_GantryTurret gt))
                            {
                                GantryRestrictor gr = turret.AddComponent<GantryRestrictor>();
                                gr.restriction = p.gantryHeightRestriction;
                                gr.turret = gt;
                            }
                            break;
                        case EnemyType a when a is EnemyType.Drone or EnemyType.GDrone or EnemyType.HDrone:
                            break;
                    }
                }
            }
        }

        static float GetEffectiveChance(Vector4 chanceVector, string region)
        {
            Vector4 chance = new(chanceVector.x * (region == "core" || region == "nest" ? 0.5f : 1f), chanceVector.y * (region == "core" || region == "nest" ? 0.5f : 1f), chanceVector.z, chanceVector.w);
            float ascent = (CL_GameManager.GetPlayerTravelDistance() - chance.z) / (chance.w - chance.z);
            if (CL_GameManager.GetPlayerTravelDistance() < chance.z) return 0f;
            if (CL_GameManager.GetPlayerTravelDistance() > chance.w) return chance.y;
            return Mathf.Lerp(chance.x, chance.y, ascent);
        }

        static Vector4 DroneChance = new(40, 10, 50, 2500),
            GDroneChance = new(20, 40, 50, 2500),
            HDroneChance = new(10, 25, 500, 2500),
            LAndroidChance = new(20, 5, 50, 5000),
            HAndroidChance = new(5, 20, 750, 2500),
            TurretChance = new(20, 5, 50, 5000),
            HTurretChance =  new(5, 20, 750, 2500),
            RTurretChance = new(10, 30, 2500, 10000);

        static int minimumSpawnsPerLevel = 3,
            minimumSpawnsPerLevelPer200Meters = 1,
            maximumSpawnsPerLevel = 6,
            maximumSpawnsPerLevelPer1000Meters = 1,
            hardCap = 9;

        static LayerMask worldMask = 1081537;

        public static bool SpawnGrounded(Transform parent,Vector3 pos, float spawnChance, string region, out int spawned)
        {
            spawned = 0;
            if (Physics.Raycast(pos, Vector3.down, out RaycastHit hit, 10, worldMask))
            {
                if (Vector3.Dot(hit.normal, Vector3.up) < 0.9f)
                {
                    return false;
                }
                if (hit.transform.TryGetComponent<Rigidbody>(out Rigidbody rb) && !rb.isKinematic)
                {
                    return false;
                }
                if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(LAndroidChance, region))
                {
                    if (GetEnemy(EnemyType.LAndroid, out GameObject dronePrefab))
                    {
                        bool flag = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Vector3.forward;
                            switch (i)
                            {
                                case 0:
                                    dir = Vector3.right;
                                    break;
                                case 1:
                                    dir = Vector3.left;
                                    break;
                                case 2:
                                    dir = Vector3.back;
                                    break;
                            }
                            if (Physics.Raycast(hit.point + Vector3.up, dir, out RaycastHit hit3, 0.4f, worldMask))
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (!flag)
                        {
                            GameObject drone = Instantiate(dronePrefab, hit.point, Quaternion.identity);
                            drone.transform.parent = parent.transform;
                            spawnChance = 0;
                            if (Physics.Raycast(hit.point, Vector3.down, out RaycastHit hit2, 50, worldMask))
                            {
                                drone.transform.position = hit2.point + Vector3.up;
                            }
                            spawned++;
                        }
                    }
                }
                else if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(HAndroidChance, region))
                {
                    if (GetEnemy(EnemyType.HAndroid, out GameObject dronePrefab))
                    {
                        bool flag = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Vector3.forward;
                            switch (i)
                            {
                                case 0:
                                    dir = Vector3.right;
                                    break;
                                case 1:
                                    dir = Vector3.left;
                                    break;
                                case 2:
                                    dir = Vector3.back;
                                    break;
                            }
                            if (Physics.Raycast(hit.point + Vector3.up, dir, out RaycastHit hit3, 0.5f, worldMask))
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (!flag)
                        {
                            GameObject drone = Instantiate(dronePrefab, hit.point, Quaternion.identity);
                            drone.transform.parent = parent.transform;
                            spawnChance = 0;
                            if (Physics.Raycast(hit.point, Vector3.down, out RaycastHit hit2, 50, worldMask))
                            {
                                drone.transform.position = hit2.point + Vector3.up * 2;
                            }
                            spawned++;
                        }
                    }
                }

                if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(TurretChance, region))
                {
                    if (GetEnemy(EnemyType.Turret, out GameObject dronePrefab))
                    {
                        bool flag = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Vector3.forward;
                            switch (i)
                            {
                                case 0:
                                    dir = Vector3.right;
                                    break;
                                case 1:
                                    dir = Vector3.left;
                                    break;
                                case 2:
                                    dir = Vector3.back;
                                    break;
                            }
                            if (Physics.Raycast(hit.point + Vector3.up, dir, out RaycastHit hit3, 0.33f, worldMask))
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (!flag)
                        {
                            GameObject drone = Instantiate(dronePrefab, hit.point, Quaternion.identity);
                            drone.transform.parent = parent.transform;
                            spawnChance = 0;
                            if (Physics.Raycast(hit.point, Vector3.down, out RaycastHit hit2, 50, worldMask))
                            {
                                drone.transform.position = hit2.point + Vector3.up;
                            }
                            spawned++;
                        }
                    }
                }
                else if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(HTurretChance, region))
                {
                    if (GetEnemy(EnemyType.HTurret, out GameObject dronePrefab))
                    {
                        bool flag = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Vector3.forward;
                            switch (i)
                            {
                                case 0:
                                    dir = Vector3.right;
                                    break;
                                case 1:
                                    dir = Vector3.left;
                                    break;
                                case 2:
                                    dir = Vector3.back;
                                    break;
                            }
                            if (Physics.Raycast(hit.point + Vector3.up, dir, out RaycastHit hit3, 0.5f, worldMask))
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (!flag)
                        {
                            GameObject drone = Instantiate(dronePrefab, hit.point, Quaternion.identity);
                            drone.transform.parent = parent.transform;
                            spawnChance = 0;
                            if (Physics.Raycast(hit.point, Vector3.down, out RaycastHit hit2, 50, worldMask))
                            {
                                drone.transform.position = hit2.point + Vector3.up * 1.1f;
                            }
                            spawned++;
                        }
                    }
                }
                else if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(RTurretChance, region))
                {
                    if (GetEnemy(EnemyType.RTurret, out GameObject dronePrefab))
                    {
                        bool flag = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Vector3.forward;
                            switch (i)
                            {
                                case 0:
                                    dir = Vector3.right;
                                    break;
                                case 1:
                                    dir = Vector3.left;
                                    break;
                                case 2:
                                    dir = Vector3.back;
                                    break;
                            }
                            if (Physics.Raycast(hit.point + Vector3.up, dir, out RaycastHit hit3, 0.5f, worldMask))
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (flag)
                        {
                            GameObject drone = Instantiate(dronePrefab, hit.point, Quaternion.identity);
                            drone.transform.parent = parent.transform;
                            spawnChance = 0;
                            if (Physics.Raycast(hit.point, Vector3.down, out RaycastHit hit2, 50, worldMask))
                            {
                                drone.transform.position = hit2.point + Vector3.up * 1.1f;
                            }
                            spawned++;
                        }
                    }
                }
            }
            if (spawned > 0)
            {
                return true;
            }
            return false;
        }

        static bool CheckEnemiesSpawned(int enemiesSpawned, M_Level level)
        {
            if (enemiesSpawned >= Mathf.Clamp(
                        minimumSpawnsPerLevel +
                        (minimumSpawnsPerLevelPer200Meters * Mathf.Floor(CL_GameManager.GetPlayerTravelDistance() * 0.01f * 0.5f))
                        , 0, Mathf.Min(hardCap,
                            maximumSpawnsPerLevel + (maximumSpawnsPerLevelPer1000Meters * Mathf.Floor(CL_GameManager.GetPlayerTravelDistance() * 0.001f))
                        ) * (level.region.regionName == "nest" ? 0.5f : (level.region.regionName == "core" ? 0.33f : 1f))
                                )) return true;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(M_Level), nameof(M_Level.OnLevelActivate))]
        public static void TryModify(M_Level __instance)
        {
            if (player != null && player.HasPerk("bind_androids"))
            {
                M_Level level = __instance;

                string[] introLevels = new[] { "M1_Silos_Intro_01", "M1_Silos_Cold_Intro_01" };

                if (introLevels.Contains(level.levelName))
                {
                    GameObject item = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Crossbow").gameObject, level.transform.position, level.transform.rotation);
                    item.transform.parent = level.transform;
                    item.transform.localPosition = new(-1.4365f, 0.5198f+0.1f, -4.8501f);
                    item.transform.localEulerAngles = new(359.9811f, 349.2492f, 180.0172f);
                    item.GetComponent<Rigidbody>().isKinematic = false;
                    for (int i = 0; i < 2; i++)
                    {
                        GameObject item2 = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Piton").gameObject, level.transform.position, level.transform.rotation);
                        item2.transform.parent = level.transform;
                        item2.transform.localPosition = new(-1.4365f, 0.5198f + 0.2f * (1 + i), -4.8501f);
                        item2.transform.localEulerAngles = new(UnityEngine.Random.Range(-180f, 180f), UnityEngine.Random.Range(-180f, 180f), UnityEngine.Random.Range(-180f, 180f));
                        item2.GetComponent<Rigidbody>().isKinematic = false;
                    }
                    return;
                }

                if (level.safeArea) return;
                if (level.levelName == "M5_Nest_Trough_Ending_01") return;
                if (level.levelName == "M5_Nest_EndEscape_01") return;
                if (level.subRegion != null && level.subRegion.subregionName.Contains("feedingtrough")) return;
                if (level.subRegion != null && level.subRegion.subregionName.Contains("pipeworkszeta")) return;
                List<UT_Locator> locators = level.GetComponentsInChildren<UT_Locator>(true).ToList();
                List<Item_Object> items = level.GetComponentsInChildren<Item_Object>(true).ToList();

                List<UT_Locator> usedLocators = new();
                List<Item_Object> usedItems = new();

                float spawnChance = 0f;
                int enemiesSpawned = 0;
                int tries = 5;
            SpawnEnemies:
                tries--;
                if (locators != null)
                {
                    if (locators.Count > 0)
                    {
                        foreach (UT_Locator locator in locators)
                        {
                            if (CheckEnemiesSpawned(enemiesSpawned, level)) break;

                            //Debug.Log($"{level.levelName}:{GetEffectiveChance(DroneChance, level.region.regionName)},{GetEffectiveChance(GDroneChance, level.region.regionName)},{GetEffectiveChance(HDroneChance, level.region.regionName)}");
                            if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(DroneChance, level.region.regionName))
                            {
                                if (GetEnemy(EnemyType.Drone, out GameObject dronePrefab))
                                {
                                    GameObject drone = Instantiate(dronePrefab, locator.transform.position, Quaternion.identity);
                                    drone.transform.parent = level.transform;
                                    spawnChance = 0;
                                    enemiesSpawned++;
                                    usedLocators.Add(locator);
                                }
                            }
                            else if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(GDroneChance, level.region.regionName))
                            {
                                if (GetEnemy(EnemyType.GDrone, out GameObject dronePrefab))
                                {
                                    GameObject drone = Instantiate(dronePrefab, locator.transform.position, Quaternion.identity);
                                    drone.transform.parent = level.transform;
                                    spawnChance = 0;
                                    enemiesSpawned++;
                                    usedLocators.Add(locator);
                                }
                            }
                            else if (UnityEngine.Random.Range(0, 100f - spawnChance) < GetEffectiveChance(HDroneChance, level.region.regionName))
                            {
                                if (GetEnemy(EnemyType.HDrone, out GameObject dronePrefab))
                                {
                                    GameObject drone = Instantiate(dronePrefab, locator.transform.position, Quaternion.identity);
                                    drone.transform.parent = level.transform;
                                    spawnChance = 0;
                                    enemiesSpawned++;
                                    usedLocators.Add(locator);
                                }
                            }
                            spawnChance += 10f;
                        }
                        if (usedLocators.Count > 0)
                        {
                            foreach (UT_Locator locator in usedLocators) if (locators.Contains(locator)) locators.Remove(locator);
                        }
                    }
                }

                if (items != null)
                {
                    if (items.Count > 0)
                    {
                        foreach (Item_Object item in items)
                        {
                            if (CheckEnemiesSpawned(enemiesSpawned, level)) break;

                            bool active = item.gameObject.activeSelf;
                            item.gameObject.SetActive(false);
                            if (!SpawnGrounded(level.transform, item.transform.position, spawnChance, level.region.regionName, out int spawned))
                            {
                                spawnChance += 10f;
                            }
                            else
                            {
                                enemiesSpawned += spawned;
                                spawnChance = 0f;
                                usedItems.Add(item);
                            }
                            item.gameObject.SetActive(active);
                        }
                        if (usedItems.Count > 0)
                        {
                            foreach (Item_Object item in usedItems) if (usedItems.Contains(item)) usedItems.Remove(item);
                        }
                    }
                }
                if (!CheckEnemiesSpawned(enemiesSpawned, level)) {
                    if (items.Count <= 0)
                    {
                        locators = level.GetComponentsInChildren<UT_Locator>(true).ToList();
                        items = level.GetComponentsInChildren<Item_Object>(true).ToList();

                        usedLocators = new();
                        usedItems = new();
                    }
                    if (tries > 0)
                        goto SpawnEnemies;
                }
                AddPlacements(level);
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ItemExecutionModule_PerkAdder), nameof(ItemExecutionModule_PerkAdder.Activate))]
        public static bool Nope(ItemExecutionModule_PerkAdder __instance)
        {
            if (!__instance.hasActivated)
            {
                foreach (Perk perk in __instance.GetPerks)
                {
                    if (perk.id == "Perk_Item_Heavy" && player.HasPerk("perk_gorilla")) continue;
                    int count = ENT_Player.GetInventory().GetItemsByPrefab(__instance.item.prefabName, !__instance.excludeInHand, true).Count;
                    Debug.Log("Activating Item! " + count.ToString());
                    if (ENT_Player.GetPlayer().HasPerk(perk.id))
                    {
                        ENT_Player.GetPlayer().GetPerk(perk.id).SetStackAmount(count);
                    }
                    else
                    {
                        ENT_Player.GetPlayer().AddPerk(perk, count, true);
                    }
                }
                __instance.hasActivated = true;
            }
            return false;
        }
        [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.CalculateItemWeight))]
        public static bool LightMachinegun(Inventory __instance, ref Item item, ref float __result)
        {
            if (item.prefabName == "Item_Machinegun" && player.HasPerk("perk_gorilla"))
            {
                __result = 2;
                return false;
            }
            return true;
        }

        static IEnumerator RefreshGorillaStatus()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            if (player.HasPerk("perk_gorilla"))
            {
                player.inventory.CalculateEncumberance();
                if (player.HasPerk("Perk_Item_Heavy"))
                {
                    player.RemovePerk("Perk_Item_Heavy");
                }
                CL_GameManager.gMan.allowScores = false;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ENT_Player), nameof(ENT_Player.AddPerk))]
        public static void MakeSureShitGetsUpdated(ENT_Player __instance, ref Perk perk)
        {
            __instance.StartCoroutine(RefreshGorillaStatus());
        }
    }

    [HarmonyPatch]
    public class LevelPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(M_Level), nameof(M_Level.OnLevelActivate))]
        public static void OnLoad(M_Level __instance)
        {
            if (__instance.levelName == "MX_Playground" && CL_GameManager.gamemode.name == "GM_Level_Tester") ModifyPlayground(__instance.gameObject);
            if (player.HasPerk("Perk_Rho_Blessing_Judgement_RebarGun") && __instance.levelName == "Campaign_Interlude_Diver_To_Nest_Intro_01")
            {
            }
            if (customLevels.ContainsKey(__instance.levelName))
            {
                CL_GameManager.gMan.allowScores = false;
            }
        }
        [HarmonyPrefix, HarmonyPatch(typeof(CL_GameManager), nameof(CL_GameManager.LoadIn))]
        public static void ReEnableScores(CL_GameManager __instance)
        {
            foreach (KeyValuePair<string, ConfigEntry<bool>> kvp in configs)
                CL_GameManager.SetGameFlag("eveD.RebarGun."+kvp.Key, kvp.Value.Value, "", true, false);
            if (player != null) 
            {
                foreach (KeyValuePair<string, Perk> kvp in customPerks)
                    if (player.HasPerk(kvp.Value.id))
                        return;
                if (Inventory.instance?.HasItemWithTag("eveD.RebarGun.Item") == true)
                    return;
            }
            __instance.allowScores = true;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DEN_Pseudopod), nameof(DEN_Pseudopod.OnEnable))]
        [HarmonyPatch(typeof(DEN_Pseudopod), nameof(DEN_Pseudopod.OnDisable))]
        public static bool Nope(DEN_Pseudopod __instance)
        {
            if (CL_GameManager.gMan == null) return false;
            return true;
        }
    }

    [HarmonyPatch]
    public class PerkPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(PerkModule_Flight), nameof(PerkModule_Flight.OnDestroy))]
        public static void ShutUp(PerkModule_Flight __instance)
        {
            if (__instance.flightEffectAudioSource)
            {
                __instance.flightEffectAudioSource.volume = 0;
                __instance.flightEffectAudioSourceVolume = 0;
            }
        }
        [HarmonyPrefix, HarmonyPatch(typeof(ENV_RhoAltar), nameof(ENV_RhoAltar.Start))]
        public static void AddJudgement(ENV_RhoAltar __instance)
        {
            if (!configs["AllowCustomPerks"].Value) return;
            ENV_RhoAltar.SacrificeReward r = new();
            ENV_RhoAltar.SacrificeReward r1 = __instance.rewards.Find(x => x.name == "Artifact Reward");
            r.name = "Ultimate Reward";
            r.value = 40;
            r.tradeEvent = new();
            r.tradeEvent.m_PersistentCalls.m_Calls = new() { r1.tradeEvent.m_PersistentCalls.m_Calls[2], r1.tradeEvent.m_PersistentCalls.m_Calls[1] };
            r.tradeEvent.AddListener(() => { player.AddPerk(customPerks["Judgement"]); CL_GameManager.gMan.allowScores = false; __instance.gameObject.SetActive(false); });
            r.paymentObject = new();
            r.paymentPerk = new();
            r.rewardType = ENV_RhoAltar.SacrificeReward.RewardType.perk;
            r.spawnTable = null;
            r.sessionEvents = new();
            r.allowInIK = false;

            __instance.rewards.Add(r);
        }
    }

    [HarmonyPatch]
    public class RoachPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(HandItemAttachment_MotherlyPet), nameof(HandItemAttachment_MotherlyPet.CanPet))]
        public static bool Nah(HandItemAttachment_MotherlyPet __instance, ref bool __result)
        {
            if (__instance.handItem?.item?.itemName != "Trinket_Woolly") return true;
            __result = !__instance.petting;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(UT_AudioClipHandler.AudioSet), nameof(UT_AudioClipHandler.AudioSet.PlaySubtitle))]
        [HarmonyPatch(new Type[] { typeof(string), typeof(AudioSource) })]
        public static bool WhyDoIHaveToDoThis(UT_AudioClipHandler.AudioSet __instance)
        {
            if(__instance.handler)
                if (__instance.handler.TryGetComponent<Item_Object>(out Item_Object obj) && obj.itemData.itemName == "Trinket_Woolly")
                    return false;
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Item_Object), nameof(Item_Object.OnHover))]
        public static bool FuckYou(Item_Object __instance)
        {
            if (customItems.ContainsKey(__instance.itemData.itemName) && __instance.itemData.HasTag("trinket"))
            {
                CL_UIManager.instance.SetDescription(customTrinkets[__instance.itemData.itemName].description);
                return false;
            }
            return true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(DEN_BasicDenizen), nameof(DEN_BasicDenizen.Kill))]
        public static void FuckYou2(DEN_Hopper_Thief __instance)
        {
            if (__instance.TryGetComponent<Item_Object>(out Item_Object item))
            {
                if (item.itemData.itemName == "Trinket_Woolly" && item.canPickup)
                {
                    player.AddPerk(customPerks["Perk_Sins"], 1, true, null);
                    item.canPickup = false;
                }
            }
        }
    }
}
