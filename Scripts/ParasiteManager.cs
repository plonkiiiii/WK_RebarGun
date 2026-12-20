using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace WKRebarGun
{
    public class ParasiteManager : MonoBehaviour
    {
        public static ParasiteManager instance;

        public Inventory.Pouch pouch;

        public SpriteRenderer srend;

        public WKRebarGun.MainCode.Spin spin;

        public TMP_Text text;

        public float hunger = 0f;

        public float maxHunger
        {
            get
            {
                return _maxHunger;// Mathf.Max(30f, _maxHunger - _maxHungerDecreasePerMin * Mathf.FloorToInt(lifetime/60f));
            }
        }

        public float _maxHunger = 90f;

        public float _maxHungerDecreasePerMin = 1f;

        float lifetime = 0f;

        public void Awake()
        {
            if (instance != null)
                Destroy(instance.gameObject);
            instance = this;
        }

        public void Update()
        {
            if (srend == null || spin == null || text == null) return;
            lifetime += Time.deltaTime;
            hunger += Time.deltaTime;
            if (hunger > 0f)
            {
                srend.color = Color.Lerp(new Color(1, 0.6f, 1, 1), Color.red, (hunger / maxHunger));
                spin.updateTime = Mathf.Lerp(1f, 0.1f, (hunger / maxHunger));
                text.text = "[";
                for (int i = 0; i < 10f; i++)
                {
                    if (Mathf.FloorToInt(hunger / maxHunger * 10) > i)
                    {
                        text.text += "<size=0.35>■</size>";
                    }
                    else
                    {
                        text.text += "-";
                    }
                }
                text.text += "]";
            }
            if (hunger >= maxHunger)
            {
                ENT_Player.GetPlayer().Kill("parasite");
            }
        }

        List<Item> eatenItems = new();

        public void Feed(Item item)
        {
            if (eatenItems.Contains(item)) return;
            eatenItems.Add(item);
            hunger -= 20f;

            if (hunger < 0f)
            {
                hunger = 0f;
            }
        }
    }
}
