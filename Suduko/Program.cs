using System;
using System.Collections.Generic;

namespace DelegatePipeline
{
    // Delegate 
    public delegate string StringProcessor(string input); //refrence type

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Delegate Pipeline Interactive Demo ===");
            RunInteractive();
        }

        static void RunInteractive()
        {
           
            StringProcessor pipeline = null;
           
            var pipelineDelegates = new List<StringProcessor>();
            var pipelineNames = new List<string>();

           
            var available = new Dictionary<int, (string name, StringProcessor proc)>()
            {
                {1, ("Trim", TrimProcessor)},
                {2, ("ToLower", ToLowerProcessor)},
                {3, ("ReplaceSpaces", ReplaceSpacesProcessor)},
                {4, ("RemoveVowels", RemoveVowelsProcessor)},
                {5, ("AddSuffix", s => s + " [SUFFIX]")}
            };

            // Events 
            Action<string> onBefore = msg => Console.WriteLine("[Before] " + msg);
            Action<string> onAfter = msg => Console.WriteLine("[After] " + msg);
            
            onBefore += msg => Console.WriteLine("[Another before subscriber]");

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Menu:");
                Console.WriteLine("1) Add step");
                Console.WriteLine("2) Remove step");
                Console.WriteLine("3) List pipeline steps");
                Console.WriteLine("4) Process input text");
                Console.WriteLine("5) Add anonymous lambda step");
                Console.WriteLine("6) Demo multicast return behavior & safe invocation");
                Console.WriteLine("0) Exit");
                Console.Write("Choose: ");
                var key = Console.ReadLine();

                if (key == "0") break;
                if (key == "1")
                {
                    Console.WriteLine("Available steps:");
                    foreach (var kv in available) Console.WriteLine($"{kv.Key}) {kv.Value.name}");
                    Console.Write("Choose number: ");
                    if (int.TryParse(Console.ReadLine(), out int num) && available.ContainsKey(num))
                    {
                        var proc = available[num].proc;
                        pipeline += proc; 
                        pipelineDelegates.Add(proc);
                        pipelineNames.Add(available[num].name);
                        Console.WriteLine($"Added: {available[num].name}");
                    }
                    else Console.WriteLine("Invalid choice");
                }
                else if (key == "2")
                {
                    if (pipelineDelegates.Count == 0) { Console.WriteLine("Pipeline empty"); continue; }
                    Console.WriteLine("Current pipeline:");
                    for (int i = 0; i < pipelineNames.Count; i++) Console.WriteLine($"{i + 1}) {pipelineNames[i]}");
                    Console.Write("Which index to remove? ");
                    if (int.TryParse(Console.ReadLine(), out int idx) && idx >= 1 && idx <= pipelineDelegates.Count)
                    {
                        var toRemove = pipelineDelegates[idx - 1];
                        pipeline -= toRemove; // -= إزالة handler
                        pipelineDelegates.RemoveAt(idx - 1);
                        pipelineNames.RemoveAt(idx - 1);
                        Console.WriteLine("Removed.");
                    }
                    else Console.WriteLine("Invalid index");
                }
                else if (key == "3")
                {
                    Console.WriteLine("Pipeline steps (in order):");
                    for (int i = 0; i < pipelineNames.Count; i++) Console.WriteLine($"{i + 1}) {pipelineNames[i]}");
                }
                else if (key == "4")
                {
                    Console.Write("Enter text to process: ");
                    var input = Console.ReadLine();
                    onBefore?.Invoke($"About to process: '{input}'");
                    var result = ProcessThroughPipeline(pipeline, input);
                    onAfter?.Invoke($"Processed result: '{result}'");
                    Console.WriteLine("Final result: " + result);
                }
                else if (key == "5")
                {
                    Console.Write("Enter a short suffix text to append in this lambda: ");
                    var suf = Console.ReadLine();
                    // anonymous lambda 
                    StringProcessor custom = s => $"{s} [custom:{suf}]";
                    pipeline += custom;
                    pipelineDelegates.Add(custom);
                    pipelineNames.Add($"Custom(lambda:{suf})");
                    Console.WriteLine("Custom lambda added.");
                }
                else if (key == "6")
                {
                    DemoMulticastReturnAndSafeInvocation();
                }
                else
                {
                    Console.WriteLine("Unknown.");
                }
            }
        }

        
        static string ProcessThroughPipeline(StringProcessor pipeline, string input)
        {
            if (pipeline == null) return input;
            var list = pipeline.GetInvocationList();
            string current = input;
            foreach (var d in list)
            {
                var proc = (StringProcessor)d;
                try
                {
                    current = proc(current); 
                    Console.WriteLine($"  -> after {proc.Method.Name}: '{current}'");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Handler {proc.Method.Name} threw: {ex.Message} (skipped)");
                }
            }
            return current;
        }

      
        static string TrimProcessor(string s) => s?.Trim() ?? s;
        static string ToLowerProcessor(string s) => (s ?? "").ToLower();
        static string ReplaceSpacesProcessor(string s) => (s ?? "").Replace(" ", "_");
        static string RemoveVowelsProcessor(string s)
        {
            if (s == null) return null;
            var outChars = new List<char>();
            foreach (var c in s)
            {
                if ("aeiouAEIOU".IndexOf(c) >= 0) continue;
                outChars.Add(c);
            }
            return new string(outChars.ToArray());
        }

        
        static void DemoMulticastReturnAndSafeInvocation()
        {
            Console.WriteLine("--- Demo multicast return behavior ---");
            Func<int, int> f = x => { Console.WriteLine("First: " + (x + 1)); return x + 1; };
            f += x => { Console.WriteLine("Second: " + (x + 2)); return x + 2; };
            int ret = f(5); 
            Console.WriteLine("Returned value (last handler): " + ret);

            Console.WriteLine("--- Demo safe invocation (per-handler try/catch) ---");
            StringProcessor p = s => s + "A";
            p += s => { throw new Exception("boom"); };
            p += s => s + "C";

            var list = p.GetInvocationList();
            string cur = "X";
            foreach (StringProcessor d in list)
            {
                try
                {
                    cur = d(cur);
                    Console.WriteLine(" step result: " + cur);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("  handler failed: " + ex.Message);
                }
            }
            Console.WriteLine("After safe invocation final: " + cur);
        }
    }
}
