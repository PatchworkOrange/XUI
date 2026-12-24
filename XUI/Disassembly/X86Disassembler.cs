namespace XUI.Disassembly;

/// <summary>
/// Best-effort linear-sweep x86/x64 disassembler for display and analysis.
/// Covers the common instruction forms (prefixes, ModRM/SIB basics, branches,
/// mov/add/xor/cmp/test/lea immediates, push/pop, string ops prefixes).
/// Not a validating decoder; unknown opcodes decode as <c>db</c> single bytes.
/// </summary>
public static class X86Disassembler
{
    public static List<DisasmInstruction> Disassemble(byte[] data, int start, int length, ulong baseVa, bool x64)
    {
        var list = new List<DisasmInstruction>();
        int end = Math.Min(data.Length, start + Math.Max(0, length));
        int i = Math.Max(0, start);
        int safety = 0;
        while (i < end && safety++ < 2_000_000)
        {
            ulong va = baseVa + (ulong)(i - start);
            int opStart = i;
            bool rexW = false;
            bool rex = false;
            bool pref66 = false;
            bool rep = false;
            bool repne = false;
            bool lockPref = false;

            bool prefixing = true;
            while (prefixing && i < end)
            {
                byte p = data[i];
                if (x64 && p >= 0x40 && p <= 0x4F)
                {
                    rex = true;
                    rexW = (p & 0x08) != 0;
                    i++;
                    continue;
                }

                switch (p)
                {
                    case 0x66:
                        pref66 = true;
                        i++;
                        break;
                    case 0x67:
                        i++;
                        break;
                    case 0xF0:
                        lockPref = true;
                        i++;
                        break;
                    case 0xF2:
                        repne = true;
                        i++;
                        break;
                    case 0xF3:
                        rep = true;
                        i++;
                        break;
                    case 0x2E:
                    case 0x36:
                    case 0x3E:
                    case 0x26:
                    case 0x64:
                    case 0x65:
                        if (!x64)
                        {
                            i++;
                            break;
                        }

                        prefixing = false;
                        break;
                    default:
                        prefixing = false;
                        break;
                }
            }

            if (i >= end)
            {
                break;
            }

            byte op = data[i++];
            string mnem = "";
            string operands = "";
            ulong? target = null;

            if (op == 0x90)
            {
                mnem = "nop";
            }
            else if (op == 0xC3)
            {
                mnem = "ret";
            }
            else if (op == 0xCC)
            {
                mnem = "int3";
            }
            else if (op == 0xC9)
            {
                mnem = "leave";
            }
            else if (op >= 0x50 && op <= 0x57)
            {
                mnem = "push";
                operands = RegName(op - 0x50, true, rex, rexW, x64);
            }
            else if (op >= 0x58 && op <= 0x5F)
            {
                mnem = "pop";
                operands = RegName(op - 0x58, true, rex, rexW, x64);
            }
            else if (op == 0xE8 && i + 4 <= end)
            {
                int rel = BitConverter.ToInt32(data, i);
                i += 4;
                ulong tgt = va + (ulong)(i - opStart) + (ulong)rel;
                mnem = "call";
                operands = $"0x{tgt:X}";
                target = tgt;
            }
            else if (op == 0xE9 && i + 4 <= end)
            {
                int rel = BitConverter.ToInt32(data, i);
                i += 4;
                ulong tgt = va + (ulong)(i - opStart) + (ulong)rel;
                mnem = "jmp";
                operands = $"0x{tgt:X}";
                target = tgt;
            }
            else if (op == 0xEB && i < end)
            {
                sbyte rel = unchecked((sbyte)data[i++]);
                ulong tgt = va + (ulong)(i - opStart) + (ulong)rel;
                mnem = "jmp";
                operands = $"short 0x{tgt:X}";
                target = tgt;
            }
            else if (op >= 0x70 && op <= 0x7F && i < end)
            {
                sbyte rel = unchecked((sbyte)data[i++]);
                string[] cc = ["o", "no", "b", "nb", "z", "nz", "be", "a", "s", "ns", "p", "np", "l", "ge", "le", "g"];
                ulong tgt = va + (ulong)(i - opStart) + (ulong)rel;
                mnem = "j" + cc[op - 0x70];
                operands = $"short 0x{tgt:X}";
                target = tgt;
            }
            else if (op == 0x0F && i < end)
            {
                byte op2 = data[i++];
                if (op2 >= 0x80 && op2 <= 0x8F && i + 4 <= end)
                {
                    int rel = BitConverter.ToInt32(data, i);
                    i += 4;
                    string[] cc = ["o", "no", "b", "nb", "z", "nz", "be", "a", "s", "ns", "p", "np", "l", "ge", "le", "g"];
                    ulong tgt = va + (ulong)(i - opStart) + (ulong)rel;
                    mnem = "j" + cc[op2 - 0x80];
                    operands = $"0x{tgt:X}";
                    target = tgt;
                }
                else
                {
                    mnem = "db";
                    operands = $"0f {op2:x2}";
                    i = opStart + 1;
                }
            }
            else if ((op is 0x89 or 0x8B or 0x01 or 0x03 or 0x31 or 0x33 or 0x39 or 0x3B or 0x85 or 0x8D) && i < end)
            {
                byte modrm = data[i++];
                int reg = (modrm >> 3) & 7;
                if (!TryModrm(modrm, data, i, end, x64, rex, rexW, out int modrmLen, out string mem))
                {
                    mnem = "db";
                    operands = op.ToString("x2");
                    i = opStart + 1;
                }
                else
                {
                    i += modrmLen;
                    string r = pref66 ? Reg16(reg) : RegName(reg, true, rex, rexW, x64);
                    mnem = op switch
                    {
                        0x89 or 0x8B => "mov",
                        0x01 or 0x03 => "add",
                        0x31 or 0x33 => "xor",
                        0x39 or 0x3B => "cmp",
                        0x85 => "test",
                        _ => "lea"
                    };
                    operands = op is 0x8B or 0x03 or 0x33 or 0x3B or 0x8D ? $"{r}, {mem}" : $"{mem}, {r}";
                }
            }
            else if (op >= 0xB8 && op <= 0xBF)
            {
                int reg = op - 0xB8;
                if (rexW && x64)
                {
                    if (i + 8 <= end)
                    {
                        long imm = BitConverter.ToInt64(data, i);
                        i += 8;
                        mnem = "mov";
                        operands = $"{RegName(reg, true, rex, rexW, x64)}, 0x{imm:X}";
                    }
                    else
                    {
                        mnem = "db";
                        operands = op.ToString("x2");
                        i = opStart + 1;
                    }
                }
                else if (pref66)
                {
                    if (i + 2 <= end)
                    {
                        ushort imm = BitConverter.ToUInt16(data, i);
                        i += 2;
                        mnem = "mov";
                        operands = $"{Reg16(reg)}, 0x{imm:X}";
                    }
                    else
                    {
                        mnem = "db";
                        operands = op.ToString("x2");
                        i = opStart + 1;
                    }
                }
                else
                {
                    if (i + 4 <= end)
                    {
                        uint imm = BitConverter.ToUInt32(data, i);
                        i += 4;
                        mnem = "mov";
                        operands = $"{RegName(reg, false, rex, rexW, x64)}, 0x{imm:X}";
                    }
                    else
                    {
                        mnem = "db";
                        operands = op.ToString("x2");
                        i = opStart + 1;
                    }
                }
            }
            else if (op == 0x83 && i < end)
            {
                byte modrm = data[i++];
                int regop = (modrm >> 3) & 7;
                if (!TryModrm(modrm, data, i, end, x64, rex, rexW, out int modrmLen, out string mem) || i + modrmLen >= end)
                {
                    mnem = "db";
                    operands = op.ToString("x2");
                    i = opStart + 1;
                }
                else
                {
                    i += modrmLen;
                    sbyte imm = unchecked((sbyte)data[i++]);
                    string[] ops = ["add", "or", "adc", "sbb", "and", "sub", "xor", "cmp"];
                    mnem = ops[regop];
                    operands = $"{mem}, 0x{imm:X}";
                }
            }
            else if (op == 0x81 && i < end)
            {
                byte modrm = data[i++];
                int regop = (modrm >> 3) & 7;
                if (!TryModrm(modrm, data, i, end, x64, rex, rexW, out int modrmLen, out string mem) || i + modrmLen + 4 > end)
                {
                    mnem = "db";
                    operands = op.ToString("x2");
                    i = opStart + 1;
                }
                else
                {
                    i += modrmLen;
                    int imm = BitConverter.ToInt32(data, i);
                    i += 4;
                    string[] ops = ["add", "or", "adc", "sbb", "and", "sub", "xor", "cmp"];
                    mnem = ops[regop];
                    operands = $"{mem}, 0x{imm:X}";
                }
            }
            else if (op == 0xFF && i < end)
            {
                byte modrm = data[i++];
                int regop = (modrm >> 3) & 7;
                if (!TryModrm(modrm, data, i, end, x64, rex, rexW, out int modrmLen, out string mem))
                {
                    mnem = "db";
                    operands = op.ToString("x2");
                    i = opStart + 1;
                }
                else
                {
                    i += modrmLen;
                    string[] ops = ["inc", "dec", "call", "callf", "jmp", "jmpf", "push", ""];
                    mnem = ops[regop];
                    operands = mem;
                    if (mnem.Length == 0)
                    {
                        mnem = "db";
                        operands = "ff " + modrm.ToString("x2");
                    }
                }
            }
            else if (op == 0x8F && i < end)
            {
                byte modrm = data[i++];
                int regop = (modrm >> 3) & 7;
                if (!TryModrm(modrm, data, i, end, x64, rex, rexW, out int modrmLen, out string mem) || regop != 0)
                {
                    mnem = "db";
                    operands = op.ToString("x2");
                    i = opStart + 1;
                }
                else
                {
                    i += modrmLen;
                    mnem = "pop";
                    operands = mem;
                }
            }
            else
            {
                mnem = "db";
                operands = "0x" + op.ToString("X2");
            }

            if (lockPref)
            {
                mnem = "lock " + mnem;
            }

            if (rep)
            {
                mnem = "rep " + mnem;
            }

            if (repne)
            {
                mnem = "repne " + mnem;
            }

            int instrLen = i - opStart;
            if (instrLen <= 0)
            {
                instrLen = 1;
                i = opStart + 1;
            }

            var bytes = data.AsSpan(opStart, Math.Min(instrLen, end - opStart)).ToArray();
            list.Add(new DisasmInstruction(va, opStart, instrLen, mnem, operands, target, bytes));
        }

        return list;
    }

