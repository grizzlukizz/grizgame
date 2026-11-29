using System;

namespace Zone04
{
    internal sealed class WeaponLoadout
    {
        public const int SlotCount=2;

        private struct Slot
        {
            public int Weapon, Rounds;
            public Slot(int weapon,int rounds) { Weapon=weapon; Rounds=rounds; }
        }

        private readonly Slot[] slots=new Slot[SlotCount];
        public int ActiveSlot { get; private set; }
        public int ActiveWeapon => slots[ActiveSlot].Weapon;
        public int OtherSlot => 1-ActiveSlot;
        public int Count => slots[1].Weapon<0?1:2;
        public int Magazine
        {
            get => slots[ActiveSlot].Rounds;
            set => slots[ActiveSlot].Rounds=value;
        }

        public WeaponLoadout(int startingWeapon,int rounds)
        {
            slots[0]=new Slot(startingWeapon,rounds);
            slots[1]=new Slot(-1,0);
        }

        public int WeaponAt(int slot) => slots[slot].Weapon;
        public int RoundsAt(int slot) => slots[slot].Rounds;
        public bool Owns(int weapon) =>
            weapon>=0 && (slots[0].Weapon==weapon || slots[1].Weapon==weapon);

        public bool SwitchTo(int slot)
        {
            if(slot<0 || slot>=SlotCount || slot==ActiveSlot || slots[slot].Weapon<0) return false;
            ActiveSlot=slot;
            return true;
        }

        public bool Install(int weapon,int rounds,out int recoveredRounds)
        {
            recoveredRounds=0;
            if(weapon<0 || rounds<0 || Owns(weapon)) return false;
            int target=Count==1?OtherSlot:ActiveSlot;
            recoveredRounds=slots[target].Rounds;
            slots[target]=new Slot(weapon,rounds);
            ActiveSlot=target;
            return true;
        }

        public int UnownedAt(int index,int catalogSize)
        {
            for(int weapon=0;weapon<catalogSize;weapon++)
                if(!Owns(weapon) && index--==0) return weapon;
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
