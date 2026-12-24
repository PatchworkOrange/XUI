using System.Globalization;
using System.Text;

namespace XUI.Scheduling;

/// <summary>
/// iCalendar (RFC 5545, .ics) import and export for appointments: VEVENT with UID, SUMMARY, LOCATION, DESCRIPTION,
/// DTSTART / DTEND / DURATION (date, local, UTC "Z" and TZID times; TZID becomes the appointment's TimeZoneId when the zone is known, else is read as local time), RRULE, EXDATE,
/// TRANSP / busy status, CATEGORIES (as label numbers "Label 3") and VALARM reminders. Lines are folded at 75 octets.
/// </summary>
public static class ICalendar
{
    public static string Export(IEnumerable<XAppointment> appointments, string productId = "-//XUI//Scheduler//EN")
    {
        var sb = new StringBuilder();
        void Line(string s) => Fold(sb, s);
        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:" + productId);
        Line("CALSCALE:GREGORIAN");
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        foreach (var a in appointments)
        {
            Line("BEGIN:VEVENT");
            Line("UID:" + Escape(a.Id));
            Line("DTSTAMP:" + stamp);
            if (a.AllDay)
            {
                Line("DTSTART;VALUE=DATE:" + a.Start.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                var end = a.End.Date > a.Start.Date ? a.End.Date : a.Start.Date.AddDays(1);
                Line("DTEND;VALUE=DATE:" + end.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            }
            else
            {
                if (a.TimeZoneId.Length > 0 && SchedulerTimeZones.Find(a.TimeZoneId) != null)
                {
                    string tz = a.TimeZoneId.IndexOfAny([':', ';', ',']) >= 0 ? "\"" + a.TimeZoneId + "\"" : a.TimeZoneId;
                    Line($"DTSTART;TZID={tz}:" + a.Start.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
                    Line($"DTEND;TZID={tz}:" + a.End.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
                }
                else
                {
                    Line("DTSTART:" + Stamp(a.Start));
                    Line("DTEND:" + Stamp(a.End));
                }
            }

            Line("SUMMARY:" + Escape(a.Subject));
            if (a.Location.Length > 0)
            {
                Line("LOCATION:" + Escape(a.Location));
            }

            if (a.Description.Length > 0)
            {
                Line("DESCRIPTION:" + Escape(a.Description));
            }

            if (a.Label >= 0)
            {
                Line("CATEGORIES:Label " + a.Label.ToString(CultureInfo.InvariantCulture));
            }

            Line("TRANSP:" + (a.Status == AppointmentStatus.Free ? "TRANSPARENT" : "OPAQUE"));
            Line("X-MICROSOFT-CDO-BUSYSTATUS:" + a.Status switch
            {
                AppointmentStatus.Free => "FREE",
                AppointmentStatus.Tentative => "TENTATIVE",
                AppointmentStatus.OutOfOffice => "OOF",
                AppointmentStatus.WorkingElsewhere => "WORKINGELSEWHERE",
                _ => "BUSY",
            });
            if (a.Recurrence != null)
            {
                Line("RRULE:" + a.Recurrence);
                foreach (var ex in a.Exceptions.OrderBy(e => e))
                {
                    Line(a.AllDay ? "EXDATE;VALUE=DATE:" + ex.ToString("yyyyMMdd", CultureInfo.InvariantCulture) : "EXDATE:" + Stamp(ex));
                }
            }

            if (a.ReminderMinutes is int rm)
            {
                Line("BEGIN:VALARM");
                Line("ACTION:DISPLAY");
                Line("DESCRIPTION:" + Escape(a.Subject));
                Line($"TRIGGER:-PT{rm}M");
                Line("END:VALARM");
            }

            Line("END:VEVENT");
        }

        Line("END:VCALENDAR");
        return sb.ToString();
    }

    /// <summary>
    /// Local times are written as UTC ("Z") so they mean the same instant everywhere.
    /// </summary>
    private static string Stamp(DateTime t) =>
        (t.Kind == DateTimeKind.Utc
            ? t
            : DateTime.SpecifyKind(t, DateTimeKind.Local).ToUniversalTime()).ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    public static List<XAppointment> Import(string text)
    {
        var list = new List<XAppointment>();
        XAppointment? cur = null;
        bool inAlarm = false;
        bool endSeen = false;
        TimeSpan? duration = null;
        foreach (var raw in Unfold(text))
        {
            int colon = FindColon(raw);
            if (colon < 0)
            {
                continue;
            }

            string head = raw[..colon];
            string value = raw[(colon + 1)..];
            var parts = head.Split(';');
            string name = parts[0].ToUpperInvariant();
            var prm = parts
                .Skip(1)
                .Select(p => p.Split('=', 2))
                .Where(p => p.Length == 2)
                .ToDictionary(p => p[0].ToUpperInvariant(), p => p[1], StringComparer.OrdinalIgnoreCase);
            if (name == "BEGIN" && value.Equals("VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                cur = new XAppointment { Label = -1 };
                endSeen = false;
                duration = null;
                continue;
            }

            if (cur == null)
            {
                continue;
            }

            if (name == "BEGIN" && value.Equals("VALARM", StringComparison.OrdinalIgnoreCase))
            {
                inAlarm = true;
                continue;
            }

            if (name == "END" && value.Equals("VALARM", StringComparison.OrdinalIgnoreCase))
            {
                inAlarm = false;
                continue;
            }

            if (inAlarm)
            {
                if (name == "TRIGGER" && ParseDuration(value.TrimStart('-')) is TimeSpan tr)
                {
                    cur.ReminderMinutes = (int)tr.TotalMinutes;
                }

                continue;
            }

            switch (name)
            {
                case "END" when value.Equals("VEVENT", StringComparison.OrdinalIgnoreCase):
                    if (!endSeen)
                    {
                        cur.End = cur.AllDay ? cur.Start.Date.AddDays(1) : cur.Start + (duration ?? TimeSpan.Zero);
                    }

                    list.Add(cur);
                    cur = null;
                    break;
                case "UID":
                    cur.Id = Unescape(value);
                    break;
                case "SUMMARY":
                    cur.Subject = Unescape(value);
                    break;
                case "LOCATION":
                    cur.Location = Unescape(value);
                    break;
                case "DESCRIPTION":
                    cur.Description = Unescape(value);
                    break;
                case "DTSTART":
                    {
                        var (t, isDate) = ParseTime(value, prm);
                        if (t == null)
                        {
                            break;
                        }

                        var dur = cur.Duration;
                        cur.SetTimes(t.Value, t.Value + dur);
                        if (isDate)
                        {
                            cur.AllDay = true;
                        }
                        else if (prm.TryGetValue("TZID", out var tzid)
                            && !value.TrimEnd().EndsWith('Z')
                            && SchedulerTimeZones.Find(tzid.Trim('"')) is not null)
                        {
                            cur.TimeZoneId = tzid.Trim('"');
                        }

                        break;
                    }

                case "DTEND":
                    {
                        var (t, _) = ParseTime(value, prm);
                        if (t != null)
                        {
                            cur.End = t.Value;
                            endSeen = true;
                        }

                        break;
                    }

                case "DURATION":
                    duration = ParseDuration(value);
                    break;
                case "RRULE":
                    if (RecurrenceRule.TryParse(value, out var r))
                    {
                        cur.Recurrence = r;
                    }

                    break;
                case "EXDATE":
                    foreach (var v in value.Split(','))
                    {
                        var (t, isDate) = ParseTime(v, prm);
                        if (t != null)
                        {
                            cur.Exceptions.Add(isDate && !cur.AllDay ? t.Value.Date + cur.Start.TimeOfDay : t.Value);
                        }
                    }

                    break;
                case "CATEGORIES":
                    var cat = Unescape(value).Split(',')[0].Trim();
                    if (cat.StartsWith("Label ", StringComparison.OrdinalIgnoreCase) && int.TryParse(cat[6..], out int lbl))
                    {
                        cur.Label = lbl;
                    }
                    else if (cat.Length > 0)
                    {
                        cur.Label = Math.Abs(StringComparer.OrdinalIgnoreCase.GetHashCode(cat)) % 8;
                    }

                    break;
                case "TRANSP" when value.Equals("TRANSPARENT", StringComparison.OrdinalIgnoreCase) && cur.Status == AppointmentStatus.Busy:
                    cur.Status = AppointmentStatus.Free;
                    break;
                case "X-MICROSOFT-CDO-BUSYSTATUS":
                    cur.Status = value.ToUpperInvariant() switch
                    {
                        "FREE" => AppointmentStatus.Free,
                        "TENTATIVE" => AppointmentStatus.Tentative,
                        "OOF" => AppointmentStatus.OutOfOffice,
                        "WORKINGELSEWHERE" => AppointmentStatus.WorkingElsewhere,
                        _ => AppointmentStatus.Busy,
                    };
                    break;
                case "STATUS" when value.Equals("TENTATIVE", StringComparison.OrdinalIgnoreCase):
                    cur.Status = AppointmentStatus.Tentative;
                    break;
            }
        }

        foreach (var a in list)
        {
            if (a.Label < 0)
            {
                a.Label = 0;
            }
        }

        return list;
    }

    /// <summary>
    /// The first ':' outside a quoted parameter value.
    /// </summary>
    private static int FindColon(string s)
    {
        bool q = false;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '"')
            {
                q = !q;
            }
            else if (s[i] == ':' && !q)
            {
                return i;
            }
        }

        return -1;
    }

    private static (DateTime? Time, bool IsDate) ParseTime(string v, Dictionary<string, string> prm)
    {
        v = v.Trim();
        bool isDate = prm.TryGetValue("VALUE", out var vt) && vt.Equals("DATE", StringComparison.OrdinalIgnoreCase) || v.Length == 8;
        bool utc = v.EndsWith('Z');
        var d = RecurrenceRule.ParseDate(v);
        if (d == null)
        {
            return (null, false);
        }

        if (utc)
        {
            d = DateTime.SpecifyKind(d.Value, DateTimeKind.Utc).ToLocalTime();
        }

        return (DateTime.SpecifyKind(d.Value, DateTimeKind.Unspecified), isDate);
    }

    /// <summary>
    /// RFC 5545 durations: P1D, PT1H30M, P2W, -PT15M (sign dropped by the caller).
    /// </summary>
    internal static TimeSpan? ParseDuration(string v)
    {
        v = v.Trim().TrimStart('+');
        bool neg = v.StartsWith('-');
        if (neg)
        {
            v = v[1..];
        }

        if (!v.StartsWith('P'))
        {
            return null;
        }

        double total = 0;
        double num = 0;
        bool time = false;
        bool any = false;
        foreach (char ch in v[1..])
        {
            if (char.IsDigit(ch))
            {
                num = num * 10 + (ch - '0');
                continue;
            }

            switch (ch)
            {
                case 'T':
                    time = true;
                    continue;
                case 'W':
                    total += num * 7 * 1440;
                    break;
                case 'D':
                    total += num * 1440;
                    break;
                case 'H' when time:
                    total += num * 60;
                    break;
                case 'M' when time:
                    total += num;
                    break;
                case 'S' when time:
                    total += num / 60;
                    break;
                default:
                    return null;
            }

            num = 0;
            any = true;
        }

        if (!any)
        {
            return null;
        }

        return TimeSpan.FromMinutes(neg ? -total : total);
    }

    private static IEnumerable<string> Unfold(string text)
    {
        var sb = new StringBuilder();
        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.Length > 0 && (line[0] == ' ' || line[0] == '\t'))
            {
                sb.Append(line, 1, line.Length - 1);
                continue;
            }

            if (sb.Length > 0)
            {
                yield return sb.ToString();
            }

            sb.Clear().Append(line);
        }

        if (sb.Length > 0)
        {
            yield return sb.ToString();
        }
    }

    /// <summary>
    /// Writes a content line, folded so no line exceeds 75 octets (UTF-8), never splitting a character.
    /// </summary>
    private static void Fold(StringBuilder sb, string line)
    {
        int bytes = 0;
        int start = 0;
        for (int i = 0; i < line.Length; i++)
        {
            int len = char.IsHighSurrogate(line[i]) ? 4 : Encoding.UTF8.GetByteCount(line.AsSpan(i, 1));
            int limit = start == 0 ? 75 : 74;
            if (bytes + len > limit)
            {
                sb.Append(start == 0 ? "" : " ").Append(line, start, i - start).Append("\r\n");
                start = i;
                bytes = 0;
            }

            bytes += len;
            if (char.IsHighSurrogate(line[i]))
            {
                i++;
            }
        }

        sb.Append(start == 0 ? "" : " ").Append(line, start, line.Length - start).Append("\r\n");
    }

    private static string Escape(string s) => s
        .Replace("\\", "\\\\")
        .Replace(";", "\\;")
        .Replace(",", "\\,")
        .Replace("\r\n", "\\n")
        .Replace("\n", "\\n");

    private static string Unescape(string s)
    {
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && i + 1 < s.Length)
            {
                char n = s[++i];
                sb.Append(n is 'n' or 'N' ? '\n' : n);
            }
            else
            {
                sb.Append(s[i]);
            }
        }

        return sb.ToString();
    }
}
