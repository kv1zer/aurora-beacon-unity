namespace Aurora
{
    internal enum StationTask
    {
        Airlock, Locker, Socket, ReturnValve, IntakeValve, Pump, Dial, Transmit,
        LogOne, LogTwo, LogThree, LogFour, Survey, OuterRoute, InnerRoute
    }

    internal sealed class StationStory
    {
        // Each chapter beat unlocks the next one. Use the same state to drive doors and prompts.
        enum Progress { Docked, Boarded, CellInHand, Powered, Cooled, Contact, Surveyed, Rescued }

        public const int TargetFrequency = 118;
        static readonly StationTask[] CoolingOrder = { StationTask.ReturnValve, StationTask.IntakeValve, StationTask.Pump };
        static readonly string[] CoolingReplies =
        {
            "Обратка открыта. Теперь открой подачу.",
            "Подача открыта. Запусти насос.",
            "Температура снизилась. Открыт шлюз в рубку связи."
        };

        Progress progress;
        public bool Boarded => progress >= Progress.Boarded;
        public bool CarryingCell => progress == Progress.CellInHand;
        public bool Powered => progress >= Progress.Powered;
        public bool Cooled => progress >= Progress.Cooled;
        public bool Contacted => progress >= Progress.Contact;
        public bool Done => progress == Progress.Rescued;
        public bool ChoseOuterRoute { get; private set; }
        public int CoolingStep { get; private set; }
        public int Frequency { get; private set; } = 112;

        public string Objective
        {
            get
            {
                if (progress == Progress.Cooled && Frequency != TargetFrequency)
                    return $"Настрой передатчик на {TargetFrequency} МГц.";
                return progress switch
                {
                    Progress.Docked => "Открой шлюз и войди на станцию.",
                    Progress.Boarded => "Найди исправный энергомодуль в шкафу.",
                    Progress.CellInHand => "Донеси модуль до разъёма в машинном зале.",
                    Progress.Powered => "Восстанови охлаждение: обратка → подача → насос.",
                    Progress.Cooled => "Передай код прохода буксиру.",
                    Progress.Contact => "Сверь два маршрута на пульте в наблюдательном отсеке.",
                    Progress.Surveyed => "Отправь буксиру внешний или внутренний маршрут.",
                    _ => "Маяк работает. Экипаж покинул опасную зону."
                };
            }
        }

        public (bool accepted, string message) Use(StationTask task)
        {
            if (!Boarded && task != StationTask.Airlock) return (false, "Сначала открой шлюз.");
            switch (task)
            {
                case StationTask.Airlock:
                    if (Boarded) return (false, "Шлюз открыт.");
                    progress = Progress.Boarded;
                    return (true, "Диспетчер: «Давление в норме. Осмотри шлюзовой отсек. Лида оставила запись на терминале».");
                case StationTask.Locker:
                    if (progress != Progress.Boarded) return (false, "Запасной модуль уже забран.");
                    progress = Progress.CellInHand;
                    return (true, "Модуль взят. Разъём питания за следующим шлюзом, в машинном зале.");
                case StationTask.Socket:
                    if (Powered) return (false, "Резервная шина под напряжением.");
                    if (!CarryingCell) return (false, "В разъёме сгоревший модуль. Возьми замену в шкафу у шлюза.");
                    progress = Progress.Powered;
                    return (true, "Автоматика: «Питание восстановлено. Передатчик заблокирован из-за перегрева».");
                case StationTask.ReturnValve:
                case StationTask.IntakeValve:
                case StationTask.Pump:
                    return Cool(task);
                case StationTask.Dial:
                    return Tune();
                case StationTask.Transmit:
                    return CallCrew();
                case StationTask.Survey:
                    if (!Contacted) return (false, "Свяжись с буксиром из рубки.");
                    if (Done) return (false, "Буксир миновал обломки, маршрут закрыт.");
                    progress = Progress.Surveyed;
                    return (true, "Внешний: длиннее, прожекторы ведут в обход обломков. Внутренний: короче, маршрут передаётся по данным радара.");
                case StationTask.OuterRoute:
                case StationTask.InnerRoute:
                    return SendRoute(task);
                case StationTask.LogOne:
                    return (true, "Лида, журнал 01: «Разряд выбил питание. Мы на буксире. Без маяка пилот не видит проход между обломками».");
                case StationTask.LogTwo:
                    return (true, "Лида, журнал 02: «После замены модуля: обратка, подача, насос. Частота 118 МГц. Я останусь на связи».");
                case StationTask.LogThree:
                    return (true, "Лида, журнал 03: «За обшивкой отказал радар. Я сохранила последнюю карту. Проверь её у окна, когда включится рубка».");
                case StationTask.LogFour:
                    return (true, "Капитан «Шмеля»: «Здесь весь экипаж. Лида вывела последнего техника. Нам нужен только маршрут домой».");
                default:
                    return (false, "");
            }
        }

        (bool accepted, string message) Cool(StationTask task)
        {
            if (!Powered) return (false, "Сначала замени модуль питания.");
            if (Cooled) return (false, "Охлаждение работает. Проход к передатчику открыт.");
            if (CoolingOrder[CoolingStep] != task)
            {
                CoolingStep = 0;
                return (false, "Блокировка сбросила контур. Порядок: обратка → подача → насос.");
            }
            var reply = CoolingReplies[CoolingStep++];
            if (CoolingStep == CoolingOrder.Length) progress = Progress.Cooled;
            return (true, reply);
        }

        (bool accepted, string message) Tune()
        {
            if (!Cooled) return (false, "Передатчик ждёт охлаждения.");
            if (Contacted) return (false, "Частота удерживается на канале буксира.");
            Frequency = Frequency >= 124 ? 112 : Frequency + 2;
            return (true, $"Передатчик: {Frequency} МГц. Нужный канал — {TargetFrequency} МГц.");
        }

        (bool accepted, string message) CallCrew()
        {
            if (Contacted) return (false, "Буксир на связи. Маршрут отправляется из наблюдательного отсека.");
            if (!Cooled || Frequency != TargetFrequency)
                return (false, $"Чтобы передать код, запусти охлаждение и настрой {TargetFrequency} МГц.");
            progress = Progress.Contact;
            return (true, "Лида: «Эхо-7, слышу тебя. Открыла наблюдательный отсек. Сверь карту и дай нам маршрут».");
        }

        (bool accepted, string message) SendRoute(StationTask task)
        {
            if (progress != Progress.Surveyed) return (false, "Сначала сверь маршруты на пульте наблюдения.");
            ChoseOuterRoute = task == StationTask.OuterRoute;
            progress = Progress.Rescued;
            if (ChoseOuterRoute)
                return (true, "Лида: «Вижу огни внешнего кольца. Обошли обломки. Все добрались — и теперь дорога открыта для следующих».");
            return (true, "Капитан «Шмеля»: «Повернули по твоим отметкам радара. Прошли внутренним коридором. Экипаж в безопасности».");
        }

        public static string Caption(StationTask task) => task switch
        {
            StationTask.Airlock => "Открыть шлюз",
            StationTask.Locker => "Взять энергомодуль",
            StationTask.Socket => "Заменить модуль",
            StationTask.ReturnValve => "Повернуть вентиль обратки",
            StationTask.IntakeValve => "Повернуть вентиль подачи",
            StationTask.Pump => "Запустить насос",
            StationTask.Dial => "Переключить частоту",
            StationTask.Transmit => "Вызвать буксир",
            StationTask.Survey => "Сверить маршруты",
            StationTask.OuterRoute => "Передать внешний маршрут",
            StationTask.InnerRoute => "Передать внутренний маршрут",
            _ => "Прочитать аварийный журнал"
        };
    }
}
