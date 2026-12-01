using System;

namespace Zone04
{
    internal sealed class SignalMission
    {
        public const string Title="Последний сигнал";
        public const float DefenseRadius=7;
        public const float InteractionRadius=2.35f;
        public const int ScheduledDefenseSeconds=570;

        internal enum SiteModel { Cache, Relay, Terminal, Landing, Hospital, Generator, Shelter, Ambulance, Checkpoint, Gate, Beacon, Aircraft }

        public readonly struct Site
        {
            public readonly float X,Z;
            public readonly SiteModel Model;
            public Site(float x,float z,SiteModel model) { X=x; Z=z; Model=model; }
        }

        public readonly struct Objective
        {
            public readonly int Site, Pressure, Destination;
            public readonly float Seconds;
            public readonly bool Boss;
            public readonly string Task, Radio;

            public Objective(int site,int pressure,float seconds,string task,string radio,
                bool boss=false,int destination=-1)
            {
                Site=site; Pressure=pressure; Seconds=seconds; Task=task; Radio=radio;
                Boss=boss; Destination=destination;
            }
        }

        public sealed class Chapter
        {
            public readonly string Title, Brief, Debrief;
            public readonly int Seed;
            public readonly Site[] Sites;
            public readonly (float X,float Z,string Message)[] Logs;
            public readonly Objective[] Objectives;

            public Chapter(string title,int seed,string brief,string debrief,Site[] sites,
                (float,float,string)[] logs,Objective[] objectives)
            {
                Title=title; Seed=seed; Brief=brief; Debrief=debrief;
                Sites=sites; Logs=logs; Objectives=objectives;
            }
        }

        private static readonly Objective[] Signal={
            new(0,1,0,"Забери батарею","Диспетчер: Маяк-4 замолчал. Запасная батарея осталась в ящике к западу."),
            new(1,1,0,"Подключи ретранслятор","Сокол: Батарея найдена. Несу её к узлу на юго-западе."),
            new(1,1,155,"Защити ретранслятор","Диспетчер: Узел заряжается. Оставайся рядом, пока он выходит на связь."),
            new(2,2,0,"Открой архив","Диспетчер: Сигнал появился. В архиве на востоке остались координаты полевого госпиталя."),
            new(2,2,160,"Защити выгрузку","Сокол: Копирую журнал. Заражённые идут на шум."),
            new(3,3,0,"Запусти передачу","Диспетчер: Журнал у тебя. Поднимись к антенне на северной дороге."),
            new(3,3,145,"Дождись подтверждения","Сокол: Координаты отправлены. Держу точку до ответа штаба."),
            new(4,4,0,"Доберись до площадки","Диспетчер: Госпиталь найден. Иди к огням на северо-востоке."),
            new(4,5,110,"Удержи площадку","Диспетчер: Борт в пути. Удерживай площадку и уничтожь громилу.",boss:true)
        };

