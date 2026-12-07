using System;
using System.Globalization;
using System.Threading;

namespace TrafficSim
{
    public static class Program
    {
        private static Config cfg = new Config();
        private static Simulation sim;

        // dotnet run                      -> цэс
        // dotnet run -- batch 42 100 0.3  -> seed, алхам, магадлал
        // dotnet run -- test              -> тестүүд
        public static int Main(string[] args)
        {
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch (Exception) { }

            if (args.Length > 0 && args[0] == "test") return TestRunner.RunAll();

            if (args.Length > 0 && args[0] == "batch")
            {
                int seed = 42, steps = 100;
                double p = 0.3;
                if (args.Length > 1) int.TryParse(args[1], out seed);
                if (args.Length > 2) int.TryParse(args[2], out steps);
                if (args.Length > 3) double.TryParse(args[3].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out p);
                cfg.Seed = seed;
                for (int d = 0; d < 4; d++) cfg.Prob[d] = p;
                sim = new Simulation(cfg);
                sim.Run(steps);
                PrintStatus();
                return 0;
            }

            sim = new Simulation(cfg);
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== Замын хөдөлгөөний симуляц | алхам: " + sim.Step + " ===");
                Console.WriteLine("1. Тохиргоо");
                Console.WriteLine("2. Эхлүүлэх / үргэлжлүүлэх (дурын товч = зогсоох)");
                Console.WriteLine("3. Хурдан ажиллуулах (N алхам)");
                Console.WriteLine("4. Машин гараар нэмэх");
                Console.WriteLine("5. Осол үүсгэх (чиглэл хаах)");
                Console.WriteLine("6. Сүүлийн ослыг арилгах");
                Console.WriteLine("7. Статистик харах");
                Console.WriteLine("8. Дахин эхлүүлэх");
                Console.WriteLine("0. Гарах");
                Console.Write("Сонголт: ");
                string choice = Console.ReadLine();
                if (choice == null) return 0;

                switch (choice.Trim())
                {
                    case "1": Setup(); break;
                    case "2": LiveRun(); break;
                    case "3": sim.Run(ReadInt("Хэдэн алхам", 100, 1, 10000000)); PrintStatus(); break;
                    case "4": AddCars(); break;
                    case "5": CreateAccident(); break;
                    case "6": ClearAccident(); break;
                    case "7": PrintStatus(); break;
                    case "8": sim.Reset(); Console.WriteLine("Дахин эхэллээ (seed=" + cfg.Seed + ")."); break;
                    case "0": return 0;
                    default: Console.WriteLine("Буруу сонголт."); break;
                }
            }
        }

        private static void Setup()
        {
            int oldSeed = cfg.Seed;
            cfg.Seed = ReadInt("Seed", cfg.Seed, 0, 1000000000);
            double p = ReadDouble("Машин ирэх магадлал, бүх чиглэлд (0-1)", cfg.Prob[0], 0, 1);
            for (int d = 0; d < 4; d++) cfg.Prob[d] = p;
            cfg.Green = ReadInt("Ногоон гэрэл (сек)", cfg.Green, 1, 300);
            cfg.Yellow = ReadInt("Шар гэрэл (сек)", cfg.Yellow, 1, 30);
            cfg.Rush = ReadYesNo("Оргил ачаалал (өглөө/өдөр/орой) асаах уу", cfg.Rush);
            if (cfg.Rush) cfg.PeriodLength = ReadInt("  Үе тус бүрийн урт (алхам)", cfg.PeriodLength, 1, 100000);

            if (cfg.Seed != oldSeed) sim.Reset();
            Console.WriteLine("Тохиргоо хадгалагдлаа.");
        }

        private static void LiveRun()
        {
            int steps = ReadInt("Хэдэн алхам (0 = товч дартал)", 0, 0, 1000000);
            int delay = ReadInt("Алхам хоорондын саатал (мс)", 300, 0, 5000);
            Console.WriteLine("Дурын товч дарвал зогсоно...");
            int done = 0;
            while (steps == 0 || done < steps)
            {
                if (KeyPressed()) { Console.ReadKey(true); break; }
                sim.RunOneStep();
                done++;
                string line = "t=" + sim.Step.ToString().PadLeft(4) + " | " + sim.Light.Describe() + " | ";
                if (cfg.Rush) line += sim.CurrentPeriodName + " | ";
                line += "Дараалал: ";
                for (int d = 0; d < 4; d++)
                    line += Dir.Names[d].Substring(0, 1) + sim.X.Queue(d).Count + (sim.X.IsBlocked(d) ? "!" : "") + " ";
                Console.WriteLine(line + "| Нэвтэрсэн: " + sim.TotalPassed());
                if (delay > 0) Thread.Sleep(delay);
            }
            PrintStatus();
        }

