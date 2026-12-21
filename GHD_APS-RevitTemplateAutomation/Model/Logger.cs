using System;
using System.IO;
using System.Text;

namespace GHD_RevitTemplateAutomation.Models
{
    public sealed class FileLogger : IDisposable
    {
        private readonly string? _filePath;
        private readonly object _sync = new Object();
        private readonly string? _appName;
        private bool _disposed;
        private StreamWriter? _writer;
        private readonly Encoding _encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        public event Action<string>? LogWritten;

        public FileLogger(string? filePath = null, string? appName = null)
        {
            _appName = appName;

            if (!string.IsNullOrWhiteSpace(filePath))
            {
                _filePath = Path.GetFullPath(filePath);
                var dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    // Safe even if the directory already exists
                    Directory.CreateDirectory(dir);
                }
            }
        }

        public void Info(string message) => Write("INFO", message);
        public void Warn(string message) => Write("WARN", message);
        public void Error(string message) => Write("ERROR", message);
        public void Debug(string message) => Write("DEBUG", message);

        public void Error(Exception ex, string? message = null)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(message))
                sb.AppendLine(message);
            sb.AppendLine(ex.ToString());
            Write("ERROR", sb.ToString().TrimEnd());
        }

        private void EnsureWriter()
        {
            if (_writer != null || string.IsNullOrWhiteSpace(_filePath)) return;

            lock (_sync)
            {
                if (_writer != null || string.IsNullOrWhiteSpace(_filePath)) return;

                // Append creates the file if missing.
                var fs = new FileStream(
                    _filePath,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.ReadWrite);

                _writer = new StreamWriter(fs, _encoding) { AutoFlush = true };
            }
        }

        private void Write(string level, string message)
        {
            if (_disposed) return;

            var line = FormatLine(level, message);

            lock (_sync)
            {
                Console.Write(line);

                if (!string.IsNullOrWhiteSpace(_filePath))
                {
                    EnsureWriter();
                    _writer?.Write(line);
                }
            }

            LogWritten?.Invoke(line.TrimEnd());
        }

        private string FormatLine(string level, string message)
        {
            var ts = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz");
            var tid = Environment.CurrentManagedThreadId;
            var app = string.IsNullOrEmpty(_appName) ? "" : $" [{_appName}]";
            // Each message can be multi-line; indent subsequent lines.
            var normalized = message?.Replace("\r\n", "\n").Replace("\r", "\n") ?? "";
            var indented = normalized.Replace("\n", "\n    ");
            return $"{ts}{app} [T{tid}] {level}: {indented}{Environment.NewLine}";
        }

        public void Dispose()
        {
            _disposed = true;
            lock (_sync)
            {
                _writer?.Dispose();
                _writer = null;
            }
            GC.SuppressFinalize(this);
        }
    }
}
