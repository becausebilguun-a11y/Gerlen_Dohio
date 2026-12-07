using System;

namespace TrafficSim
{
    public static class Dir
    {
        public const int North = 0, East = 1, South = 2, West = 3;
        public static readonly string[] Names = { "Хойд", "Зүүн", "Урд", "Баруун" };
    }

    public class Car
    {
        public int Id;
        public int ArrivalStep;
    }

    public class Config
    {
        public int Seed = 42;
        public double[] Prob = { 0.3, 0.3, 0.3, 0.3 };   // чиглэл бүрийн машин ирэх магадлал
        public int Green = 10;                            // ногоон (сек)
        public int Yellow = 3;                            // шар (сек)
        public bool Rush = false;                         // №6 Оргил ачаалал
        public int PeriodLength = 100;                    // №6 өглөө/өдөр/орой тус бүрийн урт (алхам)
    }

    // =====================================================================
    // Уулзвар: дараалал, граф, ослын стек
    // =====================================================================
    public class Intersection
    {
        private readonly LinkedQueue<Car>[] queues = new LinkedQueue<Car>[4];
        public readonly Graph Roads = new Graph(4);                 // хамт ногоон асах чиглэлүүд
        private readonly ArrayStack<int> accidents = new ArrayStack<int>(2); // осол гарсан чиглэлүүд

        public Intersection()
        {
            for (int d = 0; d < 4; d++) queues[d] = new LinkedQueue<Car>();
            Roads.AddEdge(Dir.North, Dir.South);
            Roads.AddEdge(Dir.East, Dir.West);
        }

        public LinkedQueue<Car> Queue(int d) { return queues[d]; }
        public bool IsBlocked(int d) { return Roads.IsBlocked(d); }
        public int ActiveAccidents { get { return accidents.Count; } }

        public int TotalWaiting
        {
            get
            {
                int n = 0;
                for (int d = 0; d < 4; d++) n += queues[d].Count;
                return n;
            }
        }

        // №7 Осол: чиглэлийг хаана
        public bool Block(int d)
        {
            if (Roads.IsBlocked(d)) return false;
            Roads.SetBlocked(d, true);
            accidents.Push(d);
            return true;
        }

        // Хамгийн сүүлийн ослыг арилгана (LIFO). Буцаах утга: чиглэл, осол байхгүй бол -1
        public int ClearLastAccident()
        {
            if (accidents.IsEmpty) return -1;
            int d = accidents.Pop();
            Roads.SetBlocked(d, false);
            return d;
        }
    }

    // =====================================================================
    // №4 Түгжрэлийн түвшин (дарааллын уртаар)
    // =====================================================================
    public static class Congestion
    {
        public static readonly string[] Names = { "Бага", "Дунд", "Их" };
        public const int MediumFrom = 5;   // 5+ машин = Дунд
        public const int HighFrom = 10;    // 10+ машин = Их

        public static int Of(int queueLength)
        {
            if (queueLength >= HighFrom) return 2;
            if (queueLength >= MediumFrom) return 1;
            return 0;
        }
    }

    // =====================================================================
    // Гэрлэн дохио: Хойд-Урд (axis 0) ба Зүүн-Баруун (axis 1) ээлжлэнэ.
    // Хамт ногоон асах чиглэлийг графаас авна (axis чиглэл + түүний хөрш).
    // =====================================================================
    public class TrafficLight
    {
        private readonly Intersection x;
        private readonly Config cfg;
        private int axis;          // 0 = Хойд-Урд, 1 = Зүүн-Баруун
        private bool yellow;
        private int remaining;

        public int Remaining { get { return remaining; } }
        public bool IsYellow { get { return yellow; } }

        public TrafficLight(Intersection x, Config cfg)
        {
            this.x = x;
            this.cfg = cfg;
            axis = 0;
            yellow = false;
            remaining = Math.Max(1, cfg.Green);
        }

        private bool InGroup(int d)
        {
            return d == axis || x.Roads.HasEdge(axis, d);
        }

        private bool AxisClosed(int a)
        {
            return x.IsBlocked(a) && x.IsBlocked(a + 2);
        }

        public bool IsGreen(int d)
        {
            return !yellow && InGroup(d) && !x.IsBlocked(d);
        }

        public string ColorOf(int d)
        {
            if (InGroup(d) && !x.IsBlocked(d)) return yellow ? "Шар" : "Ногоон";
            return "Улаан";
        }

        public string Describe()
        {
            string axisName = axis == 0 ? "Хойд-Урд" : "Зүүн-Баруун";
            return axisName + " " + (yellow ? "ШАР" : "НОГООН") + " (үлдсэн " + remaining + "с)";
        }

        // Алхам 2: хугацааг 1-ээр хасна, дуусвал дараагийн төлөвт шилжинэ
        public void Tick()
        {
            // Одоогийн тэнхлэг бүтэн хаагдсан, нөгөө нь нээлттэй бол хүлээлгүй солино
            if (AxisClosed(axis) && !AxisClosed(1 - axis))
            {
                SwitchAxis();
                return;
            }

            remaining--;
            if (remaining > 0) return;

            if (!yellow)
            {
                yellow = true;
                remaining = Math.Max(1, cfg.Yellow);
            }
            else
            {
                SwitchAxis();
            }
        }