        private static readonly Chapter[] Chapters={
            new(Title,1521,
                "Маяк-4 замолчал. Восстанови ретранслятор, передай координаты полевого госпиталя и вызови борт.",
                "Пилот забрал Сокола с площадки. По координатам из архива штаб нашёл госпиталь. Его экипаж ещё на связи.",
                new Site[]{new(-14,2,SiteModel.Cache),new(-24,-12,SiteModel.Relay),new(23,-16,SiteModel.Terminal),
                    new(18,27,SiteModel.Relay),new(34,32,SiteModel.Landing)},
                new (float,float,string)[]{
                    (-30,12,"Патруль: Часть жителей укрылась в старом госпитале. На крыше оставили сигнальные огни."),
                    (36,-24,"Техник: Ретранслятор отключился после скачка напряжения. Запасную батарею спрятали у западной дороги."),
                    (-6,31,"Пилот: Маршрут к госпиталю свободен. Успеем забрать людей, если получим координаты."),
                    (-4,-26,"Дозор: К южной дороге стягиваются заражённые. Выводим людей через северный квартал."),
                    (36,1,"Госпиталь: Включили лампы на крыше. Если нас слышно, передайте пилоту, что площадка свободна.")
                },Signal),
            new("Тихий корпус",62411,
                "В госпитале уцелело несколько человек. Верни питание убежищу и проведи машину скорой помощи через квартал.",
                "Машина дошла до аэродрома. Медики вывели жителей, но дорожные ворота на аэродроме заблокированы.",
                new Site[]{new(-18,10,SiteModel.Hospital),new(-27,-13,SiteModel.Generator),new(16,-21,SiteModel.Shelter),
                    new(-31,27,SiteModel.Ambulance),new(31,27,SiteModel.Checkpoint)},
                new (float,float,string)[]{
                    (-37,1,"Врач: В убежище семь человек. Ключ от машины оставил ночью у водителя."),
                    (10,34,"Водитель: Северный проспект свободен. Если связь оборвётся, буду ждать у поста.")
                },
                new Objective[]{
                    new(0,2,0,"Проверь дежурный пост","Медик: Мы в подвале. Без питания дверь убежища открывается только с генератора."),
                    new(1,2,0,"Включи генератор","Сокол: Запускаю генератор. Шум слышно на весь квартал."),
                    new(1,3,70,"Защити генератор","Медик: Держи питание, пока откроется дверь убежища."),
                    new(2,3,0,"Открой дверь убежища","Медик: Люди готовы выйти. Отведём их к машине на северном проспекте."),
                    new(3,3,0,"Запусти скорую помощь","Водитель: Поеду по проспекту до поста. Прикрывай машину."),
                    new(3,4,52,"Сопроводи скорую помощь","Водитель: Если отстанешь, остановлюсь и подожду.",destination:4),
                    new(4,4,0,"Свяжись с аэродромом","Сокол: Машина у поста. Принимайте людей и готовьте борт.")
                }),
            new("Последний рейс",73113,
                "Жители ждут вылета. Подай питание на ворота аэродрома, включи огни и защити посадку.",
                "Все семь жителей и медики поднялись на борт. Сокол сел последним. На рассвете диспетчер услышал их из-за реки и отметил в журнале имя каждого спасённого.",
                new Site[]{new(-25,7,SiteModel.Terminal),new(-24,-23,SiteModel.Generator),new(24,-23,SiteModel.Beacon),
                    new(25,20,SiteModel.Gate),new(36,34,SiteModel.Aircraft)},
                new (float,float,string)[]{
                    (-36,-7,"Техник: Ворота заело после отключения. Подача питания снимет блокировку."),
                    (9,35,"Пилот: Места хватит всем. Сокол, отходим только после твоего сигнала.")
                },
                new Objective[]{
                    new(0,3,0,"Открой диспетчерскую","Пилот: Мы уже здесь. На полосе темно, ворота без питания."),
                    new(1,3,0,"Подай питание на ворота","Сокол: Питание подано. Останусь у щита до разблокировки."),
                    new(1,4,75,"Удержи подстанцию","Диспетчер: На приводе растёт давление. Ещё немного."),
                    new(2,4,0,"Включи огни полосы","Пилот: Огни вижу. Теперь открой ворота и держи проход."),
                    new(3,5,0,"Открой ворота","Медик: Начинаем посадку. Заражённые у ограды."),
                    new(3,5,100,"Прикрой посадку","Диспетчер: К воротам идёт громила. Останови его и держись возле прохода.",boss:true),
                    new(4,5,0,"Подай сигнал к вылету","Пилот: Все на борту. Сокол, идём, без тебя не полетим.")
                })
        };

        public static int ChapterCount => Chapters.Length;
        public static Chapter GetChapter(int index) => Chapters[index];
        public static bool Available(int chapter,int completed) =>
            chapter>=0 && chapter<ChapterCount && chapter<=completed;
        public static int RecordCompletion(int completed,int chapter) =>
            Available(chapter,completed)?Math.Max(completed,chapter+1):completed;

        public SignalMission(int chapter=0) { ChapterIndex=chapter; }
        public int ChapterIndex { get; }
        public Chapter Info => GetChapter(ChapterIndex);
        private Objective[] Script => Info.Objectives;

        public int Step { get; private set; }
        public bool Complete => Step>=Script.Length;
        public int Count => Script.Length;
        public Objective Current => Script[Math.Min(Step,Script.Length-1)];
        public float Remaining { get; private set; }
        public bool FinalDefense => !Complete && Current.Boss;
        public float Progress => Current.Seconds>0 ? 1-Remaining/Current.Seconds : 0;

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
