using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WKRebarGun
{
    public class BarnacleHand : MonoBehaviour
    {
        public static BarnacleHand instance;

        public void Awake()
        {
            if (instance != null) Destroy(instance);
            instance = this;
        }
    }
}
