namespace LostTech.Stack.Widgets.ProcessManagement;

using System;
using System.IO;

interface IProcess : IDisposable {
    StreamReader StandardError { get; }
    StreamReader StandardOutput { get; }
    /// <summary>
    /// Terminates the process and its descendants. Does nothing if it has already exited.
    /// </summary>
    void Kill();
}
