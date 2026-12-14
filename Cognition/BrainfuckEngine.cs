namespace XUI.Cognition;

/// <summary>
/// A tiny Brainfuck interpreter — a Turing-complete language in one small
/// engine. Eve can run any Brainfuck program you hand her (bounded steps and
/// tape, so nothing she runs can hang her). Proof, in code, that the
/// subject of the Turing quiz is herself a universal machine.
/// </summary>
public static partial class BrainfuckEngine
{
    public static Result Run(string code, string input = "", int maxSteps = 1_000_000, int tapeSize = 30_000)
    {
        // Precompute loop jumps.
        var jumps = new Dictionary<int, int>();
        var stack = new Stack<int>();
        for (int i = 0; i < code.Length; i++)
        {
            if (code[i] == '[')
            {
                stack.Push(i);
            }
            else if (code[i] == ']')
            {
                if (stack.Count == 0)
                {
                    return new Result(false, "", 0, $"Unmatched ']' at position {i}.");
                }

                int open = stack.Pop();
                jumps[open] = i;
                jumps[i] = open;
            }
        }

        if (stack.Count > 0)
        {
            return new Result(false, "", 0, $"Unmatched '[' at position {stack.Peek()}.");
        }

        var tape = new byte[Math.Max(1, tapeSize)];
        int ptr = 0;
        int inputPos = 0;
        long steps = 0;
        var output = new System.Text.StringBuilder();

        for (int ip = 0; ip < code.Length && steps < maxSteps; ip++)
        {
            steps++;
            switch (code[ip])
            {
                case '>':
                    if (++ptr >= tape.Length)
                    {
                        return new Result(false, output.ToString(), steps, "Tape pointer ran off the right end.");
                    }

                    break;
                case '<':
                    if (--ptr < 0)
                    {
                        return new Result(false, output.ToString(), steps, "Tape pointer ran off the left end.");
                    }

                    break;
                case '+':
                    tape[ptr]++;
                    break;
                case '-':
                    tape[ptr]--;
                    break;
                case '.':
                    output.Append((char)tape[ptr]);
                    break;
                case ',':
                    tape[ptr] = inputPos < input.Length ? (byte)input[inputPos++] : (byte)0;
                    break;
                case '[':
                    if (tape[ptr] == 0)
                    {
                        ip = jumps[ip];
                    }

                    break;
                case ']':
                    if (tape[ptr] != 0)
                    {
                        ip = jumps[ip];
                    }

                    break;
                    // all other characters are comments
            }
        }

        if (steps >= maxSteps)
        {
            return new Result(false, output.ToString(), steps, $"Step limit ({maxSteps:N0}) reached.");
        }

        return new Result(true, output.ToString(), steps, null);
    }
}
