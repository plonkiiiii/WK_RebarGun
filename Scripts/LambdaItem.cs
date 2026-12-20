using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WKRebarGun
{
    public class LambdaItem : MonoBehaviour
    {
        public MeshRenderer mrend;
        public void Start()
        {
            mrend.materials[1].color = new(91f/255f, 145f/255f, 39f/255f, 1f);
        }
    }
}
