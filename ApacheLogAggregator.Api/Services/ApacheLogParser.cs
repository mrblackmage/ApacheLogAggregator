using ApacheLogAggregator.Api.Models.Entities;
using System.Drawing;
using System.Text.RegularExpressions;

namespace ApacheLogAggregator.Api.Services
{
    public class ApacheLogParser
    {
        // Регулярное выражение для разбора строк лога Apache
        // Combined Log Format:
        // %h %l %u %t "%r" %>s %b "%{Referer}i" "%{User-agent}i"

        // regex по частям:
        // ^                    — начало строки
        // (?<ip>\S+)          — группа "ip": любые непробельные символы
        // \s+                 — один или более пробелов
        // \S+                 — пропускаем (идентификатор пользователя)
        // \S+                 — пропускаем (аутентифицированный пользователь)
        // \[(?<time>[^\]]+)\] — группа "time": всё внутри квадратных скобок
        // \s+                 — пробелы
        // ""                  — кавычки
        // (?<method>\S+)      — группа "method": GET, POST...
        // \s+                 — пробел
        // (?<url>\S+)         — группа "url": /index.html...
        // \s+                 — пробел
        // \S+                 — версия протокола (HTTP/1.1)
        // ""                  — закрывающие кавычки
        // \s+                 — пробел
        // (?<status>\d{3})    — группа "status": 3 цифры (200, 404...)
        // \s+                 — пробел
        // (?<size>\S+)        — группа "size": размер в байтах
        // (?:                 — необязательная группа
        //   \s+               — пробел
        //   ""                — кавычки
        //   (?<referer>[^"]*) — группа "referer": всё кроме кавычек
        //   ""                — кавычки
        // )?                  — группа необязательна (?)
        // (?:                 — ещё одна необязательная группа
        //   \s+               — пробел
        //   ""                — кавычки
        //   (?<useragent>[^"]*) — группа "useragent"
        //   ""                — кавычки
        // )?                  — необязательна

        // RegexOptions.Compiled — компилируем regex для скорости

        private static readonly Regex LogRegex = new(
        @"^(?<ip>\S+)\s+\S+\s+\S+\s+\[(?<time>[^\]]+)\]\s+" +
        @"""(?<method>\S+)\s+(?<url>\S+)\s+\S+""\s+" +
        @"(?<status>\d{3})\s+(?<size>\S+)" +
        @"(?:\s+""(?<referer>[^""]*)"")?" +
        @"(?:\s+""(?<useragent>[^""]*)"")?",
        RegexOptions.Compiled);

        public ApacheLogEntry? Parse(string line, string sourceFile)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;

            var match = LogRegex.Match(line);

            if (!match.Success) return null;

            if (!DateTime.TryParseExact(
                match.Groups["time"].Value,
                "dd/MMM/yyyy:HH:mm:ss zzz",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var timestamp))
                return null;

            var sizeStr = match.Groups["size"].Value;

            long size = sizeStr == "-" ? 0 : long.TryParse(sizeStr, out var s) ? s : 0;

            return new ApacheLogEntry
            {
                Ip = match.Groups["ip"].Value,
                Timestamp = timestamp.ToUniversalTime(),
                Method = match.Groups["method"].Value.ToUpper(),
                Url = match.Groups["url"].Value,
                Status = int.Parse(match.Groups["status"].Value),
                Size = size,
                Referer = match.Groups["referer"].Success ? match.Groups["referer"].Value : null,
                UserAgent = match.Groups["useragent"].Success ? match.Groups["useragent"].Value : null,
                SourceFile = sourceFile
            };
        }
    }
}
