using System.Collections.Generic;
using UnityEngine;
using static WKRebarGun.MainCode;

namespace WKRebarGun.Scripts.Mods
{
    public class PerkModule_Flight_RG : PerkModule
    {
        public float getbuff(string id)
        {
            return player.curBuffs.GetBuff(id);
        }

        public float stamMult
        {
            get
            {
                return 
                (
                    (
                        (1f + getbuff("addStamina"))
                        /
                        (1f + getbuff("divideStamina"))
                    )
                    *
                    (
                        1f + getbuff("addGripStrength")
                    )
                    /
                    (
                        1f + getbuff("limitGripStrength")
                    )
                );
            }
        }

        public override void Initialize(Perk p, bool firstTime)
        {
            base.Initialize(p, firstTime);
            if (this.buff.id != "")
            {
                this.currentBuff = this.perk.player.curBuffs.GetBuffContainer(this.buff.id);
            }
            if (this.debuff.id != "")
            {
                this.currentDebuff = this.perk.player.curBuffs.GetBuffContainer(this.debuff.id);
            }
            if (this.currentBuff == null)
            {
                this.perk.player.curBuffs.AddBuff(this.buff);
                this.currentBuff = this.perk.player.curBuffs.GetBuffContainer(this.buff.id);
            }
            if (this.currentDebuff == null)
            {
                this.perk.player.curBuffs.AddBuff(this.debuff);
                this.currentDebuff = this.perk.player.curBuffs.GetBuffContainer(this.debuff.id);
            }
            BuffContainer.Buff buff = new BuffContainer.Buff();
            buff.id = "flight";
            buff.amount = 1f;
            buff.maxAmount = 1f;
            this.currentBuff.buffs.Add(buff);
            this.currentBuff.SetMultiplier(1f * this.buffMultiplier);
            this.currentDebuff.SetMultiplier(1f * this.debuffMultiplier);
            if (this.flightEffectPrefab != null)
            {
                this.spawnedEffectObject = Object.Instantiate<GameObject>(this.flightEffectPrefab, null);
                this.flightEffectAnimator = this.spawnedEffectObject.GetComponent<Animator>();
                this.flightEffectAudioSource = this.spawnedEffectObject.GetComponent<AudioSource>();
                if (this.flightEffectAudioSource != null)
                {
                    this.flightEffectAudioSourceVolume = this.flightEffectAudioSource.volume;
                }
            }
            this.handEffectModule.Initialize(p, firstTime);

            player.Damage(Damageable.DamageInfo.CreateDamageInfo(1f, "nonlethal"));
            player.SplatterScreenBlood(3);

            Vector3 position = player.transform.position;
            List<Item> list = new List<Item>();
            list.AddRange(Inventory.instance.bagItems);
            foreach (Inventory.Pouch pouch in Inventory.instance.pouches)
            {
                list.AddRange(pouch.pouchItems);
            }
            foreach (Item item in list)
            {
                if (!item.HasTagInList(new() { 
                    "scissors", "artifact", "trinket", "peripheral", "note", "paper", "disk", "powercell", "fuelcell",
                    "Scissors", "Required", "Handhold", "Button", "HoldButton", "Insert", "Artifact", "Trinket", "Peripheral", "Prop" }))
                {
                    Inventory.instance.DropItemIntoWorld(item, position, true);
                }
            }
        }

        // Token: 0x06000B9D RID: 2973 RVA: 0x0005EA59 File Offset: 0x0005CC59
        public override void OnDestroy(Perk p)
        {
            this.perk.player.curBuffs.RemoveBuffContainer(this.buff.id);
            this.handEffectModule.OnDestroy(p);
            base.OnDestroy(p);
        }

        float damageRes
        {
            get
            {
                return (getbuff("damageResist") == 0 ? 1 : getbuff("damageResist"));
            }
        }

