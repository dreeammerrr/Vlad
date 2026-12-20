using UnityEngine;
using System;
using System.IO;

namespace Northfall
{
    [Serializable]
    public sealed class Settings
    {
        public int quality=2,scale=3;
        public bool fast,monitor;
        public float sensitivity=1,volume=.72f;
        public Vector2[] positions;
        public void Save()
        {
            PlayerPrefs.SetString("controls",JsonUtility.ToJson(this));PlayerPrefs.Save();
        }
        public static Settings Read()
        {
            try {return JsonUtility.FromJson<Settings>(PlayerPrefs.GetString("controls",""))??new Settings();}
            catch(Exception){return new Settings();}
        }
    }
    public static class Store
    {
        static string PathName=>Path.Combine(Application.persistentDataPath,"northfall-v1.json");
        public static State Load()
        {
            foreach(var p in new[]{PathName,PathName+".tmp",PathName+".bak"})
            {
                if(!File.Exists(p))continue;
                try
                {
                    var s=JsonUtility.FromJson<State>(File.ReadAllText(p));
                    if(s!=null && s.Valid())return s;
                }
                catch(Exception e){Debug.LogWarning(e.Message);}
            }
            return null;
        }
        public static bool Save(State state)
        {
            try
            {
                if(!state.Valid())return false;
                string path=PathName;
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(state));
                if(File.Exists(path))File.Copy(path,path+".bak",true);
                File.Copy(path+".tmp",path,true);File.Delete(path+".tmp");
                return true;
            }
            catch(Exception e){Debug.LogError(e);return false;}
        }
    }
}
