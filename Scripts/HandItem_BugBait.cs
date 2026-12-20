using DitzelGames.FastIK;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static WKRebarGun.MainCode;

namespace WKRebarGun
{
    public class HandItem_BugBait : HandItem
    {
        GameObject moth;
        List<AudioSource> mothAuds;
        List<float> mothAudVolumes = new();
        Transform slubroot;
        public ItemExecutionModule_RechargeAmount module
        {
            get
            {
                return (ItemExecutionModule_RechargeAmount)this.item.executionModules[0];
            }
        }
        SpriteRenderer meatSprite;
        Sprite[] sprites = new Sprite[2];

        public override void Start()
        {
            base.Start();
            slubroot = transform.Find("Root_Placement/Slub_Hands_AnimRoot/Slub_Root");
            slubroot.gameObject.SetActive(false);
            Destroy(GetComponent<UT_RandomTimer>());
            Destroy(GetComponent<UT_HeightCheck>());
            Destroy(GetComponent<UT_AchievementSetter>());
            Destroy(GetComponent<UT_ScoreSetter>());
            GetComponent<UT_EventController>().eventDictionary.Clear();
            GetComponent<UT_EventController>().events.Clear();

            if (anim == null)
            {
                anim = GetComponent<Animator>();
            }
            if (sway == null)
            {
                sway = GetComponent<ViewSway>();
            }

            moth = Instantiate(CL_AssetManager.GetAssetGameObject("Denizen_Moth"), null);
            mothAuds = moth.GetComponentsInChildren<AudioSource>().ToList();
            foreach (AudioSource src in mothAuds)
            {
                mothAudVolumes.Add(src.volume);
            }
            Destroy(moth.GetComponent<DEN_BasicDenizen_Flier>());
            Destroy(moth.GetComponent<Rigidbody>());
            Destroy(moth.GetComponent<CL_Handhold>());
            Destroy(moth.GetComponent<ObjectTagger>());
            Destroy(moth.GetComponent<SphereCollider>());

            meatSprite = Instantiate(CL_AssetManager.GetItemObjectPrefab("Item_Food_Meat").itemData.handItemAsset.transform.Find("Root_offset/ItemHands Sprite/ItemHands Item"), slubroot.parent).GetComponent<SpriteRenderer>();
            meatSprite.transform.localEulerAngles = new(0, 0, 11);
            meatSprite.transform.localScale = Vector3.one;
            meatSprite.sortingOrder = -9;

            sprites = new Sprite[]
            {
                FetchFromBundle<Sprite>("Sprites/bait/idle.png"),
                FetchFromBundle<Sprite>("Sprites/bait/using.png")
            };

            slubroot.parent.Find("Slub_Hands/Slub_Fingers").GetComponent<SpriteRenderer>().sortingOrder = -8;
        }

        public override void OnEnable()
        {
            module.chargeWhenInHand = true;
            base.OnEnable();
        }
        public void OnDisable()
        {
            module.chargeWhenInHand = false;
            module.charging = true;
            if (!player.infiniteStamina)
                module.rechargeRate = 0.5f;
        }

        public void OnDestroy()
        {
            module.chargeWhenInHand = false;
            module.charging = true;
            if (!player.infiniteStamina)
                module.rechargeRate = 0.5f;
            Destroy(moth);
        }

        bool beingUsed;

        float stamina
        {
            get
            {
                float f = 0;
                float.TryParse(this.item.GetFirstDataStringByType("mothStam", false), out f);
                return f;
            }
        }

        float minRecoveryStamina = 5f;

        public override void Use()
        {
            base.Use();
            if (CL_GameManager.gMan)
            {
                CL_GameManager.gMan.allowScores = false;
            }
            if (stamina <= minRecoveryStamina) return;
            beingUsed = true;
        }

        public override void StopUse()
        {
            base.StopUse();
            beingUsed = false;
        }

        float t = 0;

        public override void Update()
        {
            base.Update();
            if (t < 0.11f)
            {
                meatSprite.transform.localPosition = new(0.18f, 0.14f, 0);
            }
            if (t >= 0.11f && t < 0.4f)
            {
                meatSprite.transform.localPosition = new(0.2366f, 0.0782f, 0);
            }
            if(t >= 0.4f)
            {
                meatSprite.transform.localPosition = new(0.11f, 0.22f, 0);
            }
            if(stamina > minRecoveryStamina)
                meatSprite.color = Color.Lerp(meatSprite.color, Color.Lerp(Color.red, new Color(1, 0.6f, 1, 1), (stamina-minRecoveryStamina) / module.maxCharge), 0.1f);
            else
                meatSprite.color = Color.Lerp(meatSprite.color, new((float)Math.Sin(stamina*360f/module.rechargeRate), 0, 0, 1f), 0.1f);
            meatSprite.sprite = t >= 0.25f ? sprites[1] : sprites[0];
            if (beingUsed && stamina > 0)
            {
                t += t > 0.4f ? Time.deltaTime * (0.6f-t)/0.6f : Time.deltaTime;
                t = Mathf.Min(t, 0.6f);
                if(!player.infiniteStamina)
                    module.rechargeRate = -1f;
                Vector3 dir = player.cam.transform.forward;
                dir = new(dir.x * 0.75f, dir.y, dir.z * 0.75f);
                dir *= 8f;
                List<float> mults = new();
                if(DEN_Face.faceInstances != null && DEN_Face.faceInstances.Count > 0)
                {
                    DEN_Face prim = null;
                    foreach (DEN_Face face in DEN_Face.faceInstances)
                    {
                        if (face.isPrimary)
                        {
                            prim = face;
                        }
                    }
                    mults.Add(prim.GetAggression());
                }
                if (DEN_DeathFloor.instance)
                {
                    mults.Add(DEN_DeathFloor.instance.speed);
                }
                if (DEN_Hunter.activeHunters != null && DEN_Hunter.activeHunters.Count > 0)
                {
                    DEN_Hunter prim = null;
                    foreach (DEN_Hunter face in DEN_Hunter.activeHunters)
                    {
                        if (face.isPrimary)
                        {
                            prim = face;
                        }
                    }
                    mults.Add(prim.curSpeed / prim.startSpeed);
                }
                dir *= Mathf.Max(1f,Mathf.Max(mults.ToArray()));
                player.AddForce((-player.GetTrueVelocity() + dir)*Time.deltaTime, "moth");
            }
            else
            {
                if (beingUsed)
                {
                    StopUse();
                }
                if (!player.infiniteStamina)
                    module.rechargeRate = 0.5f;
                t -= Time.deltaTime;
                t = Mathf.Max(t, 0f);
            }
            if (player.infiniteStamina)
                module.rechargeRate = 99f;
            moth.transform.position = Vector3.Lerp(player.transform.position+Vector3.up*5f, slubroot.transform.position, t/0.6f);
            moth.transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one*1.5f, t/0.6f);
            moth.transform.forward = Vector3.Lerp(moth.transform.forward, Vector3.ProjectOnPlane(player.cam.transform.forward, Vector3.up).normalized, 0.1f);
            foreach (AudioSource aud in mothAuds)
            {
                aud.volume = Mathf.Lerp(0f, 1f, t / 0.6f) * mothAudVolumes[mothAuds.IndexOf(aud)];
            }
            Vector3 vec = transform.InverseTransformDirection(Vector3.up * t);
            vec = new(vec.x * 0.5f, vec.y, vec.z * 0.5f);
            sway.offset = vec;
            anim.PlayInFixedTime("Slub_Squish", 0, t);
        }

        public override void RemoveItem()
        {

        }
    }
}
