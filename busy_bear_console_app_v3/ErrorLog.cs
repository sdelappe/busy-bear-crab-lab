using System;
using System.Collections.Generic;

namespace busy_bear_console_app_v3
{
    // Collects the problems found during a run. Each one is printed as it happens,
    // and Main uses the total to decide the exit code.
    internal class ErrorLog
    {
        private readonly List<string> _errors = new List<string>();

        public int Count => _errors.Count;
        public bool HasErrors => _errors.Count > 0;
        public IReadOnlyList<string> Errors => _errors;

        public void Add(string message)
        {
            _errors.Add(message);
            Console.WriteLine($"ERROR: {message}");
        }
    }
}