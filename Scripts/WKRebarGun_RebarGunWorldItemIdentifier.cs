using System.Linq;
using UnityEngine;
using System.Collections.Generic;

namespace WKRebarGun
{
    public class WKRebarGun_RebarGunWorldItemIdentifier : MonoBehaviour
    {
        public static int activeRebarGuns
        {
            get
            {
                int i = 0;
                List<Item_Object> items = FindObjectsOfType<Item_Object>().ToList();
                if(items != null)
                    foreach(Item_Object item in items)
                    {
                        if (item.itemData.itemTag == "rebargun")
                        {
                            i++;
                        }
                    }

                List<Item> itemsply = new();
                if (Inventory.instance != null)
                {
                    itemsply = Inventory.instance.GetItems(true, true);
                }
                if(itemsply != null)
                    foreach (Item item in itemsply)
                    {
                        if (item.itemTag == "rebargun")
                        {
                            i++;
                        }
                    }
                return i;
            }
        }

        public static bool CanReplaceItemWithRebarGun()
        {
            if (!MainCode.customPrefabs["Item_rebargun"].GetComponent<Item_Object>().itemData.IsUnlocked()) return false;
            if (!MainCode.customPrefabs["Item_rebargun_ammo"].GetComponent<Item_Object>().itemData.IsUnlocked()) return false;
            if (Random.Range(0, 100) < 75) return false;
            return true; 
        }
    }
}