        private static void AddCars()
        {
            int d = ReadDirection();
            int n = ReadInt("Хэдэн машин", 1, 1, 1000);
            int added = 0;
            for (int i = 0; i < n; i++) if (sim.AddCar(d)) added++;
            Console.WriteLine(Dir.Names[d] + ": " + added + " машин нэмлээ" + (added < n ? " (осолтой тул " + (n - added) + " буцлаа)" : "") + ".");
        }

        private static void CreateAccident()
        {
            int d = ReadDirection();
            if (sim.X.Block(d)) Console.WriteLine(Dir.Names[d] + " чиглэл хаагдлаа.");
            else Console.WriteLine("Энэ чиглэл аль хэдийн хаагдсан.");
        }

        private static void ClearAccident()
        {
            int d = sim.X.ClearLastAccident();
            if (d >= 0) Console.WriteLine(Dir.Names[d] + " чиглэл нээгдлээ.");
            else Console.WriteLine("Идэвхтэй осол алга.");
        }

        private static void PrintStatus()
        {
            Console.WriteLine();
            Console.WriteLine("---- Төлөв (алхам " + sim.Step + ") ----");
            Console.WriteLine("Гэрэл: " + sim.Light.Describe());
            if (cfg.Rush) Console.WriteLine("Ачааллын үе: " + sim.CurrentPeriodName);
            Console.WriteLine();
            Console.WriteLine("Чиглэл".PadRight(9) + "Дохио".PadRight(8) + "Хүлээж буй".PadRight(12) + "Нэвтэрсэн".PadRight(11) +
                "Дундаж хүлээлт".PadRight(16) + "Дээд".PadRight(6) + "Түгжрэл".PadRight(9) + "Тэмдэглэл");
            for (int d = 0; d < 4; d++)
            {
                string note = sim.X.IsBlocked(d) ? "ОСОЛ" : "";
                if (sim.Diverted[d] > 0) note += " (" + sim.Diverted[d] + " машин буцсан)";
                Console.WriteLine(
                    Dir.Names[d].PadRight(9) +
                    sim.Light.ColorOf(d).PadRight(8) +
                    sim.X.Queue(d).Count.ToString().PadRight(12) +
                    sim.Passed[d].ToString().PadRight(11) +
                    (sim.AvgWait(d).ToString("F1", CultureInfo.InvariantCulture) + "с").PadRight(16) +
                    sim.MaxQueue[d].ToString().PadRight(6) +
                    Congestion.Names[Congestion.Of(sim.X.Queue(d).Count)].PadRight(9) +
                    note);
            }
            Console.WriteLine();
            Console.WriteLine("Нийт нэвтэрсэн: " + sim.TotalPassed() + " | Нийт хүлээж буй: " + sim.X.TotalWaiting + " | Нийт ирсэн: " + sim.Arrived);
            Console.WriteLine("Нийт дундаж хүлээлт: " + sim.OverallAvgWait().ToString("F1", CultureInfo.InvariantCulture) + "с");
        }

        // ---------------- оролтын туслахууд ----------------
        private static bool KeyPressed()
        {
            try { return Console.KeyAvailable; }
            catch (InvalidOperationException) { return false; }
        }

        private static int ReadDirection()
        {
            Console.WriteLine("Чиглэл: 1=Хойд 2=Зүүн 3=Урд 4=Баруун");
            return ReadInt("Чиглэл", 1, 1, 4) - 1;
        }

        private static int ReadInt(string prompt, int def, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt + " [" + def + "]: ");
                string s = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(s)) return def;
                int v;
                if (int.TryParse(s.Trim(), out v) && v >= min && v <= max) return v;
                Console.WriteLine("Буруу утга (" + min + " - " + max + ").");
            }
        }

        private static double ReadDouble(string prompt, double def, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt + " [" + def.ToString(CultureInfo.InvariantCulture) + "]: ");
                string s = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(s)) return def;
                double v;
                if (double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= min && v <= max)
                    return v;
                Console.WriteLine("Буруу утга (" + min + " - " + max + ").");
            }
        }

        private static bool ReadYesNo(string prompt, bool def)
        {
            Console.Write(prompt + " (т/ү) [" + (def ? "т" : "ү") + "]: ");
            string s = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(s)) return def;
            s = s.Trim().ToLowerInvariant();
            return s == "т" || s == "t" || s == "y" || s == "1";
        }
    }
}