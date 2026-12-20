using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static StatManager.SaveData;

namespace WKRebarGun
{
    public class PetRoachHandController : MonoBehaviour
    {
        public void Start()
        {
            GetComponent<Animator>().SetBool("Aloof", true);
        }
    }
}
