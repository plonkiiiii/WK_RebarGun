using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WKRebarGun.Scripts.Mods
{
    public class PerkModule_Gubby : PerkModule
    {
        public override string GetCounterString()
        {
            if (ItemExecutionModule_Denizen_Eater_RG.instance == null)
            {
                return "";
            }
            ItemExecutionModule_Denizen_Eater_RG eater = ItemExecutionModule_Denizen_Eater_RG.instance;
            if (eater.dead)
            {
                return "<color=red>Dead</color>";
            }
            string eaten = "<color=#ed66eb>" + eater.foodEaten.ToString() + "</color>";
            string sleepTime = "\r\n<color=#ff8888>" + Mathf.RoundToInt(((float)eater.hunger / (float)eater.domesticationHungerTimer) * 100f) + "%</color>";
            if (eater.sleeping)
            {
                sleepTime = "\r\n<color=#6683ed>" + Mathf.RoundToInt(((float)eater.sleepTime / (float)eater.sleepLength) * 100f) + "%</color>";
            }
            return eaten + sleepTime;
        }
    }
}
