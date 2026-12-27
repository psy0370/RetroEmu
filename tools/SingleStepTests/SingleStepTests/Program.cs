using System.Text.Json;
using RetroEmu.Core.Z80;
using SingleStepTests.Dto;

namespace SingleStepTests
{
    public class Program
    {
        private const ushort ComLoadAddress = 0x0100;

        public static void Main(string[] args)
        {
            if (args.Length == 0 || !Directory.Exists(args[0]))
            {
                Console.WriteLine("テストケースを置いてあるパスを指定してください。");
                return;
            }
            var jsonPathList = Directory.GetFiles(args[0], "*.json");

            foreach (var jsonPath in jsonPathList)
            {
                TestCase[] testCases;

                Console.Write(Path.GetFileName(jsonPath));

                try
                {
                    var jsonBody = File.ReadAllBytes(jsonPath);
                    testCases = JsonSerializer.Deserialize<TestCase[]>(jsonBody) ?? [];
                }
                catch (Exception ex)
                {
                    Console.WriteLine($" - skip ({ex.GetType().Name})");
                    continue;
                }

                Console.WriteLine();
                foreach (var testCase in testCases)
                {
                    RunSingleTest(testCase);
                }
            }
        }

        private static void RunSingleTest(TestCase testCase)
        {
            Console.Write($"    {testCase.Name}");

            var bus = new Bus(testCase);
            var cpu = new Z80Cpu(bus, bus);
            bus.GetTick = t => t - (cpu.State.RequiredTStates - 1);
            cpu.Reset();
            ApplyState(cpu, testCase.Initial!);

            try
            {
                // Cycles配列の長さ（Tステート数）だけ1クロックずつ進める
                for (var ticks = 0; ticks < testCase.Cycles.Length; ticks++)
                {
                    bus.CurrentTick = ticks;
                    cpu.Tick();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($" - {ex.GetType().Name} occur");
            }

            // 命令終了後のレジスタ・RAMの検証
            if (cpu.State.MachineCycle != MachineCycleKind.OpCodeFetch || cpu.State.ElapsedTStates != 0)
            {
                Console.WriteLine(" - ng (not cycle boundary)");
            }

            if (AssertState(cpu, testCase.Final!, out var stateFailure) &
                AssertMemory(bus, testCase.Final!, out var memoryFailure) &
                AssertAccess(bus, testCase, out var accessFailure))
            {
                Console.WriteLine(" - ok");
                return;
            }

            Console.WriteLine(" - ng (actual value mismatch)");
            foreach (var text in stateFailure)
            {
                Console.WriteLine(text);
            }
            foreach (var text in memoryFailure)
            {
                Console.WriteLine(text);
            }
            if (!string.IsNullOrEmpty(accessFailure))
            {
                Console.WriteLine(accessFailure);
            }
        }

        private static void ApplyState(Z80Cpu cpu, CpuState state)
        {
            cpu.State.PC = state.Pc;
            cpu.State.SP = state.Sp;
            cpu.State.A = state.A;
            cpu.State.B = state.B;
            cpu.State.C = state.C;
            cpu.State.D = state.D;
            cpu.State.E = state.E;
            cpu.State.F = state.F;
            cpu.State.H = state.H;
            cpu.State.L = state.L;
            cpu.State.I = state.I;
            cpu.State.R = state.R;
            cpu.State.PrevInstructionEi = ConvertToBool(state.Ei);
            cpu.State.WZ = state.Wz;
            cpu.State.IX = state.Ix;
            cpu.State.IY = state.Iy;
            cpu.State.AltAF = state.Af_;
            cpu.State.AltBC = state.Bc_;
            cpu.State.AltDE = state.De_;
            cpu.State.AltHL = state.Hl_;
            cpu.State.IM = ConvertToInterruptMode(state.Im);
            cpu.State.PrevInstructionLdAIR = ConvertToBool(state.P);
            cpu.State.Q = state.Q;
            cpu.State.IFF1 = ConvertToBool(state.Iff1);
            cpu.State.IFF2 = ConvertToBool(state.Iff2);
            cpu.State.FlagsWritten = false;
        }

        private static bool AssertState(Z80Cpu cpu, CpuState state, out List<string> failure)
        {
            failure = [];

            if (cpu.State.PC != state.Pc)
            {
                failure.Add(ResultText("PC", $"0x{state.Pc:X4}", $"0x{cpu.State.PC:X4}"));
            }
            if (cpu.State.SP != state.Sp)
            {
                failure.Add(ResultText("SP", $"0x{state.Sp:X4}", $"0x{cpu.State.SP:X4}"));
            }
            if (cpu.State.A != state.A)
            {
                failure.Add(ResultText("A", $"0x{state.A:X2}", $"0x{cpu.State.A:X2}"));
            }
            if (cpu.State.B != state.B)
            {
                failure.Add(ResultText("B", $"0x{state.B:X2}", $"0x{cpu.State.B:X2}"));
            }
            if (cpu.State.C != state.C)
            {
                failure.Add(ResultText("C", $"0x{state.C:X2}", $"0x{cpu.State.C:X2}"));
            }
            if (cpu.State.D != state.D)
            {
                failure.Add(ResultText("D", $"0x{state.D:X2}", $"0x{cpu.State.D:X2}"));
            }
            if (cpu.State.E != state.E)
            {
                failure.Add(ResultText("E", $"0x{state.E:X2}", $"0x{cpu.State.E:X2}"));
            }
            if (cpu.State.F != state.F)
            {
                failure.Add(ResultText("F", $"0x{state.F:X2}", $"0x{cpu.State.F:X2}"));
            }
            if (cpu.State.H != state.H)
            {
                failure.Add(ResultText("H", $"0x{state.H:X2}", $"0x{cpu.State.H:X2}"));
            }
            if (cpu.State.L != state.L)
            {
                failure.Add(ResultText("L", $"0x{state.L:X2}", $"0x{cpu.State.L:X2}"));
            }
            if (cpu.State.I != state.I)
            {
                failure.Add(ResultText("I", $"0x{state.I:X2}", $"0x{cpu.State.I:X2}"));
            }
            if (cpu.State.R != state.R)
            {
                failure.Add(ResultText("R", $"0x{state.R:X2}", $"0x{cpu.State.R:X2}"));
            }
            if (cpu.State.PrevInstructionEi != ConvertToBool(state.Ei))
            {
                failure.Add(ResultText(
                    "PrevInstructionEi",
                    ConvertToBool(state.Ei).ToString(),
                    cpu.State.PrevInstructionEi.ToString()
                ));
            }
            if (cpu.State.WZ != state.Wz)
            {
                failure.Add(ResultText("WZ", $"0x{state.Wz:X4}", $"0x{cpu.State.WZ:X4}"));
            }
            if (cpu.State.IX != state.Ix)
            {
                failure.Add(ResultText("IX", $"0x{state.Ix:X4}", $"0x{cpu.State.IX:X4}"));
            }
            if (cpu.State.IY != state.Iy)
            {
                failure.Add(ResultText("IY", $"0x{state.Iy:X4}", $"0x{cpu.State.IY:X4}"));
            }
            if (cpu.State.AltAF != state.Af_)
            {
                failure.Add(ResultText("AltAF", $"0x{state.Af_:X4}", $"0x{cpu.State.AltAF:X4}"));
            }
            if (cpu.State.AltBC != state.Bc_)
            {
                failure.Add(ResultText("AltBC", $"0x{state.Bc_:X4}", $"0x{cpu.State.AltBC:X4}"));
            }
            if (cpu.State.AltDE != state.De_)
            {
                failure.Add(ResultText("AltDE", $"0x{state.De_:X4}", $"0x{cpu.State.AltDE:X4}"));
            }
            if (cpu.State.AltHL != state.Hl_)
            {
                failure.Add(ResultText("AltHL", $"0x{state.Hl_:X4}", $"0x{cpu.State.AltHL:X4}"));
            }
            if (cpu.State.IM != ConvertToInterruptMode(state.Im))
            {
                failure.Add(ResultText("IM", ConvertToInterruptMode(state.Im).ToString(), cpu.State.IM.ToString()));
            }
            if (cpu.State.PrevInstructionLdAIR != ConvertToBool(state.P))
            {
                failure.Add(ResultText(
                    "PrevInstructionLdAIR",
                    ConvertToBool(state.P).ToString(),
                    cpu.State.PrevInstructionLdAIR.ToString()
                ));
            }
            if (cpu.State.Q != state.Q)
            {
                failure.Add(ResultText("Q", $"0x{state.Q:X2}", $"0x{cpu.State.Q:X2}"));
            }
            if (cpu.State.IFF1 != ConvertToBool(state.Iff1))
            {
                failure.Add(ResultText("IFF1", ConvertToBool(state.Iff1).ToString(), cpu.State.IFF1.ToString()));
            }

            if (cpu.State.IFF2 != ConvertToBool(state.Iff2))
            {
                failure.Add(ResultText("IFF2", ConvertToBool(state.Iff2).ToString(), cpu.State.IFF2.ToString()));
            }

            return failure.Count == 0;

            static string ResultText(string name, string expected, string actual) =>
                $"        {name} : {expected} => {actual}";
        }

        private static bool AssertMemory(Bus bus, CpuState state, out List<string> failure)
        {
            failure = [];

            foreach (var (address, data) in state.Ram)
            {
                var d = bus.ReadByte(address, recordHistory: false);
                if (d != data)
                {
                    failure.Add($"        0x{address:X4} : 0x{data:X2} => 0x{d:X2}");
                }
            }

            return failure.Count == 0;
        }

        private static bool AssertAccess(Bus bus, TestCase testCase, out string failure)
        {
            failure = string.Empty;

            var expectedList = ConvertCycles(testCase.Cycles);
            if (expectedList.Count != bus.AccessHistory.Count)
            {
                failure = $"        cycle mismatch";
                return false;
            }

            foreach (var (index, expected) in expectedList.Index())
            {
                var (tick, address, data, pins) = bus.AccessHistory[index];
                if (tick != expected.Tick ||
                    pins != expected.Pins ||
                    address != expected.Address ||
                    data != expected.Data)
                {
                    failure = $"        {expected} => {bus.AccessHistory[index]}";
                    return false;
                }
            }

            return true;
        }

        private static bool ConvertToBool(int value) => value switch
        {
            0 => false,
            1 => true,
            _ => throw new NotSupportedException(),
        };

        private static InterruptMode ConvertToInterruptMode(int value) => value switch
        {
            0 => InterruptMode.IM0,
            1 => InterruptMode.IM1,
            2 => InterruptMode.IM2,
            _ => throw new NotSupportedException(),
        };

        private static List<(int Tick, ushort Address, byte? Data, string Pins)> ConvertCycles(
            (ushort Address, byte? Data, string Pins)[] cycles
        )
        {
            var result = new List<(int Tick, ushort Address, byte? Data, string Pins)>();

            for (var i = 0; i < cycles.Length; i++)
            {
                var (address, data, pins) = cycles[i];

                var isRead = pins is "r-m-" or "r--i";
                var isWrite = pins is "-wm-" or "-w-i";
                var isMemory = pins is "r-m-" or "-wm-";

                if (isRead || isWrite)
                {
                    var targetData = isRead
                        ? (i + 1 < cycles.Length ? cycles[i + 1].Data : data)
                        : data;

                    result.Add((i - (isMemory ? 1 : 2), address, targetData, pins));
                }
            }

            return result;
        }
    }
}