        // Token: 0x06000B9E RID: 2974 RVA: 0x0005EA90 File Offset: 0x0005CC90
        public override void Update()
        {
            if(!CL_GameManager.HasActiveFlag("scissors-severed"))
                CL_GameManager.SetGameFlag("scissors-severed", true, "", true, false);

            base.Update();
            this.handEffectModule.Update();
            bool flag = this.isFlying;
            bool flag2 = false;
            bool flag3 = false;
            if (this.spawnedEffectObject != null)
            {
                this.spawnedEffectObject.transform.position = ENT_Player.GetPlayer().cam.transform.position;
                this.spawnedEffectObject.transform.rotation = ENT_Player.GetPlayer().cam.transform.rotation;
            }
            foreach (ENT_Player.Hand hand in this.perk.player.hands)
            {
                if (hand.GetGripStrength() > this.stopFlyStamina * Mathf.Min(1f, stamMult))
                {
                    flag2 = true;
                }
                if (hand.GetGripStrength() > this.minimumStamina * Mathf.Min(1f, stamMult))
                {
                    flag3 = true;
                }
            }
            if (player.health < this.flightDamageRate)
            {
                flag2 = false;
                flag3 = false;
            }
            if (InputManager.GetButton("Jump").Pressed)
            {
                this.holdTimer = Mathf.Min(this.holdTimer + Time.deltaTime, this.flightBuildupTime);
            }
            else
            {
                this.holdTimer = Mathf.Max(this.holdTimer - Time.deltaTime, 0f);
            }
            if (InputManager.GetButton("Jump").Pressed && !OS_Manager.IsAnyComputerInUse() && !this.perk.player.IsMoveLocked() && !this.perk.player.noclip && flag2)
            {
                if (this.holdTimer >= this.flightBuildupTime && (flag3 || this.isFlying))
                {
                    Vector3 vector = Vector3.zero;
                    if (this.flightTime > this.flightStartTime)
                    {
                        vector += this.perk.player.cam.transform.forward * this.flySpeed * Time.deltaTime;
                        vector += this.perk.player.cam.transform.up * (Mathf.Sin(Time.time * this.ySinFrequency + this.ySinOffset) * this.ySinAmplitude) * Time.deltaTime;
                        this.perk.player.DamageGripStrength(this.flightStaminaDrainRate * Time.deltaTime, false);
                        //this.perk.player.Damage(Damageable.DamageInfo.CreateDamageInfo(this.flightDamageRate * Time.deltaTime * damageRes, this.flightDamageType, new List<string> { "NoEffects" }, null));
                        this.perk.player.health -= this.flightDamageRate * Time.deltaTime;
                    }
                    else
                    {
                        this.perk.player.DamageGripStrength(this.flightStaminaDrainRate * Time.deltaTime * 0.5f, false);
                        //this.perk.player.Damage(Damageable.DamageInfo.CreateDamageInfo(this.flightDamageRate * Time.deltaTime * 0.5f * damageRes, this.flightDamageType, new List<string> { "NoEffects" }, null));
                        this.perk.player.health -= this.flightDamageRate * Time.deltaTime;
                    }
                    if (!this.isFlying)
                    {
                        vector += Vector3.up * this.initialUpwardsBoost;
                        AudioManager.PlaySound(this.flightStartClip, this.perk.player.transform, 0.4f, 1f, 1f, false, 1f, null, "");
                    }
                    this.perk.player.AddForce(vector, "");
                    this.isFlying = true;
                }
            }
            else if (!flag2 && this.isFlying)
            {
                this.perk.player.DamageGripStrength(3f, false);
                this.perk.player.Damage(Damageable.DamageInfo.CreateDamageInfo(0f, "rho"));
                this.perk.player.health -= 0.5f;
                this.isFlying = false;
            }
            else
            {
                this.isFlying = false;
            }
            if (InputManager.GetButton("Jump").Up)
            {
                this.isFlying = false;
            }
            if (this.isFlying)
            {
                this.flightTime += Time.deltaTime;
                this.currentBuff.multiplier = 1f;
                this.debuffMultiplier = Mathf.Lerp(this.debuffMultiplier, 1f, Time.deltaTime * 0.5f);
                this.currentDebuff.multiplier = 0f;
                this.handEffectModule.active = true;
                if (this.flightEffectAnimator != null)
                {
                    this.flightEffectAnimator.SetBool("Flying", true);
                }
                if (this.flightEffectAudioSource != null)
                {
                    this.flightEffectAudioSource.volume = Mathf.Lerp(this.flightEffectAudioSource.volume, this.flightEffectAudioSourceVolume, Time.deltaTime * 2f);
                    return;
                }
            }
            else
            {
                this.flightTime = 0f;
                if (flag)
                {
                    AudioManager.PlaySound(this.flightEndClip, this.perk.player.transform, 0.4f, 1f, 1f, false, 1f, null, "");
                }
                this.currentBuff.multiplier = 0f;
                this.debuffMultiplier = Mathf.Lerp(this.debuffMultiplier, 0f, Time.deltaTime * this.debuffMultiplierDecayRate);
                this.currentDebuff.multiplier = this.debuffMultiplierCurve.Evaluate(this.debuffMultiplier);
                this.handEffectModule.active = false;
                if (this.flightEffectAnimator != null)
                {
                    this.flightEffectAnimator.SetBool("Flying", false);
                }
                if (this.flightEffectAudioSource != null)
                {
                    this.flightEffectAudioSource.volume = Mathf.Lerp(this.flightEffectAudioSource.volume, 0f, Time.deltaTime * 2f);
                }
            }
        }
        public BuffContainer buff;

        public BuffContainer debuff;

        public AnimationCurve debuffMultiplierCurve;

        public float debuffMultiplierDecayRate = 0.25f;

        public float flightBuildupTime = 0.5f;

        public float flightStartTime = 0.5f;

        public float flightStaminaDrainRate = 1f;

        public float flightDamageRate = 0.5f;

        public string flightDamageType = "";

        public float initialUpwardsBoost = 1f;

        public float minimumStamina = 2f;

        public float stopFlyStamina = 2f;

        public float holdTimer;

        public float flySpeed = 1f;

        public float ySinFrequency = 1f;

        public float ySinAmplitude;

        public float ySinOffset;

        public float buffMultiplier;

        public float debuffMultiplier;

        public BuffContainer currentBuff;

        public BuffContainer currentDebuff;

        [SerializeReference]
        public PerkModule_HandEffect handEffectModule;

        public GameObject flightEffectPrefab;

        public GameObject spawnedEffectObject;

        public Animator flightEffectAnimator;

        public AudioSource flightEffectAudioSource;

        public float flightEffectAudioSourceVolume = 1f;

        public AudioClip flightStartClip;

        public AudioClip flightEndClip;

        public bool isFlying;

        public float flightTime;
    }
}