        private void SwitchAxis()
        {
            axis = 1 - axis;
            yellow = false;
            remaining = Math.Max(1, cfg.Green);
        }
    }

    // =====================================================================
    // Симуляц. 1 алхам = 1 секунд.
    // Алхам: 1) машин ирэх 2) гэрлийн хугацаа хасах 3) ногоон чиглэлээс нэвтрүүлэх 4) статистик
    // =====================================================================
    public class Simulation
    {
        public readonly Config Cfg;
        public Intersection X { get; private set; }
        public TrafficLight Light { get; private set; }
        public int Step { get; private set; }
        public int Arrived { get; private set; }

        // Статистик (чиглэл тус бүрээр)
        public int[] Passed = new int[4];
        public long[] TotalWait = new long[4];
        public int[] MaxQueue = new int[4];
        public int[] Diverted = new int[4];   // осолтой чиглэлд ирээд буцсан машин

        private Random rnd;
        private int nextId;

        // №6: ачааллын үеүд (Өглөө, Өдөр, Орой) - чиглэл бүрийн магадлалын үржвэр
        public static readonly string[] PeriodNames = { "Өглөө", "Өдөр", "Орой" };
        private static readonly double[][] PeriodFactor =
        {
            new double[] { 1.6, 1.0, 0.6, 1.0 },   // Өглөө: Хойд ачаалалтай
            new double[] { 0.7, 0.7, 0.7, 0.7 },   // Өдөр: сул
            new double[] { 0.6, 1.0, 1.6, 1.0 }    // Орой: Урд ачаалалтай
        };

        public Simulation(Config cfg)
        {
            Cfg = cfg;
            Reset();
        }

        public void Reset()
        {
            rnd = new Random(Cfg.Seed);
            nextId = 1;
            Step = 0;
            Arrived = 0;
            X = new Intersection();
            Light = new TrafficLight(X, Cfg);
            Passed = new int[4];
            TotalWait = new long[4];
            MaxQueue = new int[4];
            Diverted = new int[4];
        }

        // 0 = Өглөө, 1 = Өдөр, 2 = Орой
        public static int PeriodOf(int step, int periodLength)
        {
            if (periodLength < 1) periodLength = 1;
            return ((step - 1) / periodLength) % 3;
        }

        public double ArrivalProbability(int d, int step)
        {
            double p = Cfg.Prob[d];
            if (Cfg.Rush)
            {
                p *= PeriodFactor[PeriodOf(step, Cfg.PeriodLength)][d];
                if (p > 1.0) p = 1.0;
            }
            return p;
        }

        public string CurrentPeriodName
        {
            get { return PeriodNames[PeriodOf(Step == 0 ? 1 : Step, Cfg.PeriodLength)]; }
        }

        public void RunOneStep()
        {
            Step++;

            // 1. Чиглэл бүрт машин ирэх эсэх
            for (int d = 0; d < 4; d++)
                if (rnd.NextDouble() < ArrivalProbability(d, Step))
                    AddCar(d);

            // 2. Гэрлийн хугацаа
            Light.Tick();

            // 3. Ногоон чиглэлээс машин нэвтэрнэ
            PassCars();

            // 4. Статистик
            for (int d = 0; d < 4; d++)
                if (X.Queue(d).Count > MaxQueue[d]) MaxQueue[d] = X.Queue(d).Count;
        }

        // Ногоон чиглэл бүрээс 1 машин нэвтрүүлнэ
        private void PassCars()
        {
            for (int d = 0; d < 4; d++)
            {
                if (Light.IsGreen(d) && !X.Queue(d).IsEmpty)
                {
                    Car c = X.Queue(d).Dequeue();
                    Passed[d]++;
                    TotalWait[d] += Step - c.ArrivalStep;
                }
            }
        }

        public void Run(int steps)
        {
            for (int i = 0; i < steps; i++) RunOneStep();
        }

        // Машин нэмнэ (санамсаргүй болон гараар). Осолтой чиглэлд нэмэгдэхгүй.
        public bool AddCar(int d)
        {
            if (X.IsBlocked(d))
            {
                Diverted[d]++;
                return false;
            }
            Car c = new Car();
            c.Id = nextId++;
            c.ArrivalStep = Step;
            X.Queue(d).Enqueue(c);
            Arrived++;
            return true;
        }

        public int TotalPassed()
        {
            int n = 0;
            for (int d = 0; d < 4; d++) n += Passed[d];
            return n;
        }

        // Бүх чиглэлийн нийт дундаж хүлээлт (секунд)
        public double OverallAvgWait()
        {
            long wait = 0;
            int cars = 0;
            for (int d = 0; d < 4; d++)
            {
                wait += TotalWait[d];
                cars += Passed[d];
            }
            return cars == 0 ? 0.0 : (double)wait / cars;
        }

        public double AvgWait(int d)
        {
            return Passed[d] == 0 ? 0.0 : (double)TotalWait[d] / Passed[d];
        }
    }
}