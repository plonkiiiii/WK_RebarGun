using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WKRebarGun
{
    public class ParasitePouchIdentifier : MonoBehaviour
    {
        public void DestroyAfterFrame(Item item)
        {
            StartCoroutine(DAF(item));
        }
        IEnumerator DAF(Item item)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            item.Destroy(true);
            Inventory.instance.CalculateEncumberance();
        }
    }
}
