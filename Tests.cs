using System;

namespace TrafficSim
{
    // Энгийн тестийн ажиллуулагч. Ажиллуулах: dotnet run -- test
    public static class TestRunner
    {
        private static int passed, failed;

        private static void Run(string name, Action body)
        {
            try { body(); passed++; Console.WriteLine("  [OK]   " + name); }
            catch (Exception e) { failed++; Console.WriteLine("  [FAIL] " + name + " -> " + e.Message); }
        }

        private static void IsTrue(bool cond, string msg)
        {
            if (!cond) throw new Exception(msg);
        }

        private static void AreEqual<T>(T expected, T actual, string msg)
        {
            if (!Equals(expected, actual))
                throw new Exception(msg + ": хүлээсэн=" + expected + ", гарсан=" + actual);
        }

        private static void Throws<TEx>(Action body, string msg) where TEx : Exception
        {
            try { body(); }
            catch (TEx) { return; }
            throw new Exception(msg + ": алдаа гарсангүй");
        }

        private static string Summary(Simulation s)
        {
            string r = "";
            for (int d = 0; d < 4; d++) r += s.Passed[d] + "/" + s.X.Queue(d).Count + "/" + s.TotalWait[d] + ";";
            return r;
        }

        // Бүх магадлал 0 тохиргоо (гараар машин нэмэх тестэд)
        private static Config Quiet()
        {
            Config c = new Config();
            for (int d = 0; d < 4; d++) c.Prob[d] = 0;
            return c;
        }

