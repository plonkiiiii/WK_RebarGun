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
            string eaten = "<color=#ed66eb>" + eater.foodEaten.ToString() + "</color>";
            string sleepTime = "\r\n";
            if (eater.sleeping)
            {
                sleepTime += "<color=#6683ed>" + Mathf.RoundToInt((eater.sleepTime / eater.sleepLength)) * 100f + "%</color>";
            }
            return eaten + sleepTime;
        }
    }
}
