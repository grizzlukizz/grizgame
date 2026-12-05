using UnityEngine;

namespace Zone04
{
    internal enum GameAction { Dash, Reload, Use, Collect, Map, SwitchWeapon, Equipment }

    internal sealed class ActionBindings
    {
        private static readonly KeyCode[] Defaults={KeyCode.Space,KeyCode.R,KeyCode.E,KeyCode.F,KeyCode.M,KeyCode.Q,KeyCode.G};
        private readonly KeyCode[] keys=(KeyCode[])Defaults.Clone();

        public int Count => keys.Length;
        public KeyCode this[GameAction action] => keys[(int)action];
        public static KeyCode Default(GameAction action) => Defaults[(int)action];

        public bool Assign(GameAction action,KeyCode key)
        {
            if(!CanBind(key)) return false;
            int slot=(int)action;
            for(int i=0;i<keys.Length;i++)
                if(i!=slot && keys[i]==key) { keys[i]=keys[slot]; break; }
            keys[slot]=key;
            return true;
        }

        public void Reset() => Defaults.CopyTo(keys,0);

        public static bool CanBind(KeyCode key) =>
            (key>=KeyCode.A && key<=KeyCode.Z && key is not (KeyCode.W or KeyCode.A or KeyCode.S or KeyCode.D)) ||
            key is KeyCode.Space or KeyCode.LeftShift or KeyCode.RightShift or KeyCode.LeftControl or KeyCode.RightControl;
    }
}
