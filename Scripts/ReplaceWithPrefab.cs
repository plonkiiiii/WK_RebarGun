using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WKRebarGun.Scripts
{
    public class ReplaceWithPrefab : MonoBehaviour
    {
        public string type = "asset";
        public string name = "";
        public void Start() => Replace(out GameObject obj);

        public void Replace(out GameObject result)
        {
            WKAssetDatabase database = CL_AssetManager.GetFullCombinedAssetDatabase();
            result = null;
            switch (type)
            {
                default:
                    GameObject obj = CL_AssetManager.GetAssetGameObject(name, "");
                    GameObject @new = Instantiate(obj, transform.position, transform.rotation);
                    @new.transform.parent = transform.parent;
                    result = @new;
                    Destroy(this.gameObject);
                    break;
                case "denizen":
                    if (MainCode.FindByName(database.denizenPrefabs, name, out GameObject obj2))
                    {
                        GameObject new2 = Instantiate(obj2, transform.position, transform.rotation);
                        new2.transform.parent = transform.parent;
                        result = new2;
                        Destroy(this.gameObject);
                    }
                    break;
                case "item":
                    if (MainCode.FindByName(database.itemPrefabs, name, out GameObject obj3))
                    {
                        GameObject new2 = Instantiate(obj3, transform.position, transform.rotation);
                        new2.transform.parent = transform.parent;
                        result = new2;
                        Destroy(this.gameObject);
                    }
                    break;
                case "entity":
                    if (MainCode.FindByName(database.entityPrefabs, name, out GameObject obj4))
                    {
                        GameObject new2 = Instantiate(obj4, transform.position, transform.rotation);
                        new2.transform.parent = transform.parent;
                        result = new2;
                        Destroy(this.gameObject);
                    }
                    break;
            }
        }
    }
}
