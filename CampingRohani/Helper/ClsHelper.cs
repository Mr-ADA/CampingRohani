using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Reflection;

namespace CampingRohani.Helper
{
    /// <summary>
    /// Centralized logging and error tracing helper for the entire application
    /// </summary>
    public class ClsHelper
    {
        private static readonly string LogDirectory = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Logs"
        );

        private static readonly object LockObject = new object();
        private const int LogRetentionDays = 30;

        static ClsHelper()
        {
            // Ensure log directory exists
            if (!Directory.Exists(LogDirectory))
            {
                Directory.CreateDirectory(LogDirectory);
            }

            // Clean up old logs on startup
            CleanupOldLogs();
        }

        /// <summary>
        /// Log an error with timestamp and function location
        /// </summary>
        public static void LogError(Exception ex, string? additionalMessage = null)
        {
            try
            {
                var stackTrace = new StackTrace(ex, true);
                var frame = stackTrace.GetFrame(0);
                var method = frame?.GetMethod();
                var lineNumber = frame?.GetFileLineNumber() ?? 0;
                var fileName = Path.GetFileName(frame?.GetFileName() ?? "Unknown");

                var logEntry = new StringBuilder();
                logEntry.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] ERROR");
                logEntry.AppendLine($"Method: {method?.DeclaringType?.FullName}.{method?.Name}");
                logEntry.AppendLine($"File: {fileName} (Line {lineNumber})");

                if (!string.IsNullOrWhiteSpace(additionalMessage))
                {
                    logEntry.AppendLine($"Additional Info: {additionalMessage}");
                }

                logEntry.AppendLine($"Exception Type: {ex.GetType().Name}");
                logEntry.AppendLine($"Message: {ex.Message}");
                logEntry.AppendLine($"Stack Trace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    logEntry.AppendLine($"Inner Exception: {ex.InnerException.Message}");
                }

                logEntry.AppendLine(new string('-', 80));

                WriteToLog(logEntry.ToString());
            }
            catch (Exception logEx)
            {
                // Fallback: write to console if file logging fails
                Console.WriteLine($"Failed to log error: {logEx.Message}");
                Console.WriteLine($"Original error: {ex.Message}");
            }
        }

        /// <summary>
        /// Log an informational message
        /// </summary>
        public static void LogInfo(string message, string? functionName = null)
        {
            try
            {
                var stackTrace = new StackTrace(true);
                var frame = stackTrace.GetFrame(1); // Skip current frame
                var method = frame?.GetMethod();
                var lineNumber = frame?.GetFileLineNumber() ?? 0;
                var fileName = Path.GetFileName(frame?.GetFileName() ?? "Unknown");

                var logEntry = new StringBuilder();
                logEntry.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] INFO");
                logEntry.AppendLine($"Method: {method?.DeclaringType?.FullName}.{method?.Name}");
                logEntry.AppendLine($"File: {fileName} (Line {lineNumber})");
                logEntry.AppendLine($"Message: {message}");
                logEntry.AppendLine(new string('-', 80));

                WriteToLog(logEntry.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to log info: {ex.Message}");
            }
        }

        /// <summary>
        /// Log a warning message
        /// </summary>
        public static void LogWarning(string message, string? additionalDetails = null)
        {
            try
            {
                var stackTrace = new StackTrace(true);
                var frame = stackTrace.GetFrame(1);
                var method = frame?.GetMethod();
                var lineNumber = frame?.GetFileLineNumber() ?? 0;
                var fileName = Path.GetFileName(frame?.GetFileName() ?? "Unknown");

                var logEntry = new StringBuilder();
                logEntry.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] WARNING");
                logEntry.AppendLine($"Method: {method?.DeclaringType?.FullName}.{method?.Name}");
                logEntry.AppendLine($"File: {fileName} (Line {lineNumber})");
                logEntry.AppendLine($"Message: {message}");

                if (!string.IsNullOrWhiteSpace(additionalDetails))
                {
                    logEntry.AppendLine($"Details: {additionalDetails}");
                }

                logEntry.AppendLine(new string('-', 80));

                WriteToLog(logEntry.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to log warning: {ex.Message}");
            }
        }

        /// <summary>
        /// Log a debug message (only in development)
        /// </summary>
        public static void LogDebug(string message)
        {
#if DEBUG
            try
            {
                var stackTrace = new StackTrace(true);
                var frame = stackTrace.GetFrame(1);
                var method = frame?.GetMethod();
                var lineNumber = frame?.GetFileLineNumber() ?? 0;
                var fileName = Path.GetFileName(frame?.GetFileName() ?? "Unknown");

                var logEntry = new StringBuilder();
                logEntry.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] DEBUG");
                logEntry.AppendLine($"Method: {method?.DeclaringType?.FullName}.{method?.Name}");
                logEntry.AppendLine($"File: {fileName} (Line {lineNumber})");
                logEntry.AppendLine($"Message: {message}");
                logEntry.AppendLine(new string('-', 80));

                WriteToLog(logEntry.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to log debug: {ex.Message}");
            }
#endif
        }

        /// <summary>
        /// Write log entry to file (thread-safe)
        /// </summary>
        private static void WriteToLog(string logMessage)
        {
            lock (LockObject)
            {
                try
                {
                    string logFileName = $"Log_{DateTime.Now:yyyy-MM-dd}.txt";
                    string logFilePath = Path.Combine(LogDirectory, logFileName);

                    using (StreamWriter writer = new StreamWriter(logFilePath, true, Encoding.UTF8))
                    {
                        writer.WriteLine(logMessage);
                        writer.Flush();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Critical error writing to log file: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Cleanup log files older than 30 days
        /// </summary>
        private static void CleanupOldLogs()
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                    return;

                DirectoryInfo dirInfo = new DirectoryInfo(LogDirectory);
                FileInfo[] logFiles = dirInfo.GetFiles("Log_*.txt");

                DateTime cutoffDate = DateTime.Now.AddDays(-LogRetentionDays);

                foreach (FileInfo file in logFiles)
                {
                    if (file.LastWriteTime < cutoffDate)
                    {
                        file.Delete();
                        Console.WriteLine($"Deleted old log file: {file.Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error cleaning up old logs: {ex.Message}");
            }
        }

        /// <summary>
        /// Get all available log files
        /// </summary>
        public static List<string> GetLogFiles()
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                    return new List<string>();

                DirectoryInfo dirInfo = new DirectoryInfo(LogDirectory);
                return dirInfo.GetFiles("Log_*.txt")
                    .OrderByDescending(f => f.LastWriteTime)
                    .Select(f => f.Name)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving log files: {ex.Message}");
                return new List<string>();
            }
        }

        /// <summary>
        /// Read a specific log file
        /// </summary>
        public static string? ReadLogFile(string fileName)
        {
            try
            {
                // Only plain log file names ("Log_2026-11-29.txt") are allowed, so a value like
                // "..\\..\\appsettings.Development.json" can never read a file outside the log folder.
                if (string.IsNullOrWhiteSpace(fileName)
                    || fileName != Path.GetFileName(fileName)
                    || !System.Text.RegularExpressions.Regex.IsMatch(fileName, @"^Log_\d{4}-\d{2}-\d{2}\.txt$"))
                {
                    return null;
                }

                string filePath = Path.Combine(LogDirectory, fileName);

                if (!File.Exists(filePath))
                    return null;

                return File.ReadAllText(filePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading log file: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get log directory path
        /// </summary>
        public static string GetLogDirectoryPath()
        {
            return LogDirectory;
        }
    }
}
