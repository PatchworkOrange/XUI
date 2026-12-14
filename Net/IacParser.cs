namespace XUI.Net;

public sealed partial class IacParser
{
    private S _state = S.Data;

    private byte _command;

    private readonly List<byte> _sub = new List<byte>();

    public (byte[] Text, List<Reply> Replies) Feed(ReadOnlySpan<byte> input)
    {
        List<byte> list = new List<byte>(input.Length);
        List<Reply> list2 = new List<Reply>();
        ReadOnlySpan<byte> readOnlySpan = input;
        for (int i = 0; i < readOnlySpan.Length; i++)
        {
            byte b = readOnlySpan[i];
            switch (_state)
            {
                case S.Data:
                    if (b == byte.MaxValue)
                    {
                        _state = S.Iac;
                    }
                    else
                    {
                        list.Add(b);
                    }

                    break;
                case S.Iac:
                    {
                        bool flag;
                        switch (b)
                        {
                            case byte.MaxValue:
                                list.Add(byte.MaxValue);
                                _state = S.Data;
                                goto end_IL_0038;
                            case 250:
                                _state = S.Sub;
                                _sub.Clear();
                                goto end_IL_0038;
                            case 251:
                            case 252:
                            case 253:
                            case 254:
                                flag = true;
                                break;
                            default:
                                flag = false;
                                break;
                        }

                        if (flag)
                        {
                            _command = b;
                            _state = S.Opt;
                        }
                        else
                        {
                            _state = S.Data;
                        }

                        break;
                    }

                case S.Opt:
                    list2.Add(Respond(_command, b));
                    _state = S.Data;
                    break;
                case S.Sub:
                    if (b == byte.MaxValue)
                    {
                        _state = S.SubIac;
                    }
                    else
                    {
                        _sub.Add(b);
                    }

                    break;
                case S.SubIac:
                    {
                        if (b == 240)
                        {
                            _state = S.Data;
                            break;
                        }

                        _sub.Add(b);
                        _state = S.Sub;
                        break;
                    }

                end_IL_0038:
                    break;
            }
        }

        return (Text: list.ToArray(), Replies: list2);
    }

    private static Reply Respond(byte command, byte option)
    {
        if (1 == 0)
        {
        }

        byte b = command switch
        {
            251 => (byte)((option == 1 || option == 3) ? 253 : 254),
            252 => (byte)254,
            253 => (byte)((option == 3) ? 251 : 252),
            254 => (byte)252,
            _ => (byte)252,
        };
        if (1 == 0)
        {
        }

        byte responseCommand = b;
        return new Reply(command, option, responseCommand);
    }
}
