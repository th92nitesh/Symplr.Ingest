using System.Text;

namespace Symplr.PushContracts.Util
{
    public sealed class SimpleFileLogger
    {
        private readonly string _path;
        private readonly object _lock = new();

        public SimpleFileLogger(string path) => _path = path;

        public void Info(string msg) => Write("INFO", msg);
        public void Warn(string msg) => Write("WARN", msg);
        public void Error(string msg) => Write("ERROR", msg);

        private void Write(string level, string msg)
        {
            var line = $"{DateTime.UtcNow:O} [{level}] {msg}";
            Console.WriteLine(line);
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)) ?? ".");
                File.AppendAllText(_path, line + Environment.NewLine, Encoding.UTF8);
            }
        }
    }
}