    private static bool TryModrm(byte modrm, byte[] data, int pos, int end, bool x64, bool rex, bool rexW, out int modrmLen, out string mem)
    {
        modrmLen = 0;
        mem = "";
        int mod = (modrm >> 6) & 3;
        int rm = modrm & 7;
        if (mod == 3)
        {
            mem = RegName(rm, true, rex, rexW, x64);
            return true;
        }

        if (rm == 4)
        {
            if (pos + modrmLen >= end)
            {
                return false;
            }

            byte sib = data[pos + modrmLen++];
            int baseReg = sib & 7;
            if (mod == 0 && baseReg == 5)
            {
                if (pos + modrmLen + 4 > end)
                {
                    return false;
                }

                int dispA = BitConverter.ToInt32(data, pos + modrmLen);
                modrmLen += 4;
                mem = $"[0x{(uint)dispA:X}]";
                return true;
            }

            mem = $"[{RegName(baseReg, true, rex, rexW, x64)}]";
        }
        else if (mod == 0 && rm == 5)
        {
            if (x64)
            {
                if (pos + modrmLen + 4 > end)
                {
                    return false;
                }

                int disp32 = BitConverter.ToInt32(data, pos + modrmLen);
                modrmLen += 4;
                mem = $"[rip+0x{disp32:X}]";
                return true;
            }

            if (pos + modrmLen + 4 > end)
            {
                return false;
            }

            int dispA = BitConverter.ToInt32(data, pos + modrmLen);
            modrmLen += 4;
            mem = $"[0x{(uint)dispA:X}]";
            return true;
        }
        else
        {
            mem = $"[{RegName(rm, true, rex, rexW, x64)}]";
        }

        if (mod == 1)
        {
            if (pos + modrmLen >= end)
            {
                return false;
            }

            sbyte d = unchecked((sbyte)data[pos + modrmLen++]);
            mem = mem.Insert(mem.Length - 1, d >= 0 ? $"+0x{d:X}" : $"-0x{(-d):X}");
        }
        else if (mod == 2)
        {
            if (pos + modrmLen + 4 > end)
            {
                return false;
            }

            int d = BitConverter.ToInt32(data, pos + modrmLen);
            modrmLen += 4;
            mem = mem.Insert(mem.Length - 1, d >= 0 ? $"+0x{d:X}" : $"-0x{(-d):X}");
        }

        return true;
    }

    private static string RegName(int r, bool wide, bool rex, bool rexW, bool x64)
    {
        if (wide || rexW)
        {
            string[] r64 = ["rax", "rcx", "rdx", "rbx", "rsp", "rbp", "rsi", "rdi"];
            string[] r64x = ["r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15"];
            if (rex && r >= 8)
            {
                return r64x[r - 8];
            }

            return r < 8 ? (x64 ? r64[r] : new[] { "eax", "ecx", "edx", "ebx", "esp", "ebp", "esi", "edi" }[r]) : r64x[r - 8];
        }

        string[] r32 = ["eax", "ecx", "edx", "ebx", "esp", "ebp", "esi", "edi"];
        return r < 8 ? r32[r] : $"r{r}d";
    }

    private static string Reg16(int r)
    {
        string[] r16 = ["ax", "cx", "dx", "bx", "sp", "bp", "si", "di"];
        return r < 8 ? r16[r] : $"r{r}w";
    }
}
