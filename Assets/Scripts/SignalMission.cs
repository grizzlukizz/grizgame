using System;

namespace Zone04
{
    internal sealed class SignalMission
    {
        public const string Title="Последний сигнал";
        public const float DefenseRadius=7;
        public const float InteractionRadius=2.35f;
        public const int ScheduledDefenseSeconds=570;

        public readonly struct Objective
        {
            public readonly int Site, Pressure;
            public readonly float Seconds;
            public readonly string Task, Radio;

            public Objective(int site,int pressure,float seconds,string task,string radio)
            {
                Site=site; Pressure=pressure; Seconds=seconds; Task=task; Radio=radio;
            }
        }

        private static readonly Objective[] Script={
            new(0,1,0,"Забери батарею","Диспетчер: Маяк-4 замолчал. Запасная батарея осталась в ящике к западу."),
            new(1,1,0,"Подключи ретранслятор","Сокол: Батарея найдена. Несу её к узлу на юго-западе."),
            new(1,1,155,"Защити ретранслятор","Диспетчер: Узел заряжается. Оставайся рядом, пока он выходит на связь."),
            new(2,2,0,"Открой архив","Диспетчер: Сигнал появился. В архиве на востоке остались координаты полевого госпиталя."),
            new(2,2,160,"Защити выгрузку","Сокол: Копирую журнал. Заражённые идут на шум."),
            new(3,3,0,"Запусти передачу","Диспетчер: Журнал у тебя. Поднимись к антенне на северной дороге."),
            new(3,3,145,"Дождись подтверждения","Сокол: Координаты отправлены. Держу точку до ответа штаба."),
            new(4,4,0,"Доберись до площадки","Диспетчер: Госпиталь найден. Иди к огням на северо-востоке."),
            new(4,5,110,"Удержи площадку","Диспетчер: Борт в пути. Удерживай площадку и уничтожь громилу.")
        };

        public int Step { get; private set; }
        public bool Complete => Step>=Script.Length;
        public int Count => Script.Length;
        public Objective Current => Script[Math.Min(Step,Script.Length-1)];
        public float Remaining { get; private set; }
        public bool FinalDefense => Step==Script.Length-1;

        public bool TryInteract(bool inReach)
        {
            if(Complete || !inReach || Current.Seconds>0) return false;
            Next();
            return true;
        }

        public bool Advance(float seconds,bool inZone,bool bossDefeated)
        {
            if(Complete || Current.Seconds<=0 || seconds<=0) return false;
            if(inZone) Remaining=Math.Max(0,Remaining-seconds);
            if(!inZone || Remaining>0 || (FinalDefense && !bossDefeated)) return false;
            Next();
            return true;
        }

        private void Next()
        {
            Step++;
            Remaining=Complete?0:Current.Seconds;
        }
    }
}
