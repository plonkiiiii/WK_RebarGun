using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;
using static UnityEngine.Object;
using static WKRebarGun.MainCode;

namespace WKRebarGun.Scripts.Mods
{
    public class ItemExecutionModule_Denizen_Eater_RG : ItemExecutionModule
    {
        // Token: 0x0600106E RID: 4206 RVA: 0x0007F264 File Offset: 0x0007D464
        public override ItemExecutionModule GetCopy()
        {
            return new ItemExecutionModule_Denizen_Eater_RG
            {
                active = this.active,
                speed = this.speed,
                wanderAmount = this.wanderAmount,
                wanderRate = this.wanderRate,
                wanderTarget = Vector3.forward,
                eatRate = this.eatRate,
                foodTags = this.foodTags,
                eatTimer = this.eatTimer,
                eatSounds = this.eatSounds,
                barkSounds = this.barkSounds,
                happySounds = this.happySounds,
                domesticationHungerTimer = this.domesticationHungerTimer,
                hungerSounds = this.hungerSounds,
                injectedSounds = this.injectedSounds,
                playChance = this.playChance,
                foodEatStat = this.foodEatStat,
                barkRate = this.barkRate,
                explosivePrefab = this.explosivePrefab,
                foodThreshold = this.foodThreshold,
                sleepLength = this.sleepLength,
                sleepTime = this.sleepTime,
            };
        }

        // Token: 0x0600106F RID: 4207 RVA: 0x0007F3CC File Offset: 0x0007D5CC
        public override void OnPickup()
        {
            base.OnPickup();
            this.sleepTime = 0f;
        }

        public static ItemExecutionModule_Denizen_Eater_RG instance;

        // Token: 0x06001070 RID: 4208 RVA: 0x0007F40C File Offset: 0x0007D60C
        public override void Initialize(Item i)
        {
            base.Initialize(i);
            instance = this;
            Transform transform = this.item.GetDropObject(true).transform;
            this.denizenAnimator = transform.GetComponentInChildren<Animator>();
            this.skinnedMeshRenderer = transform.GetComponentInChildren<SkinnedMeshRenderer>();
            DisableScore();
        }

        public float sleepTime { get; private set; } = 0f;
        public float sleepLength = 30f;
        public bool sleeping
        {
            get
            {
                return this.sleepTime > 0f;
            }
        }

        public float hunger
        {
            get
            {
                float num;
                float.TryParse(this.item.GetFirstDataStringByType("hunger", false), out num);
                return num;
            }
        }

        public bool dead;

