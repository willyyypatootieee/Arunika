using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    public static class HikingBindings
    {
        public static readonly string[] Actions={"Maju","Mundur","Kiri","Kanan","Lompat","Merunduk","Lari","Ambil / jatuhkan","Dorong","Tarik","Ransel","Senter","Perspektif"};
        static readonly Key[] Defaults={Key.W,Key.S,Key.A,Key.D,Key.Space,Key.C,Key.LeftShift,Key.E,Key.R,Key.F,Key.I,Key.L,Key.V};
        static readonly Key[] keys=new Key[Defaults.Length];
        static bool loaded;
        static void Load()
        {
            if(loaded) return;
            for(int i=0;i<keys.Length;i++)
            {
                int value=PlayerPrefs.GetInt("Arunika.Binding."+i,(int)Defaults[i]);
                keys[i]=System.Enum.IsDefined(typeof(Key),value)?(Key)value:Defaults[i];
            }
            loaded=true;
        }
        public static Key Get(int index) { Load(); return keys[index]; }
        public static void Set(int index,Key key)
        {
            Load();
            // Swap conflicts rather than silently giving two commands one key.
            for(int i=0;i<keys.Length;i++) if(i!=index && keys[i]==key)
            { keys[i]=keys[index]; PlayerPrefs.SetInt("Arunika.Binding."+i,(int)keys[i]); }
            keys[index]=key; PlayerPrefs.SetInt("Arunika.Binding."+index,(int)key); PlayerPrefs.Save();
        }
        public static bool Held(int index) => Keyboard.current!=null && Keyboard.current[Get(index)].isPressed;
        public static bool Down(int index) => Keyboard.current!=null && Keyboard.current[Get(index)].wasPressedThisFrame;
        public static void Reset() { for(int i=0;i<Defaults.Length;i++) { keys[i]=Defaults[i]; PlayerPrefs.DeleteKey("Arunika.Binding."+i); } loaded=true; PlayerPrefs.Save(); }
    }
}
