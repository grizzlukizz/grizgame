using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color LowAmmo=Models.Tint("F29288");
        private static readonly Color EquippedRow=Models.Tint("36516B");
        private WeaponLoadout loadout;

        private int ActiveWeapon => loadout.ActiveWeapon;
        private int Magazine
        {
            get => loadout.Magazine;
            set => loadout.Magazine=value;
        }

        private int CapacityFor(int weapon) => Weapons[weapon].Capacity+economy.Tier(weapon)*3;

        private void ReadWeaponSwitch()
        {
            int target=Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:
                ActionPressed(GameAction.SwitchWeapon)?loadout.OtherSlot:-1;
            if(!loadout.SwitchTo(target)) return;
            EquipActiveWeapon();
            Sound("pickup",.38f);
        }

        private void EquipActiveWeapon()
        {
            reloadTimer=0;
            burstRemaining=0;
            recoil=0;
            shotTimer=Mathf.Max(shotTimer,.19f);
            player.Equip(ActiveWeapon);
        }

        private void EquipPurchasedWeapon(int index)
        {
            if(!loadout.Install(index,CapacityFor(index),out int recovered)) return;
            int added=Mathf.Min(MaxReserve-ammo,recovered);
            ammo+=added;
            if(recovered>added) Drop(position,recovered-added,0);
            EquipActiveWeapon();
        }

        private void DrawLoadout(float x,float y)
        {
            Panel(new Rect(x,y,304,129),Gold);
            GUI.Label(new Rect(x+12,y+6,166,22),$"Запас {ammo:000} / {MaxReserve}",small);
            if(loadout.Count==2) GUI.Label(new Rect(x+187,y+6,108,22),ActionKey(GameAction.SwitchWeapon)+" · Смена",small);
            for(int slot=0;slot<WeaponLoadout.SlotCount;slot++)
            {
                float rowY=y+31+32*slot;
                int weapon=loadout.WeaponAt(slot);
                bool active=slot==loadout.ActiveSlot;
                if(active)
                {
                    Fill(new Rect(x+8,rowY,288,29),EquippedRow);
                    Fill(new Rect(x+8,rowY,3,29),Gold);
                }
                GUI.Label(new Rect(x+15,rowY+3,23,24),(slot+1).ToString(),small);
                if(weapon<0)
                {
                    GUI.Label(new Rect(x+39,rowY+3,251,24),"Пустой слот",small);
                    continue;
                }
                int tier=economy.Tier(weapon);
                GUI.Label(new Rect(x+39,rowY+3,183,24),Weapons[weapon].Name,small);
                if(tier>0) GUI.Label(new Rect(x+222,rowY+4,28,23),$"МК{tier}",small);
                GUI.Label(new Rect(x+252,rowY+1,39,26),$"{loadout.RoundsAt(slot):00}",text);
            }
            bool reloading=reloadTimer>0;
            string statusText=reloading?"Перезарядка":Magazine==0 && ammo==0
                ? loadout.RoundsAt(loadout.OtherSlot)>0?ActionKey(GameAction.SwitchWeapon)+" · Сменить оружие":"Нужны патроны"
                : ActionKey(GameAction.Reload)+" · Перезарядка";
            GUI.Label(new Rect(x+13,y+97,182,23),statusText,small);
            float progress=reloading?1-reloadTimer/ReloadDuration:(float)Magazine/MagazineCapacity;
            Meter(new Rect(x+200,y+107,89,5),progress,Magazine==0 && !reloading?LowAmmo:Gold);
        }
    }
}
