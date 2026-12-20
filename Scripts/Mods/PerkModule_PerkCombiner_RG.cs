using UnityEngine;
using static WKRebarGun.MainCode;

namespace WKRebarGun.Scripts.Mods
{
    public class PerkModule_PerkCombiner_RG : PerkModule
    {
        public override void Initialize(Perk p, bool firstTime)
        {
            base.Initialize(p, firstTime);
        }
        public override void Update()
        {
            if (MainCode.configs["AllowCustomPerks"].Value == false) return;
            if (this.HasPerk(this.replacementPerk))
            {
                return;
            }
            bool flag = false;
            foreach (Perk targetPerk in targetPerks)
            {
                if (this.HasPerk(targetPerk))
                {
                    if (targetPerk != null)
                    {
                        this.perk.player.RemovePerk(targetPerk.id, true);
                        flag = true;
                        break;
                    }
                }
            }
            if (flag)
            {
                this.perk.player.AddPerk(this.replacementPerk, 1, true);
                this.perk.RemoveFromPlayer();
                CL_GameManager.gMan.allowScores = false;
            }
            base.Update();
        }

        // Token: 0x06000BF8 RID: 3064 RVA: 0x000623D4 File Offset: 0x000605D4
        public bool HasPerk(Perk p)
        {
            return this.perk != null && p != null && this.perk.player != null && this.perk.player.HasPerk(p.id);
        }

        public Perk[] targetPerks;

        public Perk replacementPerk;

        public bool hasReplaced;
    }
}