        // Token: 0x06001071 RID: 4209 RVA: 0x0007F478 File Offset: 0x0007D678
        public override void Execute()
        {
            base.Execute();
            if (dead)
            {
                return;
            }
            int.TryParse(this.item.GetFirstDataStringByType("foodeaten", false), out this.foodEaten);
            bool flag = this.item.InInventory();
            if (player.HasPerk("Perk_Trinket_Woolly"))
            {
                Perk perk = player.GetPerk("Perk_Trinket_Woolly");
                perk.barValue = 1 - (hunger / domesticationHungerTimer);
            }
            if (!player.HasPerk("Perk_Trinket_Woolly")) 
                player.AddPerk(customPerks["Perk_Trinket_Woolly"], 1, false);

            Denizen denizen;
            if (this.sleeping)
            {
                this.sleepTime -= Time.deltaTime;
                if (this.denizenAnimator)
                {
                    if (this.sleepLength - this.sleepTime < 1f)
                    {
                        this.denizenAnimator.PlayInFixedTime("Flip_Start", 0, (this.sleepLength - this.sleepTime) % this.denizenAnimator.GetCurrentAnimatorStateInfo(0).length);
                    }
                    else
                    {
                        if (this.sleepLength - this.sleepTime > this.sleepLength - 1)
                        {
                            this.denizenAnimator.PlayInFixedTime("Flip_Start 0", 0, ((this.sleepLength - this.sleepTime) - (this.sleepLength - 1)) % this.denizenAnimator.GetCurrentAnimatorStateInfo(0).length);
                        }
                        else
                        {
                            this.denizenAnimator.PlayInFixedTime("Flip_Playidle", 0, (this.sleepTime * 0.25f) % this.denizenAnimator.GetCurrentAnimatorStateInfo(0).length);
                        }
                    }
                }
                return;
            }
            if (this.item.GetDropObject(true).TryGetComponent<Denizen>(out denizen))
            {
                if (denizen.dead)
                {
                    this.dead = true;
                    if (player.HasPerk("Perk_Trinket_Woolly"))
                    {
                        Perk perk = player.GetPerk("Perk_Trinket_Woolly");
                        perk.barValue = 0f;
                    }
                    return;
                }
                if (!this.denizenAnimator) this.denizenAnimator = ((DEN_BasicDenizen)denizen).animator;
                denizen.damageable = !(this.item.inBag || Inventory.instance.itemHands.ToList().Find(x => x.currentItem == item) != null);
                if (this.item.InBag())
                {
                    if(this.denizenAnimator)
                        this.denizenAnimator.SetBool("Grounded", true);
                }
                if (this.injected && this.item.InBag())
                {
                    this.injectedTime += Time.deltaTime;
                    CL_CameraControl.Shake(0.03f * Time.deltaTime);
                    if (this.skinnedMeshRenderer != null)
                    {
                        this.skinnedMeshRenderer.material.SetColor("_Color", Color.Lerp(new Color(1, 0.6f, 1, 1), Color.red, Mathf.Sin(Time.time * 10f)));
                    }
                    if (this.injectedTime > 5f)
                    {
                        this.injected = false;
                        if (this.skinnedMeshRenderer != null)
                        {
                            this.skinnedMeshRenderer.material.SetColor("_Color", new Color(1, 0.6f, 1, 1));
                        }
                        //denizen.gameObject.layer = LayerMask.NameToLayer("Inventory");
                    }
                }
            }
            if (!this.isInInventory && flag)
            {
                if (this.item.InBag())
                {
                    this.OnEnterInventory();
                }
                this.isInInventory = true;
            }
            else if (this.isInInventory && !flag)
            {
                this.isInInventory = false;
            }
            if (this.isInInventory)
            {
                this.timeInInventory += Time.deltaTime;
            }
            else
            {
                this.timeInInventory = 0f;
            }
            float num;
            float.TryParse(this.item.GetFirstDataStringByType("hunger", false), out num);
            if (this.item.InBag())
            {
                Transform transform = this.item.GetDropObject(true).transform;
                if (this.currentFoodTarget != null)
                {
                    if (this.currentFoodTarget.itemData.InBag())
                    {
                        if (starving)
                        {
                            bool flag5 = false;
                            foreach (string text in this.foodTags)
                            {
                                Item item = this.item.inventory.GetItemByTag(text, true, true);
                                if (item != null) flag5 = true;
                            }
                            if (starving && !this.currentFoodTarget.itemData.HasTagInList(this.foodTags) && flag5)
                            {
                                currentFoodTarget = null;
                                return;
                            }
                        }
                        this.wanderTarget = this.currentFoodTarget.transform.localPosition;
                        if ((double)Vector3.Distance(transform.localPosition, this.wanderTarget) < (starving ? 0.4f : 0.2f))
                        {
                            if (this.currentFoodTarget.itemData.HasTag("injector"))
                            {
                                this.injected = true;
                                AudioManager.PlaySound(this.injectedSounds[UnityEngine.Random.Range(0, this.injectedSounds.Count)], this.item.GetDropObject(true).transform.position, 1f, 1f, 1f, false, 1f, null, "");
                            }
                            if (this.currentFoodTarget.itemData.HasTag("explosive") && denizen != null)
                            {
                                Object.Instantiate<GameObject>(this.explosivePrefab, denizen.transform.position, denizen.transform.rotation, null);
                                //denizen.gameObject.layer = LayerMask.NameToLayer("Inventory");
                                if (this.skinnedMeshRenderer != null)
                                {
                                    this.skinnedMeshRenderer.material.SetColor("_Color", new Color(1, 0.6f, 1, 1));
                                }
                            }
                            if (this.currentFoodTarget.itemData.handItemAsset)
                            {
                                if (currentFoodTarget.itemData.HasTag("staminabooster"))
                                {
                                    if (currentFoodTarget.itemData.HasTag("pills")) this.sleepTime = this.sleepLength;
                                    HandItem_Buff buffitem = Instantiate(currentFoodTarget.itemData.handItemAsset) as HandItem_Buff;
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
                                }
                                if (currentFoodTarget.itemData.HasTag("food"))
                                {
                                    HandItem handitem = Instantiate(currentFoodTarget.itemData.handItemAsset);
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
                                }
                            }
                            player.OnEat("food");
                            this.currentFoodTarget.itemData.DestroyNextFrame();
                            Denizen denizen2;
                            if (this.currentFoodTarget.TryGetComponent<Denizen>(out denizen2) && denizen2.gibAsset != null)
                            {
                                Object.Instantiate<GameObject>(denizen2.gibAsset, denizen2.transform.position, denizen2.transform.rotation, null);
                            }
                            this.currentFoodTarget = null;
                            AudioManager.PlaySound(this.eatSounds[Random.Range(0, this.eatSounds.Count)], transform.position, 1f, 1f, 1f, false, 1f, null, "");
                            bool flag2 = this.IsDomesticated();
                            this.foodEaten++;
                            CL_CameraControl.Shake(0.05f);
                            this.item.SetFirstDataStringsofType("foodeaten", this.foodEaten.ToString());
                            if (this.foodEatStat != "")
                            {
                                StatManager.sessionStats.UpdateStatistic(this.foodEatStat, 1, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Add);
                            }
                            num = 0f;
                        }
                    }
                    else
                    {
                        this.currentFoodTarget = null;
                        this.eatTimer = 2f;
                    }
                }
                else
                {
                    this.eatTimer -= Time.deltaTime;
                    if (this.injected)
                    {
                        this.eatTimer -= Time.deltaTime * 2f;
                    }
                    else
                    {
                        if (this.starving)
                        {
                            this.eatTimer -= Time.deltaTime;
                        }
                    }
                    if (this.eatTimer <= 0f && (num > domesticationHungerTimer*foodThreshold || injected))
                    {
                        bool flag3 = false;
                        foreach (string text in this.foodTags)
                        {
                            Item item = this.item.inventory.GetItemByTag(text, true, true);
                            if (this.injected || (this.starving && item == null))
                            {
                                item = this.item.inventory.GetRandomItem();
                                if (item == this.item)
                                {
                                    continue;
                                }
                            }
                            if (item != null)
                            {
                                this.currentFoodTarget = item.GetDropObject(true);
                                this.eatTimer = this.eatRate;
                                flag3 = true;
                                break;
                            }
                        }
                        if (!flag3)
                        {
                            this.eatTimer = 2f;
                        }
                    }
                    if (Inventory.instance.showingInventory)
                    {
                        Vector3 correctedInventoryPosition = Inventory.instance.GetCorrectedInventoryPosition(Inventory.instance.inventory.InverseTransformPoint(ENT_Player.GetPlayer().cam.transform.position + ENT_Player.GetPlayer().cam.transform.forward));
                        if (this.isFollowingLook)
                        {
                            this.wanderTarget = Vector3.Lerp(this.wanderTarget, correctedInventoryPosition, Time.deltaTime * 2f);
                            this.isFollowingTime -= Time.deltaTime * 0.1f;
                            if (this.isFollowingTime <= 0f)
                            {
                                this.isFollowingLook = false;
                            }
                        }
                        else if ((double)Vector3.Distance(correctedInventoryPosition, transform.localPosition) < 0.1)
                        {
                            this.isFollowingTime += Time.deltaTime;
                            if ((double)this.isFollowingTime > 0.5)
                            {
                                this.isFollowingLook = true;
                            }
                        }
                        else if (this.wanderTimer < 0f && this.playTime < 0f)
                        {
                            this.RandomizeWanderTarget();
                            this.wanderTimer = this.wanderRate * Random.value;
                            this.isFollowingTime -= Time.deltaTime * 0.25f;
                            if (Random.value < this.playChance)
                            {
                                if (this.denizenAnimator != null)
                                {
                                    if (Random.value < 0.2f)
                                    {
                                        this.denizenAnimator.SetTrigger("Playing");
                                    }
                                    else
                                    {
                                        this.denizenAnimator.SetTrigger("Purr");
                                    }
                                    AudioManager.PlaySound(this.happySounds[Random.Range(0, this.happySounds.Count)], transform.position, 1f, 1f, 1f, false, 1f, null, "");
                                }
                                this.wanderTimer = this.wanderRate;
                                this.wanderTarget = transform.localPosition;
                                this.playTime = Random.value * 3f;
                            }
                        }
                    }
                    else if (this.wanderTimer < 0f)
                    {
                        this.RandomizeWanderTarget();
                        this.wanderTimer = this.wanderRate * Random.value;
                    }
                    this.wanderTimer -= Time.deltaTime;
                    this.playTime -= Time.deltaTime;
                }
                float num2 = this.speed;
                float num3 = 5f;
                if (this.injected)
                {
                    num2 *= 2f;
                    num3 *= 3f;
                }
                else 
                { 
                    if (this.starving) 
                    {
                        num2 *= 0.5f;
                        num3 *= 0.5f;
                    } 
                }
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, this.wanderTarget, num2 * Time.deltaTime);
                if ((double)Vector3.Distance(transform.localPosition, this.wanderTarget) > 0.03)
                {
                    if (this.denizenAnimator != null)
                    {
                        this.denizenAnimator.SetBool("Walking", true);
                    }
                    transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.LookRotation(this.wanderTarget - transform.localPosition, -Vector3.forward), Time.deltaTime * num3);
                }
                else if (this.denizenAnimator != null)
                {
                    this.denizenAnimator.SetBool("Walking", false);
                }
                num += Time.deltaTime;
                this.item.SetFirstDataStringsofType("hunger", num.ToString());
            }
            bool flag4 = num > this.domesticationHungerTimer - 10f;
            if (this.IsDomesticated() && ((flag && (this.item.InHand() || Inventory.instance.showingInventory)) || flag4))
            {
                this.barkTimer -= Time.deltaTime;
                if (this.barkTimer <= 0f)
                {
                    this.barkTimer = this.barkRate / 2f + Random.value * this.barkRate;
                    if (flag4)
                    {
                        AudioManager.PlaySound(this.hungerSounds[Random.Range(0, this.hungerSounds.Count)], this.item.GetDropObject(true).transform.position, 1f, 1f, 1f, false, 1f, null, "");
                        this.barkTimer /= 3f;
                        return;
                    }
                    AudioManager.PlaySound(this.barkSounds[Random.Range(0, this.barkSounds.Count)], this.item.GetDropObject(true).transform.position, 1f, 1f, 1f, false, 1f, null, "");
                }
            }
        }

        // Token: 0x06001072 RID: 4210 RVA: 0x000800A8 File Offset: 0x0007E2A8
        public void OnEnterInventory()
        {
            if (this.denizenAnimator != null)
            {
                this.denizenAnimator.SetTrigger("Reset");
            }
        }

        // Token: 0x06001073 RID: 4211 RVA: 0x00080179 File Offset: 0x0007E379
        public bool IsDomesticated()
        {
            return true;
        }

        // Token: 0x06001074 RID: 4212 RVA: 0x0008018C File Offset: 0x0007E38C
        public Vector3 RandomizeWanderTarget()
        {
            this.wanderTarget = this.item.inventory.GetCorrectedInventoryPosition(Vector3.forward + Random.insideUnitSphere * this.wanderAmount);
            return this.wanderTarget;
        }

        public float foodThreshold;

        public bool starving
        {
            get
            {
                float num;
                float.TryParse(this.item.GetFirstDataStringByType("hunger", false), out num);
                return num >= this.domesticationHungerTimer;
            }
        }

        // Token: 0x0400180F RID: 6159
        public float speed;

        // Token: 0x04001810 RID: 6160
        public float wanderAmount;

        // Token: 0x04001811 RID: 6161
        public float wanderRate = 2f;

        // Token: 0x04001812 RID: 6162
        public Vector3 wanderTarget = Vector3.forward;

        // Token: 0x04001813 RID: 6163
        public float wanderTimer;

        // Token: 0x04001814 RID: 6164
        public float eatRate = 10f;

        // Token: 0x04001815 RID: 6165
        public List<string> foodTags;

        // Token: 0x04001816 RID: 6166
        public float eatTimer = 2f;

        // Token: 0x0400181B RID: 6171
        public float barkRate = 8f;

        // Token: 0x0400181C RID: 6172
        public float barkTimer = 5f;

        // Token: 0x0400181E RID: 6174
        public float domesticationHungerTimer = 10f;

        // Token: 0x0400181F RID: 6175
        public float playChance = 0.1f;

        // Token: 0x04001820 RID: 6176
        public Animator denizenAnimator;

        // Token: 0x04001821 RID: 6177
        public Item_Object currentFoodTarget;

        // Token: 0x04001822 RID: 6178
        public List<AudioClip> eatSounds;

        // Token: 0x04001825 RID: 6181
        public List<AudioClip> barkSounds;

        // Token: 0x04001826 RID: 6182
        public List<AudioClip> happySounds;

        // Token: 0x04001828 RID: 6184
        public List<AudioClip> hungerSounds;

        // Token: 0x04001829 RID: 6185
        public List<AudioClip> injectedSounds;

        // Token: 0x0400182B RID: 6187
        public bool isFollowingLook;

        // Token: 0x0400182C RID: 6188
        public float isFollowingTime;

        // Token: 0x0400182D RID: 6189
        public float playTime;

        // Token: 0x0400182F RID: 6191
        public int foodEaten;

        // Token: 0x04001830 RID: 6192
        public bool isInInventory;

        // Token: 0x04001831 RID: 6193
        public float timeInInventory;

        // Token: 0x04001832 RID: 6194
        public string foodEatStat = "";

        // Token: 0x04001833 RID: 6195
        public bool injected;

        // Token: 0x04001834 RID: 6196
        public float injectedTime;

        public GameObject explosivePrefab;

        // Token: 0x04001835 RID: 6197
        public SkinnedMeshRenderer skinnedMeshRenderer;
    }
}