        public static int RunAll()
        {
            Console.WriteLine("== LinkedQueue ==");
            Run("FIFO дараалал", () =>
            {
                var q = new LinkedQueue<int>();
                q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
                AreEqual(1, q.Dequeue(), "1");
                AreEqual(2, q.Dequeue(), "2");
                AreEqual(3, q.Dequeue(), "3");
            });
            Run("хоосноос Dequeue/Peek алдаа өгнө", () =>
            {
                var q = new LinkedQueue<int>();
                Throws<InvalidOperationException>(() => q.Dequeue(), "Dequeue");
                Throws<InvalidOperationException>(() => q.Peek(), "Peek");
            });
            Run("сүүлчийн элемент гарсны дараа дахин Enqueue", () =>
            {
                var q = new LinkedQueue<int>();
                q.Enqueue(7); q.Dequeue();
                q.Enqueue(8); q.Enqueue(9);
                AreEqual(8, q.Dequeue(), "8");
                AreEqual(9, q.Dequeue(), "9");
            });
            Run("Remove эхний/дунд/сүүлийн элемент", () =>
            {
                var q = new LinkedQueue<int>();
                for (int i = 1; i <= 5; i++) q.Enqueue(i);
                IsTrue(q.Remove(v => v == 1), "эхний");
                IsTrue(q.Remove(v => v == 3), "дунд");
                IsTrue(q.Remove(v => v == 5), "сүүлийн");
                q.Enqueue(6);
                AreEqual(3, q.Count, "Count");
                AreEqual(2, q.Dequeue(), "2");
                AreEqual(4, q.Dequeue(), "4");
                AreEqual(6, q.Dequeue(), "6");
            });
            Run("байхгүй элемент хайх/устгах", () =>
            {
                var q = new LinkedQueue<int>();
                q.Enqueue(1);
                IsTrue(!q.Contains(v => v == 99), "Contains");
                IsTrue(!q.Remove(v => v == 99), "Remove");
                AreEqual(1, q.Count, "Count");
            });
            Run("давхардсан утга: Remove зөвхөн эхнийг устгана", () =>
            {
                var q = new LinkedQueue<int>();
                q.Enqueue(5); q.Enqueue(5);
                q.Remove(v => v == 5);
                AreEqual(1, q.Count, "Count");
            });

            Console.WriteLine("== ArrayStack ==");
            Run("LIFO дараалал", () =>
            {
                var s = new ArrayStack<int>();
                s.Push(1); s.Push(2); s.Push(3);
                AreEqual(3, s.Pop(), "3");
                AreEqual(2, s.Pop(), "2");
                AreEqual(1, s.Pop(), "1");
            });
            Run("хоосноос Pop/Peek алдаа өгнө", () =>
            {
                var s = new ArrayStack<int>();
                Throws<InvalidOperationException>(() => s.Pop(), "Pop");
                Throws<InvalidOperationException>(() => s.Peek(), "Peek");
            });
            Run("дүүрсэн массив автоматаар томорно", () =>
            {
                var s = new ArrayStack<int>(2);
                for (int i = 0; i < 100; i++) s.Push(i);
                AreEqual(100, s.Count, "Count");
                IsTrue(s.Capacity >= 100, "Capacity");
                for (int i = 99; i >= 0; i--) AreEqual(i, s.Pop(), "Pop");
            });
            Run("Peek устгахгүй", () =>
            {
                var s = new ArrayStack<int>();
                s.Push(1); s.Push(2);
                AreEqual(2, s.Peek(), "Peek");
                AreEqual(2, s.Count, "Count");
            });
            Run("давхардсан утга", () =>
            {
                var s = new ArrayStack<int>();
                s.Push(4); s.Push(4);
                s.Pop();
                AreEqual(1, s.Count, "Count");
                AreEqual(4, s.Peek(), "Peek");
            });
            Run("байхгүй элемент хайх, Clear", () =>
            {
                var s = new ArrayStack<int>();
                s.Push(1);
                IsTrue(!s.Contains(v => v == 99), "байхгүй");
                IsTrue(s.Contains(v => v == 1), "байгаа");
                s.Clear();
                IsTrue(s.IsEmpty, "Clear");
            });

            Console.WriteLine("== Graph ==");
            Run("AddEdge/HasEdge хоёр талдаа", () =>
            {
                var g = new Graph(4);
                IsTrue(g.AddEdge(0, 2), "нэмэгдсэн");
                IsTrue(g.HasEdge(0, 2) && g.HasEdge(2, 0), "хоёр талдаа");
                IsTrue(!g.HasEdge(0, 1), "байхгүй ирмэг");
            });
            Run("давхардсан ирмэг нэмэгдэхгүй", () =>
            {
                var g = new Graph(3);
                IsTrue(g.AddEdge(0, 1), "эхний");
                IsTrue(!g.AddEdge(1, 0), "давхардсан");
                IsTrue(!g.AddEdge(2, 2), "өөрөө өөр рүүгээ");
            });
            Run("RemoveEdge: байгаа ба байхгүй", () =>
            {
                var g = new Graph(3);
                g.AddEdge(0, 1);
                IsTrue(!g.RemoveEdge(1, 2), "байхгүй");
                IsTrue(g.RemoveEdge(0, 1), "байгаа");
                IsTrue(!g.HasEdge(1, 0), "устсан");
            });
            Run("буруу индекс алдаа өгнө", () =>
            {
                var g = new Graph(2);
                Throws<ArgumentOutOfRangeException>(() => g.AddEdge(0, 5), "AddEdge");
                Throws<ArgumentOutOfRangeException>(() => g.IsBlocked(-1), "IsBlocked");
            });
            Run("SetBlocked / IsBlocked", () =>
            {
                var g = new Graph(2);
                IsTrue(!g.IsBlocked(1), "эхэндээ нээлттэй");
                g.SetBlocked(1, true);
                IsTrue(g.IsBlocked(1), "хаагдсан");
                g.SetBlocked(1, false);
                IsTrue(!g.IsBlocked(1), "дахин нээгдсэн");
            });

            Console.WriteLine("== Симуляц ==");
            Run("ижил seed -> ижил үр дүн, Reset-ийн дараа ч ижил", () =>
            {
                Simulation a = new Simulation(new Config());
                a.Run(100);
                Simulation b = new Simulation(new Config());
                b.Run(100);
                AreEqual(Summary(a), Summary(b), "хоёр ажиллуулалт");
                a.Reset();
                a.Run(100);
                AreEqual(Summary(b), Summary(a), "Reset-ийн дараа");
            });
            Run("ирсэн = нэвтэрсэн + хүлээж буй", () =>
            {
                Simulation s = new Simulation(new Config());
                s.Run(300);
                AreEqual(s.Arrived, s.TotalPassed() + s.X.TotalWaiting, "тэнцвэр");
            });
            Run("гэрэл: зөрчилтэй чиглэл хэзээ ч зэрэг ногоон болохгүй", () =>
            {
                Config c = new Config();
                c.Rush = true;
                c.PeriodLength = 50;
                Simulation s = new Simulation(c);
                for (int i = 0; i < 1000; i++)
                {
                    if (i % 37 == 0) s.X.Block((i / 37) % 4);
                    if (i % 53 == 0) s.X.ClearLastAccident();
                    s.RunOneStep();
                    bool ns = s.Light.IsGreen(0) || s.Light.IsGreen(2);
                    bool ew = s.Light.IsGreen(1) || s.Light.IsGreen(3);
                    IsTrue(!(ns && ew), "зөрчил алхам " + i);
                }
            });
            Run("гэрэл: хоёр тэнхлэг ээлжлэн ногоон болно", () =>
            {
                Simulation s = new Simulation(Quiet());
                bool ns = false, ew = false;
                for (int i = 0; i < 40; i++)
                {
                    s.RunOneStep();
                    if (s.Light.IsGreen(0) && s.Light.IsGreen(2)) ns = true;
                    if (s.Light.IsGreen(1) && s.Light.IsGreen(3)) ew = true;
                }
                IsTrue(ns, "Хойд-Өмнөд");
                IsTrue(ew, "Дорнод-Баруун");
            });
            Run("№7 осол: хаагдсан чиглэлээс машин нэвтрэхгүй, бусад нэвтэрнэ", () =>
            {
                Simulation s = new Simulation(Quiet());
                for (int i = 0; i < 5; i++) s.AddCar(Dir.North);
                for (int i = 0; i < 3; i++) s.AddCar(Dir.South);
                s.X.Block(Dir.North);
                s.Run(40);
                AreEqual(0, s.Passed[Dir.North], "Хойд нэвтрээгүй");
                AreEqual(5, s.X.Queue(Dir.North).Count, "Хойд дараалал");
                AreEqual(3, s.Passed[Dir.South], "Өмнөд нэвтэрсэн");
            });
            Run("№7 осол: осолтой чиглэлд ирсэн машин буцна", () =>
            {
                Simulation s = new Simulation(Quiet());
                s.X.Block(Dir.East);
                IsTrue(!s.AddCar(Dir.East), "нэмэгдэхгүй");
                AreEqual(1, s.Diverted[Dir.East], "Diverted");
            });
            Run("№7 осол: стекээс LIFO дарааллаар арилна", () =>
            {
                Intersection x = new Intersection();
                x.Block(0); x.Block(1); x.Block(2);
                IsTrue(!x.Block(1), "давхар хаах боломжгүй");
                AreEqual(2, x.ClearLastAccident(), "сүүлийнх");
                AreEqual(1, x.ClearLastAccident(), "дараагийнх");
                AreEqual(0, x.ClearLastAccident(), "эхнийх");
                AreEqual(-1, x.ClearLastAccident(), "хоосон стек");
                IsTrue(!x.IsBlocked(0) && !x.IsBlocked(1) && !x.IsBlocked(2), "бүгд нээгдсэн");
            });
            Run("№7 осол: бүх чиглэл хаагдсан үед ч алдаагүй ажиллана", () =>
            {
                Simulation s = new Simulation(Quiet());
                for (int d = 0; d < 4; d++) s.X.Block(d);
                s.Run(30);
                AreEqual(0, s.TotalPassed(), "нэвтрээгүй");
            });
            Run("№4 түгжрэлийн түвшин", () =>
            {
                AreEqual(0, Congestion.Of(0), "0");
                AreEqual(0, Congestion.Of(4), "4");
                AreEqual(1, Congestion.Of(5), "5");
                AreEqual(1, Congestion.Of(9), "9");
                AreEqual(2, Congestion.Of(10), "10");
            });
            Run("№6 оргил ачаалал: үеүд ээлжилнэ", () =>
            {
                AreEqual(0, Simulation.PeriodOf(1, 10), "алхам 1 Өглөө");
                AreEqual(0, Simulation.PeriodOf(10, 10), "алхам 10 Өглөө");
                AreEqual(1, Simulation.PeriodOf(11, 10), "алхам 11 Өдөр");
                AreEqual(2, Simulation.PeriodOf(21, 10), "алхам 21 Орой");
                AreEqual(0, Simulation.PeriodOf(31, 10), "алхам 31 дахин Өглөө");
            });
            Run("№6 оргил ачаалал: магадлал 1-ээс хэтрэхгүй, унтраастай үед өөрчлөгдөхгүй", () =>
            {
                Config c = new Config();
                for (int d = 0; d < 4; d++) c.Prob[d] = 0.9;
                Simulation s = new Simulation(c);
                AreEqual(0.9, s.ArrivalProbability(Dir.North, 1), "унтраастай");
                c.Rush = true;
                AreEqual(1.0, s.ArrivalProbability(Dir.North, 1), "0.9 x 1.6 -> 1.0");
                IsTrue(s.ArrivalProbability(Dir.South, 1) < 0.6, "0.9 x 0.6 = 0.54");
            });
            Run("№6 оргил ачаалал: Өглөө Хойд чиглэлд илүү олон машин ирнэ", () =>
            {
                Config c = new Config();
                c.Rush = true;
                c.PeriodLength = 200;
                Simulation s = new Simulation(c);
                s.Run(150);
                int north = s.Passed[Dir.North] + s.X.Queue(Dir.North).Count;
                int south = s.Passed[Dir.South] + s.X.Queue(Dir.South).Count;
                IsTrue(north > south, "Хойд=" + north + ", Өмнөд=" + south);
            });

            Console.WriteLine();
            Console.WriteLine("Нийт: " + (passed + failed) + ", Амжилттай: " + passed + ", Алдаатай: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
