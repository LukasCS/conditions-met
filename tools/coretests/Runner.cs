// Runs the NUnit tests of CM.Core or CM.Missions without Unity. Started by tools/check.ps1 -Core or -Missions.
// Arguments: test dll, result xml, optional part of a test name.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

static class Runner
{
    // Set at the start of Main, before NUnit puts its own writer in place of Console.Out.
    static TextWriter Out;

    sealed class Listener : ITestListener
    {
        public int Passed, Failed, Other;
        public void TestStarted(ITest test) { }
        public void TestOutput(TestOutput output) { }   // shown with the result
        public void TestFinished(ITestResult result)
        {
            if (result.Test.IsSuite) return;
            string state = result.ResultState.Status.ToString();
            if (state == "Passed") Passed++; else if (state == "Failed") Failed++; else Other++;
            Out.WriteLine($"{state,-8} {result.Duration,7:0.00} s  {result.FullName}");
            if (!string.IsNullOrEmpty(result.Output)) Out.WriteLine("  " + result.Output.Trim());
            if (state != "Passed") Out.WriteLine("  " + result.Message + "\n" + result.StackTrace);
        }
    }

    sealed class NameFilter : TestFilter
    {
        readonly string part;
        public NameFilter(string part) { this.part = part; }
        public override bool Match(ITest test) => !test.IsSuite && test.FullName.Contains(part, StringComparison.OrdinalIgnoreCase);
        public override TNode AddToXml(TNode parentNode, bool recursive) => parentNode.AddElement("name", part);
    }

    static int Main(string[] args)
    {
        Out = Console.Out;
        var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        // One worker: the computer is shared, and StepTime must not measure other tests.
        runner.Load(assembly, new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
        var listener = new Listener();
        var result = runner.Run(listener, args.Length > 2 && args[2] != "" ? new NameFilter(args[2]) : TestFilter.Empty);
        File.WriteAllText(args[1], result.ToXml(true).OuterXml);
        Out.WriteLine($"Tests: {listener.Passed} passed, {listener.Failed} failed, {listener.Other} other, {result.Duration:0.0} s");
        if (result.ResultState.Status == TestStatus.Failed && listener.Failed == 0) { Out.WriteLine(result.Message); return 2; }
        return listener.Failed > 0 ? 2 : listener.Passed == 0 ? 3 : 0;
    }
}
